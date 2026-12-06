using System.Collections.Generic;
using BattleGame.Core.Hexes;

namespace BattleGame.Core.Sim
{
    public sealed class ReachableHex
    {
        public Hex Hex;
        public int Cost;
        public int Steps;
        public Hex Previous;
        public bool HasPrevious;
        internal ReachableHex Parent;
    }

    /// <summary>
    /// Finds every hex a formation can reach this turn. Rules:
    /// occupied hexes block (friends too: passing through them made deep columns too strong in balance runs);
    /// entering a hex next to an active enemy (its zone of control) ends movement.
    /// <paramref name="treatAsEmpty"/> lists hexes whose friendly occupants will have moved off by then (order planning).
    /// Results come back in a fixed order so that callers stay deterministic.
    /// </summary>
    public static class Pathfinder
    {
        public static List<ReachableHex> Reachable(BattleState state, Formation unit, bool ignoreZoc = false, ICollection<Hex> treatAsEmpty = null)
        {
            int budget = unit.Stats.MovePoints;
            var mods = state.ModsOf(unit);
            if (mods != null)
            {
                // H7 and H19: ability-only move bonuses.
                budget += mods.MoveAdd;
                if (mods.IgnoreZoc) ignoreZoc = true;
            }
            var best = new Dictionary<Hex, ReachableHex>();
            var start = new ReachableHex { Hex = unit.Position, Cost = 0, Steps = 0 };
            best[unit.Position] = start;
            var open = new List<ReachableHex> { start };
            var result = new List<ReachableHex>();
            var closed = new HashSet<Hex>();

            while (open.Count > 0)
            {
                // Pick the cheapest open node; ties by row, then column. Maps are small, so a linear scan is fine.
                int bi = 0;
                for (int i = 1; i < open.Count; i++)
                    if (Less(open[i], open[bi])) bi = i;
                var cur = open[bi];
                open.RemoveAt(bi);
                if (!closed.Add(cur.Hex)) continue;
                result.Add(cur);

                bool startHex = cur.Hex == unit.Position;
                if (!startHex && !ignoreZoc && state.InEnemyZoc(cur.Hex, unit.Side)) continue; // must stop here

                for (int d = 0; d < 6; d++)
                {
                    var next = cur.Hex.Neighbor(d);
                    if (!state.Map.Contains(next) || closed.Contains(next)) continue;
                    if (Occupant(state, next, treatAsEmpty) != null) continue;
                    int step = Rules.TerrainRules.MoveCost(state.Map.TerrainAt(next), unit.Profile);
                    // Impassable is checked before the one-free-step rule below, so water is a real wall.
                    if (step >= Rules.TerrainRules.Impassable) continue;
                    int cost = cur.Cost + step;
                    // A unit may always move one hex if it has not moved yet, even into costly terrain.
                    if (cost > budget && !(startHex && cur.Cost == 0)) continue;
                    if (best.TryGetValue(next, out var known) && known.Cost <= cost) continue;
                    var node = new ReachableHex { Hex = next, Cost = cost, Steps = cur.Steps + 1, Previous = cur.Hex, HasPrevious = true, Parent = cur };
                    best[next] = node;
                    open.Add(node);
                }
            }
            return result;
        }

        static Formation Occupant(BattleState state, Hex h, ICollection<Hex> treatAsEmpty)
        {
            if (treatAsEmpty != null && treatAsEmpty.Contains(h)) return null;
            return state.UnitAt(h);
        }

        static bool Less(ReachableHex a, ReachableHex b)
        {
            if (a.Cost != b.Cost) return a.Cost < b.Cost;
            if (a.Hex.Row != b.Hex.Row) return a.Hex.Row < b.Hex.Row;
            return a.Hex.Col < b.Hex.Col;
        }

        /// <summary>The path from the unit's hex to the target, start excluded.</summary>
        public static List<Hex> PathTo(List<ReachableHex> reachable, Hex target)
        {
            var path = new List<Hex>();
            ReachableHex node = null;
            foreach (var r in reachable) if (r.Hex == target) { node = r; break; }
            if (node == null) return path;
            while (node.Parent != null)
            {
                path.Add(node.Hex);
                node = node.Parent;
            }
            path.Reverse();
            return path;
        }
    }
}
