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

        /// <summary>Horse archers ordered to charge close to melee; every other attack uses the normal rules.</summary>
        public static bool IsMeleeOnlyCharge(Formation u, OrderType type) =>
            type == OrderType.Charge && IsRanged(u) && u.Profile.CanChargeFromRange;

        /// <summary>
        /// Checks a player-chosen attack hex against what the unit can do this turn.
        /// On failure <paramref name="reason"/> says why (shown in the log when the resolver falls back).
        /// </summary>
        public static bool TryChosenAttackHex(Formation unit, Formation target, List<ReachableHex> reach, bool meleeOnly, Hex chosen, out string reason)
        {
            reason = null;
            bool inReach = false;
            foreach (var r in reach) if (r.Hex == chosen) { inReach = true; break; }
            if (!inReach) { reason = "cannot reach that hex this turn"; return false; }
            if (meleeOnly ? chosen.DistanceTo(target.Position) != 1 : !Combat.CanStrike(unit, chosen, target))
            { reason = "that hex is not in striking range of " + target.Name; return false; }
            return true;
        }

        /// <summary>One hex a unit could attack a target from this turn.</summary>
        public sealed class AttackApproach
        {
            public Hex Hex;
            /// <summary>Front, flank or rear of the target, judged on the target's facing right now.</summary>
            public AttackPosition Position;
            public int Cost;
            public int Steps;
            /// <summary>Hexes walked, start excluded (empty when the unit already stands there).</summary>
            public List<Hex> Path;
            /// <summary>True for the hex the resolver picks when the order names none.</summary>
            public bool IsAutomaticChoice;
        }

        /// <summary>
        /// Every hex the unit could attack the target from this turn, in the pathfinder's fixed order, with facing,
        /// path and movement cost. Uses current positions: units that move earlier in the turn may change the picture.
        /// </summary>
        public static List<AttackApproach> AttackApproaches(BattleState s, Formation unit, Formation target, OrderType type = OrderType.Attack, ICollection<Hex> treatAsEmpty = null)
        {
            var result = new List<AttackApproach>();
            if (unit == null || target == null || !unit.OnField || !target.OnField || unit.Side == target.Side) return result;
            var reach = Pathfinder.Reachable(s, unit, false, treatAsEmpty);
            bool meleeOnly = IsMeleeOnlyCharge(unit, type);
            BestAttackHex(s, unit, target, reach, meleeOnly, out var auto);
            foreach (var r in reach)
            {
                if (meleeOnly ? r.Hex.DistanceTo(target.Position) != 1 : !Combat.CanStrike(unit, r.Hex, target)) continue;
                result.Add(new AttackApproach
                {
                    Hex = r.Hex,
                    Position = Combat.PositionOf(target, r.Hex),
                    Cost = r.Cost,
                    Steps = r.Steps,
                    Path = Pathfinder.PathTo(reach, r.Hex),
                    IsAutomaticChoice = r.Hex == auto,
                });
            }
            return result;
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
