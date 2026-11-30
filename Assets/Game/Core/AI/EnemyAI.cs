using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;

namespace BattleGame.Core.AI
{
    /// <summary>
    /// Scored-move AI: each formation scores every attack it could make this turn against holding its ground,
    /// and picks the best. Scripted historical orders in the battle file take priority.
    /// Uses no randomness, so the same state always gives the same orders.
    /// </summary>
    public static class EnemyAI
    {
        const int HoldObjectiveScore = 400;
        const int FlankValue = 80, RearValue = 150;

        /// <param name="useScript">false ignores the battle file's historical orders (a player's stand-in, for balance runs).</param>
        public static List<Order> Decide(BattleState s, int side, bool useScript = true)
        {
            var orders = new List<Order>();
            foreach (var u in s.Units)
            {
                if (u.Side != side || !u.OnField) continue;
                orders.Add(DecideOne(s, u, useScript));
            }
            return orders;
        }

        public static Order DecideOne(BattleState s, Formation u, bool useScript = true)
        {
            var scripted = useScript ? Scripted(s, u) : null;
            if (scripted != null && (u.IsActive || scripted.Type == OrderType.Rally)) return scripted;

            if (u.State == FormationState.Routing) return Order.Rally(u.Id);

            var adjacent = s.AdjacentEnemies(u);
            if (u.State == FormationState.Shaken && u.Morale < 35)
                return adjacent.Count > 0 ? Order.Withdraw(u.Id) : Order.Rally(u.Id);

            Order best = Order.Hold(u.Id);
            int bestScore = HoldScore(s, u);

            var reach = Pathfinder.Reachable(s, u);
            foreach (var enemy in s.Units)
            {
                if (enemy.Side == u.Side || !enemy.OnField) continue;
                if (!Tactics.BestAttackHex(s, u, enemy, reach, out var hex)) continue;

                bool moved = hex != u.Position;
                bool ranged = hex.DistanceTo(enemy.Position) > 1;
                bool charge = moved && !Tactics.IsRanged(u);
                var pos = Combat.PositionOf(enemy, hex);
                int inflicted = Combat.ComputeLosses(s, u, hex, enemy, pos, ranged, charge, 100, 100);
                int score = inflicted * 1000 / System.Math.Max(1, enemy.StartStrength);
                if (pos == AttackPosition.Flank) score += FlankValue;
                if (pos == AttackPosition.Rear) score += RearValue;

                if (!ranged && enemy.IsActive && pos != AttackPosition.Rear)
                {
                    int retaliate = pos == AttackPosition.Front ? Combat.RetaliateFrontPercent : Combat.RetaliateFlankPercent;
                    var backPos = Combat.PositionOf(hex, hex.RoughDirectionTo(enemy.Position), enemy.Position);
                    int taken = Combat.ComputeLosses(s, enemy, enemy.Position, u, backPos, false, false, retaliate, 100);
                    score -= taken * 800 / System.Math.Max(1, u.StartStrength);
                }
                // Leaving an objective hex costs what holding it was worth.
                if (moved && OnOwnObjective(s, u)) score -= HoldObjectiveScore;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = charge ? Order.Charge(u.Id, enemy.Id) : Order.Attack(u.Id, enemy.Id);
                }
            }

            if (best.Type == OrderType.Hold && bestScore <= 0)
            {
                // Nothing to hit this turn: close in on the nearest active enemy.
                var target = s.NearestEnemy(u);
                if (target != null) return Order.Move(u.Id, target.Position);
            }
            return best;
        }

        static Order Scripted(BattleState s, Formation u)
        {
            foreach (var so in s.Def.AiScript)
            {
                if (so.Turn != s.Turn || so.UnitId != u.Id) continue;
                return new Order { UnitId = u.Id, Type = so.Order, TargetId = so.TargetId, Destination = so.Destination };
            }
            return null;
        }

        static int HoldScore(BattleState s, Formation u)
        {
            int score = OnOwnObjective(s, u) ? HoldObjectiveScore : 0;
            foreach (var e in s.AdjacentEnemies(u, activeOnly: false))
            {
                if (Combat.PositionOf(u, e.Position) != AttackPosition.Front) continue;
                int inflicted = Combat.ComputeLosses(s, u, u.Position, e, Combat.PositionOf(e, u.Position), false, false, Combat.HoldAttackPercent, 100);
                score = System.Math.Max(score, inflicted * 1000 / System.Math.Max(1, e.StartStrength) + 20);
            }
            return score;
        }

        static bool OnOwnObjective(BattleState s, Formation u)
        {
            foreach (var o in s.Def.Sides[u.Side].Objectives)
            {
                if (o.Type != ObjectiveType.Hold && o.Type != ObjectiveType.Capture) continue;
                if (o.Hexes.Contains(u.Position)) return true;
            }
            return false;
        }
    }
}
