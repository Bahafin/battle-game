using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Generals;
using BattleGame.Core.Hexes;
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

        /// <summary>
        /// Whether and how the side's general uses his once-per-battle ability this turn (the general's aiUse trigger).
        /// Pure and random-free, so a replay recomputes the same choice. Returns null at once when the side has no general.
        /// </summary>
        public static PendingAbility DecideAbility(BattleState s, int side)
        {
            var general = s.Gen?.Leader[side];
            if (general == null || general.Ability == null || s.AbilityUsed[side] || s.Pending[side] != null || s.Ended) return null;
            var a = general.Ability;

            bool go = false;
            switch (general.AiUse.Trigger)
            {
                case AiUse.AtTurn: go = s.Turn >= general.AiUse.Turn; break;
                case AiUse.LowestMorale:
                    foreach (var u in s.Units) if (u.Side == side && u.IsActive && u.Morale <= LowMoraleForAbility) { go = true; break; }
                    break;
                default: // first contact
                    foreach (var u in s.Units) if (u.Side == side && u.IsActive && s.AdjacentEnemies(u).Count > 0) { go = true; break; }
                    break;
            }
            if (!go) return null;
            if (a.Target == AbilityTarget.None) return new PendingAbility();

            Formation best = null;
            long bestScore = long.MinValue;
            foreach (var u in s.Units)
            {
                if (!u.OnField || !AbilityRules.CanUse(s, side, u.Id, out _)) continue;
                long score = u.Strength;
                if (a.Target == AbilityTarget.Own)
                {
                    if (s.AdjacentEnemies(u).Count > 0) score += 1000000;
                    if (general.AiUse.Trigger == AiUse.LowestMorale) score += (100 - u.Morale) * 1000L;
                }
                if (score > bestScore || (score == bestScore && string.CompareOrdinal(u.Id, best.Id) < 0)) { best = u; bestScore = score; }
            }
            return best == null ? null : new PendingAbility { TargetId = best.Id };
        }

        const int LowMoraleForAbility = 50;

        public static Order DecideOne(BattleState s, Formation u, bool useScript = true)
        {
            var order = DecideCore(s, u, useScript);
            // Only unit-turn battles use Wait and Defend; a Classic battle returns exactly what it always did.
            if (!s.UnitTurn || StanceMask == 0 || (useScript && Scripted(s, u) != null)) return order;
            return UnitTurnStance(s, u, order);
        }

        /// <summary>
        /// Balance tooling only (BalanceRunner --stances N, --no-stances): which unit-turn stances the AI may use. Bits 0 and 1: Defend for side 0 and 1;
        /// bits 2 and 3: Wait for side 0 and 1. 15 = all (the game); 0 measures what the stances change.
        /// </summary>
        public static int StanceMask = 15;

        // ---------------- Unit-turn: Wait and Defend (docs/design/balance-unit-turn.md) ----------------

        /// <summary>[SCENARIO] A Defend (free extra cover) is worth taking when the enemy is this close.</summary>
        const int DefendThreatRange = 2, OutnumberRange = 3;

        /// <summary>
        /// Modest use of the two unit-turn stances. Wait: a charging horse formation lets the foot hit the same target first, then
        /// charges last (the order it chose stays the same afterwards, a formation waits once per round). Defend: a formation that would
        /// hold with the enemy close defends when it stands on strong ground or an objective, or is outnumbered nearby.
        /// </summary>
        static Order UnitTurnStance(BattleState s, Formation u, Order order)
        {
            if (!u.IsActive || u.State == FormationState.Routing || u.LockedUntil > s.Turn) return order;

            if ((StanceMask & (4 << u.Side)) != 0 && order.Type == OrderType.Charge && u.Profile.Mounted && !SideHasWaited(s, u.Side))
            {
                var target = s.Find(order.TargetId);
                if (target != null && target.OnField && !target.Profile.Mounted && s.AdjacentEnemies(u).Count == 0 && !EngagedByFriend(s, u, target) && FrontCharge(s, u, target) && FriendStrikesFirst(s, u, target))
                    return Order.Wait(u.Id);
                return order;
            }

            if ((StanceMask & (1 << u.Side)) != 0 && order.Type == OrderType.Hold && order.Stance == OrderStance.None)
            {
                var near = s.NearestEnemy(u);
                if (near == null || near.Position.DistanceTo(u.Position) > DefendThreatRange) return order;
                bool strong = TerrainRules.DefensePercent(s.Map.TerrainAt(u.Position)) >= StrongGroundPercent;
                if (strong || OnOwnObjective(s, u) || Outnumbered(s, u)) return Order.Defend(u.Id);
            }
            return order;
        }

        /// <summary>The charge as planned would hit the front: waiting costs nothing, because no flank or rear is on offer yet.</summary>
        static bool FrontCharge(BattleState s, Formation u, Formation target) =>
            Tactics.BestAttackHex(s, u, target, Pathfinder.Reachable(s, u), true, out var hex) && Combat.PositionOf(target, hex) == AttackPosition.Front;

        /// <summary>Modest on purpose: at most one formation of a side waits in a round.</summary>
        static bool SideHasWaited(BattleState s, int side)
        {
            foreach (var id in s.Waited) if (s.Find(id)?.Side == side) return true;
            return false;
        }

        static bool EngagedByFriend(BattleState s, Formation u, Formation target)
        {
            foreach (var f in s.Units)
                if (f.Side == u.Side && f != u && f.OnField && f.Position.DistanceTo(target.Position) <= 1) return true;
            return false;
        }

        /// <summary>A friend that has not acted yet this round and whose own plan (script included) is a foot attack or charge on this same target.</summary>
        static bool FriendStrikesFirst(BattleState s, Formation u, Formation target)
        {
            for (int i = s.RoundPos; i < s.RoundQueue.Count; i++)
            {
                var f = s.Find(s.RoundQueue[i]);
                if (f == null || f == u || f.Side != u.Side || !f.IsActive || f.Profile.Mounted || f.Profile.Guns || f.LockedUntil > s.Turn) continue;
                var plan = DecideCore(s, f, true);
                if ((plan.Type == OrderType.Attack || plan.Type == OrderType.Charge) && plan.TargetId == target.Id) return true;
            }
            return false;
        }

        static bool Outnumbered(BattleState s, Formation u)
        {
            int foes = 0, friends = 0;
            foreach (var f in s.Units)
            {
                if (!f.OnField || !f.IsActive || f == u || f.Position.DistanceTo(u.Position) > OutnumberRange) continue;
                if (f.Side == u.Side) friends++; else foes++;
            }
            return foes > friends + 1;
        }

        static Order DecideCore(BattleState s, Formation u, bool useScript)
        {
            var scripted = useScript ? Scripted(s, u) : null;
            if (scripted != null && (u.IsActive || scripted.Type == OrderType.Rally)) return scripted;

            if (u.State == FormationState.Routing) return Order.Rally(u.Id);
            // Held back until a later turn: no orders, it just stands and fights.
            if (u.LockedUntil > s.Turn) return Order.Hold(u.Id);

            bool holdsPosition = u.HoldsPosition;
            var adjacent = s.AdjacentEnemies(u);
            if (u.State == FormationState.Shaken && u.Morale < 35)
                return adjacent.Count > 0 ? Order.Withdraw(u.Id) : Order.Rally(u.Id);

            Order best = Order.Hold(u.Id);
            int bestScore = HoldScore(s, u);

            var reach = Pathfinder.Reachable(s, u);
            // Horse archers weigh shooting against charging home; everyone else has one way to attack.
            int options = u.Profile.CanChargeFromRange && Tactics.IsRanged(u) ? 2 : 1;
            foreach (var enemy in s.Units)
            {
                if (enemy.Side == u.Side || !enemy.OnField) continue;
                for (int opt = 0; opt < options; opt++)
                {
                    bool meleeOnly = opt == 1;
                    if (!Tactics.BestAttackHex(s, u, enemy, reach, meleeOnly, out var hex)) continue;

                    bool moved = hex != u.Position;
                    // A unit told to hold its ground only fights from where it stands.
                    if (moved && holdsPosition) continue;
                    // Guns that move cannot fire this turn, so an attack that needs a move is worth nothing now.
                    if (moved && u.Profile.Guns) continue;
                    bool charge = moved && (meleeOnly || !Tactics.IsRanged(u));
                    var pos = Combat.PositionOf(enemy, hex);
                    // Horse gets no flank or rear against a unit that will form square.
                    if (u.Profile.Mounted && Combat.WouldSquare(s, enemy)) pos = AttackPosition.Front;
                    int inflicted = Combat.EstimateExchange(s, u, hex, enemy, charge, out int taken);
                    int score = inflicted * 1000 / System.Math.Max(1, enemy.StartStrength);
                    if (pos == AttackPosition.Flank) score += FlankValue;
                    if (pos == AttackPosition.Rear) score += RearValue;
                    if (taken > 0) score -= taken * 800 / System.Math.Max(1, u.StartStrength);
                    // Leaving an objective hex costs what holding it was worth.
                    if (moved && OnOwnObjective(s, u)) score -= HoldObjectiveScore;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = charge ? Order.Charge(u.Id, enemy.Id) : Order.Attack(u.Id, enemy.Id);
                    }
                }
            }

            if (best.Type == OrderType.Hold && bestScore <= 0)
            {
                // Nothing to hit this turn: close in on the nearest active enemy.
                var target = holdsPosition ? null : s.NearestEnemy(u);
                if (target != null && u.Profile.Guns) return GunsAdvance(s, u, reach, target);
                if (target != null) return Order.Move(u.Id, target.Position);
            }
            return best;
        }

        /// <summary>Guns close to about 3 hexes of the nearest enemy, never into an enemy's zone of control.</summary>
        static Order GunsAdvance(BattleState s, Formation u, List<ReachableHex> reach, Formation target)
        {
            Hex bestHex = u.Position;
            int bestKey = int.MinValue;
            foreach (var r in reach)
            {
                if (r.Hex != u.Position && s.InEnemyZoc(r.Hex, u.Side)) continue;
                int d = r.Hex.DistanceTo(target.Position);
                int key = (d < 2 ? -1000 : 0) - System.Math.Abs(d - u.Stats.Range) * 10 - r.Cost;
                if (key > bestKey) { bestKey = key; bestHex = r.Hex; }
            }
            return bestHex == u.Position ? Order.Hold(u.Id) : Order.Move(u.Id, bestHex);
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
            // Holding strong ground (town, works) with the enemy close is worth staying for, not walking off.
            if (TerrainRules.DefensePercent(s.Map.TerrainAt(u.Position)) >= StrongGroundPercent && s.NearestEnemy(u) is Formation near && near.Position.DistanceTo(u.Position) <= 3)
                score += HoldGroundScore;
            // A Square unit with horse within reach holds and forms square.
            bool square = Combat.WouldSquare(s, u);
            if (square) score += SquareHoldBonus;
            bool wasSquare = u.InSquare;
            u.InSquare = square;
            try
            {
                foreach (var e in s.AdjacentEnemies(u, activeOnly: false))
                {
                    if (Combat.PositionVs(u, e, e.Position) != AttackPosition.Front) continue;
                    int inflicted = Combat.ComputeLosses(s, u, u.Position, e, Combat.PositionOf(e, u.Position), Combat.IsFire(u, 1, false), false, Combat.HoldPercent(u), 100);
                    score = System.Math.Max(score, inflicted * 1000 / System.Math.Max(1, e.StartStrength) + 20);
                }
            }
            finally { u.InSquare = wasSquare; }
            return score;
        }

        const int StrongGroundPercent = 135, HoldGroundScore = 150, SquareHoldBonus = 150;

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
