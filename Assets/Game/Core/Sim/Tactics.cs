using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Sim
{
    /// <summary>Shared movement choices, used by both order resolution and the enemy AI so they agree.</summary>
    public static class Tactics
    {
        static int PositionRank(AttackPosition p) => p == AttackPosition.Rear ? 2 : p == AttackPosition.Flank ? 1 : 0;

        /// <summary>
        /// The hex this unit would attack the target from this turn. Melee prefers the target's rear, then flank,
        /// then the cheapest hex. Ranged prefers hexes in range that are not next to an enemy.
        /// Returns false when the target cannot be reached this turn.
        /// </summary>
        public static bool BestAttackHex(BattleState s, Formation unit, Formation target, List<ReachableHex> reach, out Hex hex) =>
            BestAttackHex(s, unit, target, reach, false, out hex);

        /// <param name="meleeOnly">Only hexes next to the target (a horse-archer charge).</param>
        public static bool BestAttackHex(BattleState s, Formation unit, Formation target, List<ReachableHex> reach, bool meleeOnly, out Hex hex)
        {
            hex = unit.Position;
            if (meleeOnly ? unit.Position.DistanceTo(target.Position) == 1 : Combat.CanStrike(unit, unit.Position, target)) return true;

            bool ranged = unit.Stats.Range > 1 && !meleeOnly;
            bool found = false;
            int bestKey = int.MinValue;
            foreach (var r in reach)
            {
                if (meleeOnly ? r.Hex.DistanceTo(target.Position) != 1 : !Combat.CanStrike(unit, r.Hex, target)) continue;
                int key;
                if (ranged)
                {
                    bool exposed = s.InEnemyZoc(r.Hex, unit.Side);
                    key = (exposed ? 0 : 1000) - r.Cost;
                }
                else
                {
                    key = PositionRank(Combat.PositionOf(target, r.Hex)) * 1000 - r.Cost;
                }
                if (key > bestKey) { bestKey = key; hex = r.Hex; found = true; }
            }
            return found;
        }

        /// <summary>The reachable hex closest to a destination, cheaper first on ties.</summary>
        public static Hex ClosestTo(List<ReachableHex> reach, Hex destination)
        {
            Hex best = reach[0].Hex;
            int bestDist = int.MaxValue, bestCost = int.MaxValue;
            foreach (var r in reach)
            {
                int dist = r.Hex.DistanceTo(destination);
                if (dist < bestDist || (dist == bestDist && r.Cost < bestCost))
                {
                    best = r.Hex; bestDist = dist; bestCost = r.Cost;
                }
            }
            return best;
        }

        /// <summary>Row index of the map edge a side retreats toward.</summary>
        public static int HomeRow(BattleState s, int side) =>
            s.Def.Sides[side].HomeEdge == "north" ? 0 : s.Map.Height - 1;

        /// <summary>The hex that gets furthest from the enemy, then closest to home.</summary>
        public static Hex RetreatHex(BattleState s, Formation unit, List<ReachableHex> reach, int maxSteps)
        {
            int homeRow = HomeRow(s, unit.Side);
            Hex best = unit.Position;
            int bestKey = int.MinValue;
            foreach (var r in reach)
            {
                if (r.Steps > maxSteps) continue;
                int enemyDist = NearestEnemyDistance(s, unit, r.Hex);
                int homeDist = System.Math.Abs(r.Hex.Row - homeRow);
                int key = enemyDist * 10 - homeDist * 3 - r.Cost;
                if (key > bestKey) { bestKey = key; best = r.Hex; }
            }
            return best;
        }

        public static int NearestEnemyDistance(BattleState s, Formation unit, Hex from)
        {
            int best = 99;
            foreach (var u in s.Units)
            {
                if (u.Side == unit.Side || !u.IsActive) continue;
                int d = u.Position.DistanceTo(from);
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>Moves the unit along its path to the hex, turning to face the way it walked.</summary>
        public static int MoveTo(BattleState s, Formation unit, List<ReachableHex> reach, Hex to, List<BattleEvent> log, bool keepFacing = false)
        {
            if (to == unit.Position) return 0;
            var path = Pathfinder.PathTo(reach, to);
            if (path.Count == 0) return 0;
            var from = unit.Position;
            Hex prev = path.Count >= 2 ? path[path.Count - 2] : from;
            if (!keepFacing)
            {
                int d = prev.DirectionToNeighbor(to);
                if (d >= 0) unit.Facing = d;
            }
            unit.Position = to;
            log.Add(new BattleEvent { Kind = BattleEventKind.Moved, UnitId = unit.Id, From = from, To = to, Text = unit.Name + " moves to " + to });
            return path.Count;
        }

        /// <summary>Shoots at range: holds fire at whatever is in range, and does not charge (unless CanChargeFromRange).</summary>
        public static bool IsRanged(Formation u) => u.Stats.Range > 1;

        /// <summary>Whether a Charge order by this unit can be a charge at all (guns and foot archers cannot).</summary>
        public static bool CanCharge(Formation u) => !IsRanged(u) || u.Profile.CanChargeFromRange;
    }
}
