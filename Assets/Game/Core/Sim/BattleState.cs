using System.Collections.Generic;
using System.Text;
using BattleGame.Core.Data;
using BattleGame.Core.Generals;
using BattleGame.Core.Hexes;

namespace BattleGame.Core.Sim
{
    public enum Difficulty { Normal, Cadet }

    /// <summary>Running totals per side that feed the score.</summary>
    public sealed class SideStats
    {
        public int FlairPoints;
        public int FlankAttacks;
        public int RearAttacks;
        public int Encirclements;
        /// <summary>Turn the side became broken, or 0.</summary>
        public int BrokenOnTurn;
        /// <summary>First turn all objectives were met, or 0.</summary>
        public int CompletedTurn;
        public int FledStrength;
    }

    public sealed class BattleState
    {
        public readonly BattleDefinition Def;
        public readonly BattleMap Map;
        public readonly List<Formation> Units = new List<Formation>();
        public readonly Rng Rng;
        public readonly int PlayerSide;
        public readonly Difficulty Difficulty;
        public readonly SideStats[] Stats = { new SideStats(), new SideStats() };
        /// <summary>Who last held each objective hex with an unbroken unit. -1 = nobody.</summary>
        public readonly Dictionary<Hex, int> Control = new Dictionary<Hex, int>();

        /// <summary>Current turn, starting at 1. Becomes MaxTurns + 1 after the last turn resolves.</summary>
        public int Turn = 1;
        public bool Ended;
        public int Winner = -1;

        /// <summary>True when the battle uses unit turns (BattleDefinition.TurnMode). Every unit-turn hook tests this first.</summary>
        public bool UnitTurn => Def.TurnMode == TurnModes.UnitTurn;

        // ---- Unit-turn round state (empty and ignored in a Classic battle; never part of a Classic fingerprint) ----
        /// <summary>True between BeginRound and EndRound.</summary>
        public bool RoundOpen;
        /// <summary>Formation ids in act order for this round. Wait appends the waiting formation again at the end.</summary>
        public readonly List<string> RoundQueue = new List<string>();
        /// <summary>Index of the next slot in RoundQueue.</summary>
        public int RoundPos;
        /// <summary>Formations that already used Wait this round (a formation may wait once).</summary>
        public readonly List<string> Waited = new List<string>();
        /// <summary>Formations whose order this round was dropped by an enemy general ability: they hold when their slot comes.</summary>
        public readonly List<string> Confused = new List<string>();

        /// <summary>The generals in this battle, or null for a Classic battle (no general on either side). Every general hook tests this first.</summary>
        public readonly BattleGenerals Gen;
        public readonly bool[] AbilityUsed = new bool[2];
        public readonly PendingAbility[] Pending = new PendingAbility[2];
        public readonly List<ActiveAbility> Active = new List<ActiveAbility>();
        readonly Dictionary<string, ModifierSet> _modCache = new Dictionary<string, ModifierSet>();

        public BattleState(BattleDefinition def, int playerSide, Difficulty difficulty, ulong seed, BattleGenerals generals = null)
        {
            Gen = generals != null && generals.Any ? generals : null;
            Def = def;
            PlayerSide = playerSide;
            Difficulty = difficulty;
            Rng = new Rng(seed);
            Map = new BattleMap(def.Width, def.Height, def.Terrain);
            foreach (var u in def.Units)
            {
                Units.Add(new Formation
                {
                    Id = u.Id,
                    Name = u.Name,
                    Side = u.Side,
                    Type = u.Type,
                    Profile = u.Profile,
                    Quality = u.Quality,
                    Position = u.Position,
                    Facing = u.Facing,
                    StartStrength = u.Strength,
                    Strength = u.Strength,
                    StartMorale = u.Morale,
                    Morale = u.Morale,
                    State = u.Arrives != 0 ? FormationState.Reserve : FormationState.Ready,
                    ArrivesTurn = u.Arrives,
                    LockedUntil = u.LockedUntil,
                    HoldsPosition = u.HoldsPosition,
                });
            }
            // Hexes a side must hold start under its control; hexes to capture start neutral.
            foreach (var side in def.Sides)
                foreach (var obj in side.Objectives)
                    foreach (var h in obj.Hexes)
                        if (!Control.ContainsKey(h) || obj.Type == ObjectiveType.Hold)
                            Control[h] = obj.Type == ObjectiveType.Hold ? side.Index : -1;

            // H8: a general raises his side's start morale once (passive + era + home).
            if (Gen != null)
                foreach (var f in Units)
                {
                    var m = Gen.Passive[f.Side];
                    if (m == null || m.StartMoraleAdd == 0) continue;
                    f.Morale = System.Math.Min(100, f.Morale + m.StartMoraleAdd);
                    f.StartMorale = System.Math.Min(100, f.StartMorale + m.StartMoraleAdd);
                }
        }

        public Formation Find(string id)
        {
            foreach (var u in Units) if (u.Id == id) return u;
            return null;
        }

        public Formation UnitAt(Hex h)
        {
            foreach (var u in Units) if (u.OnField && u.Position == h) return u;
            return null;
        }

        /// <summary>True when the hex touches an active (not routing) enemy of the given side.</summary>
        public bool InEnemyZoc(Hex h, int side)
        {
            for (int d = 0; d < 6; d++)
            {
                var u = UnitAt(h.Neighbor(d));
                if (u != null && u.Side != side && u.IsActive) return true;
            }
            return false;
        }

        public List<Formation> AdjacentEnemies(Formation unit, bool activeOnly = true)
        {
            var list = new List<Formation>();
            for (int d = 0; d < 6; d++)
            {
                var u = UnitAt(unit.Position.Neighbor(d));
                if (u != null && u.Side != unit.Side && (!activeOnly || u.IsActive)) list.Add(u);
            }
            return list;
        }

        public Formation NearestEnemy(Formation unit, bool activeOnly = true)
        {
            Formation best = null;
            int bestDist = int.MaxValue;
            foreach (var u in Units)
            {
                if (u.Side == unit.Side || !u.OnField || (activeOnly && !u.IsActive)) continue;
                int dist = u.Position.DistanceTo(unit.Position);
                if (dist < bestDist) { bestDist = dist; best = u; }
            }
            return best;
        }

        public int StartStrength(int side)
        {
            int s = 0;
            foreach (var u in Units) if (u.Side == side) s += u.StartStrength;
            return s;
        }

        /// <summary>Soldiers still fighting in active formations. Reinforcements not yet arrived count, so a late corps neither breaks its side early nor swings the score when it comes.</summary>
        public int ActiveStrength(int side)
        {
            int s = 0;
            foreach (var u in Units) if (u.Side == side && (u.IsActive || u.State == FormationState.Reserve)) s += u.Strength;
            return s;
        }

        /// <summary>Soldiers alive, whether fighting, routing or escaped.</summary>
        public int AliveStrength(int side)
        {
            int s = 0;
            foreach (var u in Units) if (u.Side == side && u.State != FormationState.Destroyed) s += u.Strength;
            return s;
        }

        /// <summary>Share of the side's starting strength (per mille) no longer fighting.</summary>
        public int BrokenPermille(int side)
        {
            int start = StartStrength(side);
            if (start == 0) return 1000;
            return 1000 - (int)((long)ActiveStrength(side) * 1000 / start);
        }

        public int LossPermille(int side)
        {
            int start = StartStrength(side);
            if (start == 0) return 0;
            return 1000 - (int)((long)AliveStrength(side) * 1000 / start);
        }

        public bool IsBroken(int side) => BrokenPermille(side) >= Def.BreakThreshold;

        public bool IsAi(int side) => side != PlayerSide;

        /// <summary>The bonuses in force for a formation (passive + era + home + its active abilities), or null in a Classic battle or for a side with no general.</summary>
        public ModifierSet ModsOf(Formation f)
        {
            if (Gen == null) return null;
            var baseSet = Gen.Passive[f.Side];
            if (baseSet == null) return null;
            if (Active.Count == 0) return baseSet;
            if (_modCache.TryGetValue(f.Id, out var cached)) return cached;
            var set = baseSet;
            foreach (var a in Active) if (a.Covers(f)) set = ModifierSet.Combine(set, a.Ability.Mods);
            _modCache[f.Id] = set;
            return set;
        }

        /// <summary>The side-wide bonuses: passive plus abilities that cover the whole side (encirclement and initiative use this).</summary>
        public ModifierSet SideMods(int side)
        {
            if (Gen == null) return null;
            var baseSet = Gen.Passive[side];
            if (baseSet == null) return null;
            var set = baseSet;
            foreach (var a in Active) if (a.Side == side && a.Units == null) set = ModifierSet.Combine(set, a.Ability.Mods);
            return set;
        }

        /// <summary>Call when Active changes so cached per-formation sets are rebuilt.</summary>
        public void ModsChanged() => _modCache.Clear();

        /// <summary>A compact text snapshot of the whole state, for determinism checks and replays.</summary>
        public string Fingerprint()
        {
            var sb = new StringBuilder();
            sb.Append("T").Append(Turn).Append(Ended ? "E" : "").Append(Winner).Append('|');
            foreach (var u in Units)
                sb.Append(u.Id).Append(':').Append(u.Position.Col).Append(',').Append(u.Position.Row).Append(',')
                  .Append(u.Facing).Append(',').Append(u.Strength).Append(',').Append(u.Morale).Append(',')
                  .Append((int)u.State).Append(';');
            for (int s = 0; s < 2; s++) sb.Append('|').Append(Stats[s].FlairPoints).Append(',').Append(Stats[s].CompletedTurn);
            sb.Append('|').Append(Rng.State);
            sb.Append(Map.ChangeFingerprint());
            if (Gen != null)
            {
                // Only when a general is present, so Classic fingerprints are unchanged.
                sb.Append("|G");
                for (int s = 0; s < 2; s++)
                    sb.Append(',').Append(Gen.Leader[s]?.Id ?? "-").Append(AbilityUsed[s] ? "u" : "").Append(Pending[s] != null ? "p" : "");
                foreach (var a in Active) sb.Append(';').Append(a.Side).Append(a.TurnsLeft);
            }
            if (UnitTurn)
            {
                // Only in unit-turn mode, so Classic and ancient fingerprints are unchanged.
                sb.Append("|R").Append(RoundOpen ? 1 : 0).Append(',').Append(RoundPos).Append(':').Append(string.Join(",", RoundQueue));
                sb.Append("|W").Append(string.Join(",", Waited)).Append("|C").Append(string.Join(",", Confused)).Append("|H");
                foreach (var u in Units) sb.Append(u.Defending ? 'd' : u.Holding ? 'h' : '-');
            }
            return sb.ToString();
        }
    }
}
