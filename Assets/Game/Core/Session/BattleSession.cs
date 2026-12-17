using System;
using System.Collections.Generic;
using BattleGame.Core.AI;
using BattleGame.Core.Data;
using BattleGame.Core.Generals;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Scoring;
using BattleGame.Core.Sim;

namespace BattleGame.Core.Session
{
    public enum BattlePhase { Deployment, Command, Ended }

    public sealed class BattleResult
    {
        public int Winner;
        public int PlayerSide;
        public int TurnsPlayed;
        public ScoreBreakdown Score;
        public int Benchmark;
        public Verdict Verdict;
        public OutcomeStats PlayerOutcome;
        public OutcomeStats EnemyOutcome;
    }

    /// <summary>
    /// The one object the UI talks to: deploy, give orders, end turns, read the result.
    /// Every player action is logged, so a save is just the seed plus the actions (replaying them rebuilds the state).
    /// </summary>
    public sealed class BattleSession
    {
        public readonly BattleDefinition Definition;
        public readonly BattleState State;
        public readonly ulong Seed;
        /// <summary>The player's general and the AI's (chosen by GeneralPicker); both null in a Classic battle.</summary>
        public readonly General PlayerGeneral, AiGeneral;
        public readonly GeneralCatalog Catalog;
        public BattlePhase Phase { get; private set; }
        public int PlayerSide => State.PlayerSide;
        public Difficulty Difficulty => State.Difficulty;

        /// <summary>Messages from the scripted events at the start of the current turn.</summary>
        public readonly List<BattleEvent> TurnStartEvents = new List<BattleEvent>();

        readonly List<SaveData.Deployment> _deployLog = new List<SaveData.Deployment>();
        readonly List<List<Order>> _turnLog = new List<List<Order>>();
        readonly Dictionary<string, Order> _pending = new Dictionary<string, Order>();
        SaveData.AbilityUse _ability;

        BattleSession(BattleDefinition def, int playerSide, Difficulty difficulty, ulong seed, General general, GeneralCatalog catalog, General aiOverride, bool noAiGeneral)
        {
            Definition = def;
            Seed = seed;
            BattleGenerals gens = null;
            if (general != null || aiOverride != null)
            {
                // Rule 0 (generals.md 3.3): the AI fields a general only when the player picked one.
                // aiOverride / noAiGeneral exist for balance tooling only; a save records the AI general it really had.
                Catalog = catalog;
                PlayerGeneral = general;
                AiGeneral = noAiGeneral ? null : aiOverride ?? GeneralPicker.PickAi(def, 1 - playerSide, general, catalog);
                gens = BattleGenerals.Build(def, playerSide == 0 ? general : AiGeneral, playerSide == 0 ? AiGeneral : general);
            }
            State = new BattleState(def, playerSide, difficulty, seed, gens);
            Phase = BattlePhase.Deployment;
        }

        /// <param name="general">The player's commander, or null for a Classic battle.</param>
        /// <param name="catalog">The generals roster; required with a general (the AI's general is picked from it).</param>
        /// <param name="aiGeneralOverride">Balance tooling only: fields this general for the AI instead of the picker's choice.</param>
        /// <param name="noAiGeneral">Balance tooling only: the AI fields no general even though the player has one.</param>
        public static BattleSession Start(BattleDefinition def, int playerSide, Difficulty difficulty, ulong seed, General general = null, GeneralCatalog catalog = null,
            General aiGeneralOverride = null, bool noAiGeneral = false)
        {
            if (playerSide != 0 && playerSide != 1) throw new ArgumentOutOfRangeException(nameof(playerSide));
            if ((general != null || aiGeneralOverride != null) && catalog == null) throw new ArgumentException("A general needs the generals catalog", nameof(catalog));
            return new BattleSession(def, playerSide, difficulty, seed, general, catalog, aiGeneralOverride, noAiGeneral);
        }

        // ---------------- Deployment ----------------

        public bool TryDeploy(string unitId, Hex hex, out string error)
        {
            error = null;
            if (Phase != BattlePhase.Deployment) { error = "Deployment is over"; return false; }
            var unit = State.Find(unitId);
            if (unit == null || unit.Side != PlayerSide) { error = "Not your formation"; return false; }
            if (unit.State == FormationState.Reserve) { error = unit.Name + " arrives on turn " + unit.ArrivesTurn; return false; }
            if (!State.Map.Contains(hex)) { error = "Off the map"; return false; }
            if (!Definition.Sides[PlayerSide].Deployment.Contains(hex)) { error = "Outside your deployment zone"; return false; }
            if (!TerrainRules.IsPassable(State.Map.TerrainAt(hex), unit.Profile)) { error = "Impassable ground"; return false; }
            var other = State.UnitAt(hex);
            if (other != null && other != unit)
            {
                // Swapping two of your own formations is allowed.
                if (other.Side != PlayerSide) { error = "Occupied"; return false; }
                if (!TerrainRules.IsPassable(State.Map.TerrainAt(unit.Position), other.Profile)) { error = "Impassable ground"; return false; }
                other.Position = unit.Position;
            }
            unit.Position = hex;
            _deployLog.Add(new SaveData.Deployment { UnitId = unitId, Col = hex.Col, Row = hex.Row });
            return true;
        }

        public void SetFacing(string unitId, int facing)
        {
            if (Phase != BattlePhase.Deployment) return;
            var unit = State.Find(unitId);
            if (unit == null || unit.Side != PlayerSide) return;
            unit.Facing = HexDir.Normalize(facing);
            _deployLog.Add(new SaveData.Deployment { UnitId = unitId, Col = unit.Position.Col, Row = unit.Position.Row, Facing = unit.Facing, FacingOnly = true });
        }

        public void BeginBattle()
        {
            if (Phase != BattlePhase.Deployment) return;
            Phase = BattlePhase.Command;
            TurnStartEvents.Clear();
            TurnResolver.BeginTurn(State, TurnStartEvents);
        }

        // ---------------- Command turns ----------------

        public bool TryIssueOrder(Order order, out string error)
        {
            error = null;
            if (State.UnitTurn) { error = "This battle uses unit turns: use TryIssueActivation"; return false; }
            if (order.Stance != OrderStance.None) { error = "Wait and Defend exist only in unit-turn battles"; return false; }
            if (Phase != BattlePhase.Command) { error = "Not in the command phase"; return false; }
            var unit = State.Find(order.UnitId);
            if (unit == null || unit.Side != PlayerSide) { error = "Not your formation"; return false; }
            if (unit.State == FormationState.Reserve) { error = unit.Name + " arrives on turn " + unit.ArrivesTurn; return false; }
            if (!unit.OnField) { error = unit.Name + " has left the field"; return false; }
            if (unit.LockedUntil > State.Turn && unit.IsActive) { error = unit.Name + " is held in reserve until turn " + unit.LockedUntil; return false; }
            if (unit.State == FormationState.Routing && order.Type != OrderType.Rally) { error = unit.Name + " is routing and can only rally"; return false; }
            if (order.Type == OrderType.Attack || order.Type == OrderType.Charge)
            {
                var target = State.Find(order.TargetId);
                if (target == null || target.Side == PlayerSide || !target.OnField) { error = "Pick an enemy formation"; return false; }
            }
            if (order.AttackHex.HasValue && order.Type != OrderType.Attack && order.Type != OrderType.Charge) order.AttackHex = null;
            if (order.AttackHex.HasValue && !State.Map.Contains(order.AttackHex.Value)) { error = "Off the map"; return false; }
            if (order.Type == OrderType.Move && !State.Map.Contains(order.Destination)) { error = "Off the map"; return false; }
            _pending[order.UnitId] = order;
            return true;
        }

        /// <summary>Withdraws a pending order (undo); the formation will hold unless given a new one.</summary>
        public bool ClearOrder(string unitId) => Phase == BattlePhase.Command && _pending.Remove(unitId);

        public Order PendingOrder(string unitId) => _pending.TryGetValue(unitId, out var o) ? o : null;

        /// <summary>Fills the player's unassigned formations with the AI's choice (autoplay and balance testing).</summary>
        public void AutoOrderPlayer()
        {
            if (State.UnitTurn) return; // unit-turn battles: AutoPlayRound
            foreach (var o in EnemyAI.Decide(State, PlayerSide))
            {
                // A held (locked) unit takes no orders, so none may be recorded: the verifier rejects any order to one.
                var unit = State.Find(o.UnitId);
                if (unit != null && (unit.State == FormationState.Reserve || unit.LockedUntil > State.Turn && unit.IsActive)) continue;
                if (!_pending.ContainsKey(o.UnitId)) _pending[o.UnitId] = o;
            }
        }

        // ---------------- General abilities ----------------

        /// <summary>
        /// Chooses the general's once-per-battle ability for this turn. It fires when the turn resolves, after holding is
        /// declared. <paramref name="targetUnitId"/> is null for an ability with no target.
        /// </summary>
        public bool TryUseAbility(string targetUnitId, out string error)
        {
            error = null;
            if (Phase != BattlePhase.Command) { error = "Not in the command phase"; return false; }
            if (PlayerGeneral == null) { error = "You have no general"; return false; }
            if (State.RoundOpen) { error = "The round has begun: choose the ability before it starts"; return false; }
            if (!AbilityRules.CanUse(State, PlayerSide, targetUnitId, out error)) return false;
            State.Pending[PlayerSide] = new PendingAbility { TargetId = targetUnitId };
            _ability = new SaveData.AbilityUse { Turn = State.Turn, UnitId = targetUnitId };
            return true;
        }

        /// <summary>Takes back an ability chosen this turn (nothing is spent until the turn resolves).</summary>
        public bool ClearAbility()
        {
            if (Phase != BattlePhase.Command || State.Pending[PlayerSide] == null) return false;
            State.Pending[PlayerSide] = null;
            _ability = null;
            return true;
        }

        /// <summary>The ability chosen for this turn, or null.</summary>
        public PendingAbility PendingAbility => Phase == BattlePhase.Command ? State.Pending[PlayerSide] : null;

        public bool AbilityUsed => State.AbilityUsed[PlayerSide];

        public TurnReport EndTurn()
        {
            if (Phase != BattlePhase.Command) throw new InvalidOperationException("Not in the command phase");
            if (State.UnitTurn) throw new InvalidOperationException("This battle uses unit turns: use EndRound");
            // The AI general's ability is a pure function of the state, so a replay recomputes it.
            if (State.Gen != null)
            {
                var aiAbility = EnemyAI.DecideAbility(State, 1 - PlayerSide);
                if (aiAbility != null) State.Pending[1 - PlayerSide] = aiAbility;
            }
            var playerOrders = new List<Order>();
            foreach (var u in State.Units)
                if (u.Side == PlayerSide && _pending.TryGetValue(u.Id, out var o)) playerOrders.Add(o);
            _pending.Clear();
            _turnLog.Add(playerOrders);

            var all = new List<Order>(playerOrders);
            all.AddRange(EnemyAI.Decide(State, 1 - PlayerSide));
            var report = TurnResolver.Resolve(State, all);

            TurnStartEvents.Clear();
            if (State.Ended) Phase = BattlePhase.Ended;
            else
            {
                TurnResolver.BeginTurn(State, TurnStartEvents);
                report.Events.AddRange(TurnStartEvents);
            }
            return report;
        }

        // ---------------- Unit turns (turnMode "unit-turn") ----------------
        // Loop: StartRound (optional; choose the general's ability before it) -> GetActor -> TryIssueActivation -> GetActor ... -> null -> EndRound.
        // Classic TryIssueOrder / EndTurn are not used in this mode (they refuse), and Classic battles refuse these.

        /// <summary>Every activation played this round, the AI's and the player's, in order (cleared when the next round starts). The UI plays these back.</summary>
        public readonly List<ActivationReport> RoundReports = new List<ActivationReport>();
        /// <summary>Events from the start of the round (the general's ability).</summary>
        public readonly List<BattleEvent> RoundStartEvents = new List<BattleEvent>();
        /// <summary>The last activation played (the player's or the AI's), or null.</summary>
        public ActivationReport LastActivation { get; private set; }

        readonly List<SaveData.Activation> _activations = new List<SaveData.Activation>();
        int _roundsEnded;

        public bool RoundStarted => State.RoundOpen;

        void RequireUnitTurn()
        {
            if (!State.UnitTurn) throw new InvalidOperationException("This battle uses simultaneous turns: use TryIssueOrder and EndTurn");
        }

        /// <summary>Opens the round (idempotent). The general's ability fires now, so choose it with TryUseAbility first. GetActor calls this itself.</summary>
        public void StartRound()
        {
            RequireUnitTurn();
            if (Phase != BattlePhase.Command || State.RoundOpen) return;
            RoundReports.Clear();
            RoundStartEvents.Clear();
            if (State.Gen != null)
            {
                // The AI general's ability is a pure function of the state, so a replay recomputes it.
                var aiAbility = EnemyAI.DecideAbility(State, 1 - PlayerSide);
                if (aiAbility != null) State.Pending[1 - PlayerSide] = aiAbility;
            }
            TurnResolver.BeginRound(State, RoundStartEvents);
        }

        /// <summary>
        /// The player's formation whose slot is next, or null when the round is over (call EndRound) or the battle ended. Opens the round if needed and
        /// first plays every AI activation (and every held-back player formation, which just holds) that comes before the player's next slot, so repeated calls are safe.
        /// </summary>
        public Formation GetActor()
        {
            RequireUnitTurn();
            if (Phase != BattlePhase.Command) return null;
            StartRound();
            while (true)
            {
                var u = TurnResolver.NextActor(State);
                if (u == null) return null;
                bool held = u.LockedUntil > State.Turn && u.IsActive;
                if (u.Side == PlayerSide && !held) return u;
                Play(u, u.Side == PlayerSide ? Order.Hold(u.Id) : EnemyAI.DecideOne(State, u));
            }
        }

        ActivationReport Play(Formation u, Order order)
        {
            var report = TurnResolver.ResolveActivation(State, u, order);
            RoundReports.Add(report);
            LastActivation = report;
            return report;
        }

        /// <summary>Plays the current actor's order: Hold, Defend, Wait, Move, Attack, Charge, Withdraw or Rally (a routing formation can only rally). The AI's following activations are played by the next GetActor.</summary>
        public bool TryIssueActivation(Order order, out string error)
        {
            error = null;
            RequireUnitTurn();
            if (Phase != BattlePhase.Command) { error = "Not in the command phase"; return false; }
            var unit = GetActor();
            if (unit == null) { error = "The round is over: call EndRound"; return false; }
            if (order.UnitId == null) order.UnitId = unit.Id;
            if (order.UnitId != unit.Id) { error = "It is " + unit.Name + "'s turn"; return false; }
            if (unit.State == FormationState.Routing && (order.Type != OrderType.Rally || order.Stance != OrderStance.None)) { error = unit.Name + " is routing and can only rally"; return false; }
            if (order.Stance != OrderStance.None && order.Type != OrderType.Hold) { error = "Wait and Defend are hold orders"; return false; }
            if (order.Stance == OrderStance.Wait && State.Waited.Contains(unit.Id)) { error = unit.Name + " has already waited this round"; return false; }
            if (order.Type == OrderType.Attack || order.Type == OrderType.Charge)
            {
                var target = State.Find(order.TargetId);
                if (target == null || target.Side == PlayerSide || !target.OnField) { error = "Pick an enemy formation"; return false; }
            }
            if (order.AttackHex.HasValue && order.Type != OrderType.Attack && order.Type != OrderType.Charge) order.AttackHex = null;
            if (order.AttackHex.HasValue && !State.Map.Contains(order.AttackHex.Value)) { error = "Off the map"; return false; }
            if (order.Type == OrderType.Move && !State.Map.Contains(order.Destination)) { error = "Off the map"; return false; }
            int index = State.RoundPos;
            Play(unit, order);
            _activations.Add(new SaveData.Activation { Round = State.Turn, Index = index, Order = order });
            return true;
        }

        /// <summary>Closes the round (morale phase, objectives, turn counter) and opens the next turn's scripted events. Valid once GetActor returns null.</summary>
        public TurnReport EndRound()
        {
            RequireUnitTurn();
            if (Phase != BattlePhase.Command) throw new InvalidOperationException("Not in the command phase");
            if (GetActor() != null) throw new InvalidOperationException("The round is not finished");
            var report = TurnResolver.EndRound(State);
            _roundsEnded++;
            TurnStartEvents.Clear();
            if (State.Ended) Phase = BattlePhase.Ended;
            else
            {
                TurnResolver.BeginTurn(State, TurnStartEvents);
                report.Events.AddRange(TurnStartEvents);
            }
            return report;
        }

        /// <summary>Autoplay and balance testing: the AI decides for every remaining player formation this round, then the round ends.</summary>
        public TurnReport AutoPlayRound()
        {
            RequireUnitTurn();
            for (var u = GetActor(); u != null; u = GetActor())
            {
                var order = EnemyAI.DecideOne(State, u);
                if (!TryIssueActivation(order, out _) && !TryIssueActivation(u.State == FormationState.Routing ? Order.Rally(u.Id) : Order.Hold(u.Id), out var err))
                    throw new InvalidOperationException(err);
            }
            return EndRound();
        }

        /// <summary>
        /// Plays a unit-turn save's activations on this session (deployment already done, battle begun). Strict: the round, slot and formation of every saved
        /// activation must be exactly the next one, or it fails with a reason. Shared by FromSave and ReplayVerifier.
        /// </summary>
        public bool TryReplayUnitTurn(SaveData save, out string error)
        {
            error = null;
            if (!State.UnitTurn) { error = "The battle is not a unit-turn battle"; return false; }
            bool AbilityDue() => save.Ability != null && save.Ability.Turn == State.Turn && !State.RoundOpen && !AbilityUsed;
            foreach (var a in save.Activations)
            {
                while (State.Turn < a.Round)
                {
                    if (Phase != BattlePhase.Command) { error = "Activations continue after the battle ended"; return false; }
                    if (_roundsEnded >= save.RoundsEnded) { error = "Round " + State.Turn + " was not ended"; return false; }
                    if (AbilityDue() && !TryUseAbility(save.Ability.UnitId, out var e0)) { error = "Illegal ability on round " + State.Turn + ": " + e0; return false; }
                    if (GetActor() != null) { error = "Round " + State.Turn + " ended before every formation acted"; return false; }
                    EndRound();
                }
                if (Phase != BattlePhase.Command) { error = "Activations continue after the battle ended"; return false; }
                if (State.Turn != a.Round) { error = "Activation for round " + a.Round + " is out of order"; return false; }
                if (AbilityDue() && !TryUseAbility(save.Ability.UnitId, out var e1)) { error = "Illegal ability on round " + State.Turn + ": " + e1; return false; }
                var actor = GetActor();
                if (actor == null || actor.Id != a.Order.UnitId || State.RoundPos != a.Index) { error = "Activation " + a.Index + " of round " + a.Round + " (" + a.Order.UnitId + ") is not the formation to act"; return false; }
                if (!TryIssueActivation(a.Order, out var e2)) { error = "Illegal order in round " + a.Round + ": " + e2; return false; }
            }
            while (_roundsEnded < save.RoundsEnded)
            {
                if (Phase != BattlePhase.Command) { error = "Rounds end after the battle ended"; return false; }
                if (AbilityDue() && !TryUseAbility(save.Ability.UnitId, out var e3)) { error = "Illegal ability on round " + State.Turn + ": " + e3; return false; }
                if (GetActor() != null) { error = "Round " + State.Turn + " was ended before every formation acted"; return false; }
                EndRound();
            }
            if (save.RoundOpen && Phase == BattlePhase.Command)
            {
                if (AbilityDue() && !TryUseAbility(save.Ability.UnitId, out var e4)) { error = "Illegal ability on round " + State.Turn + ": " + e4; return false; }
                GetActor();
            }
            if (save.Ability != null && !AbilityUsed && save.Ability.Turn < State.Turn) { error = "The ability turn " + save.Ability.Turn + " was never reached"; return false; }
            return true;
        }

        // ---------------- Result ----------------

        public BattleResult GetResult()
        {
            if (Phase != BattlePhase.Ended) return null;
            var player = OutcomeStats.FromState(State, PlayerSide);
            var score = Scorer.Score(Definition.Sides[PlayerSide], player, Definition.MaxTurns);
            int bench = Scorer.Benchmark(Definition, PlayerSide);
            return new BattleResult
            {
                Winner = State.Winner,
                PlayerSide = PlayerSide,
                TurnsPlayed = Math.Min(State.Turn - 1, Definition.MaxTurns),
                Score = score,
                Benchmark = bench,
                Verdict = Scorer.Judge(Definition.Sides[PlayerSide], player.Won, score.Total, bench),
                PlayerOutcome = player,
                EnemyOutcome = OutcomeStats.FromState(State, 1 - PlayerSide),
            };
        }

        // ---------------- Saving ----------------

        public SaveData ToSave()
        {
            var save = new SaveData
            {
                BattleId = Definition.Id,
                PlayerSide = PlayerSide,
                Difficulty = Difficulty,
                Seed = Seed,
                Started = Phase != BattlePhase.Deployment,
            };
            if (PlayerGeneral != null)
            {
                save.General = PlayerGeneral.Id;
                save.AiGeneral = AiGeneral?.Id;
                save.GeneralsRev = Catalog.Rev;
                // An ability chosen on a turn that has not resolved yet is not saved, like the orders of that turn.
                // (Unit-turn: the ability fires when the round opens, so it is saved from then on.)
                if (_ability != null && (_ability.Turn < State.Turn || (State.UnitTurn && State.RoundOpen))) save.Ability = new SaveData.AbilityUse { Turn = _ability.Turn, UnitId = _ability.UnitId };
            }
            save.Deployments.AddRange(_deployLog);
            if (State.UnitTurn)
            {
                save.TurnMode = TurnModes.UnitTurn;
                save.RoundsEnded = _roundsEnded;
                save.RoundOpen = State.RoundOpen;
                save.Activations.AddRange(_activations);
                return save;
            }
            foreach (var turn in _turnLog) save.Turns.Add(new List<Order>(turn));
            return save;
        }

        /// <summary>Rebuilds a session by replaying a save. The simulation is deterministic, so the state matches exactly.</summary>
        /// <param name="catalog">Required when the save names a general (a Classic save ignores it). The save's general,
        /// revision and AI general must match what the catalog gives, otherwise the replay would not be the same battle.</param>
        public static BattleSession FromSave(BattleDefinition def, SaveData save, GeneralCatalog catalog = null)
        {
            if (save.BattleId != def.Id) throw new ArgumentException("Save is for battle '" + save.BattleId + "', not '" + def.Id + "'");
            General general = null;
            if (save.General != null)
            {
                if (catalog == null) throw new ArgumentException("The save names the general '" + save.General + "' and needs the generals catalog", nameof(catalog));
                if (save.GeneralsRev != catalog.Rev) throw new ArgumentException("The save uses generals revision " + save.GeneralsRev + ", the catalog is revision " + catalog.Rev);
                general = catalog.Find(save.General) ?? throw new ArgumentException("Unknown general '" + save.General + "'");
            }
            var session = Start(def, save.PlayerSide, save.Difficulty, save.Seed, general, catalog);
            if (session.AiGeneral?.Id != save.AiGeneral) throw new ArgumentException("The save's AI general '" + save.AiGeneral + "' differs from '" + session.AiGeneral?.Id + "'");
            foreach (var d in save.Deployments)
            {
                if (d.FacingOnly) session.SetFacing(d.UnitId, d.Facing);
                else session.TryDeploy(d.UnitId, Hex.FromOffset(d.Col, d.Row), out _);
            }
            if (!save.Started) return session;
            session.BeginBattle();
            if (save.TurnMode != def.TurnMode) throw new ArgumentException("The save's turn mode '" + save.TurnMode + "' differs from the battle's '" + def.TurnMode + "'");
            if (def.TurnMode == TurnModes.UnitTurn)
            {
                if (!session.TryReplayUnitTurn(save, out var replayError)) throw new ArgumentException("The save does not replay: " + replayError);
                return session;
            }
            foreach (var turn in save.Turns)
            {
                if (session.Phase != BattlePhase.Command) break;
                foreach (var o in turn) session.TryIssueOrder(o, out _);
                if (save.Ability != null && save.Ability.Turn == session.State.Turn && !session.TryUseAbility(save.Ability.UnitId, out var abilityError))
                    throw new ArgumentException("The save's ability on turn " + save.Ability.Turn + " is not legal: " + abilityError);
                session.EndTurn();
            }
            return session;
        }
    }
}
