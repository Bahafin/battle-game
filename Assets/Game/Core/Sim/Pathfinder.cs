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
    }

    /// <summary>
    /// Finds every hex a formation can reach this turn. Rules:
    /// occupied hexes block, and entering a hex next to an active enemy (its zone of control) ends movement.
    /// Results come back in a fixed order so that callers stay deterministic.
    /// </summary>
    public static class Pathfinder
    {
        public static List<ReachableHex> Reachable(BattleState state, Formation unit, bool ignoreZoc = false)
        {
            int budget = unit.Stats.MovePoints;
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
                    if (state.UnitAt(next) != null) continue;
                    int cost = cur.Cost + Rules.TerrainRules.MoveCost(state.Map.TerrainAt(next), unit.Type);
                    // A unit may always move one hex if it has not moved yet, even into costly terrain.
                    if (cost > budget && !(startHex && cur.Cost == 0)) continue;
                    if (best.TryGetValue(next, out var known) && known.Cost <= cost) continue;
                    var node = new ReachableHex { Hex = next, Cost = cost, Steps = cur.Steps + 1, Previous = cur.Hex, HasPrevious = true };
                    best[next] = node;
                    open.Add(node);
                }
            }
            return result;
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
            var byHex = new Dictionary<Hex, ReachableHex>();
            foreach (var r in reachable) byHex[r.Hex] = r;
            var path = new List<Hex>();
            if (!byHex.TryGetValue(target, out var node)) return path;
            while (node.HasPrevious)
            {
                path.Add(node.Hex);
                node = byHex[node.Previous];
            }
            path.Reverse();
            return path;
        }
    }
}
