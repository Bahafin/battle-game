using System;
using System.Collections.Generic;
using BattleGame.Core.AI;
using BattleGame.Core.Data;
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
        public BattlePhase Phase { get; private set; }
        public int PlayerSide => State.PlayerSide;
        public Difficulty Difficulty => State.Difficulty;

        /// <summary>Messages from the scripted events at the start of the current turn.</summary>
        public readonly List<BattleEvent> TurnStartEvents = new List<BattleEvent>();

        readonly List<SaveData.Deployment> _deployLog = new List<SaveData.Deployment>();
        readonly List<List<Order>> _turnLog = new List<List<Order>>();
        readonly Dictionary<string, Order> _pending = new Dictionary<string, Order>();

        BattleSession(BattleDefinition def, int playerSide, Difficulty difficulty, ulong seed)
        {
            Definition = def;
            Seed = seed;
            State = new BattleState(def, playerSide, difficulty, seed);
            Phase = BattlePhase.Deployment;
        }

        public static BattleSession Start(BattleDefinition def, int playerSide, Difficulty difficulty, ulong seed)
        {
            if (playerSide != 0 && playerSide != 1) throw new ArgumentOutOfRangeException(nameof(playerSide));
            return new BattleSession(def, playerSide, difficulty, seed);
        }

        // ---------------- Deployment ----------------

        public bool TryDeploy(string unitId, Hex hex, out string error)
        {
            error = null;
            if (Phase != BattlePhase.Deployment) { error = "Deployment is over"; return false; }
            var unit = State.Find(unitId);
            if (unit == null || unit.Side != PlayerSide) { error = "Not your formation"; return false; }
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
            if (Phase != BattlePhase.Command) { error = "Not in the command phase"; return false; }
            var unit = State.Find(order.UnitId);
            if (unit == null || unit.Side != PlayerSide) { error = "Not your formation"; return false; }
            if (!unit.OnField) { error = unit.Name + " has left the field"; return false; }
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
            foreach (var o in EnemyAI.Decide(State, PlayerSide))
                if (!_pending.ContainsKey(o.UnitId)) _pending[o.UnitId] = o;
        }

        public TurnReport EndTurn()
        {
            if (Phase != BattlePhase.Command) throw new InvalidOperationException("Not in the command phase");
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
            save.Deployments.AddRange(_deployLog);
            foreach (var turn in _turnLog) save.Turns.Add(new List<Order>(turn));
            return save;
        }

        /// <summary>Rebuilds a session by replaying a save. The simulation is deterministic, so the state matches exactly.</summary>
        public static BattleSession FromSave(BattleDefinition def, SaveData save)
        {
            if (save.BattleId != def.Id) throw new ArgumentException("Save is for battle '" + save.BattleId + "', not '" + def.Id + "'");
            var session = Start(def, save.PlayerSide, save.Difficulty, save.Seed);
            foreach (var d in save.Deployments)
            {
                if (d.FacingOnly) session.SetFacing(d.UnitId, d.Facing);
                else session.TryDeploy(d.UnitId, Hex.FromOffset(d.Col, d.Row), out _);
            }
            if (!save.Started) return session;
            session.BeginBattle();
            foreach (var turn in save.Turns)
            {
                if (session.Phase != BattlePhase.Command) break;
                foreach (var o in turn) session.TryIssueOrder(o, out _);
                session.EndTurn();
            }
            return session;
        }
    }
}
