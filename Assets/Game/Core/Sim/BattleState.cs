using System.Collections.Generic;
using System.Text;
using BattleGame.Core.Data;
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

        public BattleState(BattleDefinition def, int playerSide, Difficulty difficulty, ulong seed)
        {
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
                    State = FormationState.Ready,
                });
            }
            // Hexes a side must hold start under its control; hexes to capture start neutral.
            foreach (var side in def.Sides)
                foreach (var obj in side.Objectives)
                    foreach (var h in obj.Hexes)
                        if (!Control.ContainsKey(h) || obj.Type == ObjectiveType.Hold)
                            Control[h] = obj.Type == ObjectiveType.Hold ? side.Index : -1;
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

        /// <summary>Soldiers still fighting in active formations.</summary>
        public int ActiveStrength(int side)
        {
            int s = 0;
            foreach (var u in Units) if (u.Side == side && u.IsActive) s += u.Strength;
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
            return sb.ToString();
        }
    }
}
