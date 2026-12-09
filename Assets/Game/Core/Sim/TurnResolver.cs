using System;
using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Sim
{
    /// <summary>
    /// Resolves one command turn. Both sides give orders first; then formations act one at a time in initiative
    /// order (cavalry, ranged, infantry, heavy infantry, alternating sides), then the morale phase runs.
    /// </summary>
    public static class TurnResolver
    {
        /// <summary>Applies the scripted events for the current turn. Call once at the start of every turn.</summary>
        public static void BeginTurn(BattleState s, List<BattleEvent> log)
        {
            int stamped = log.Count;
            Arrivals(s, log);
            BeginTurnEvents(s, log);
            Stamp(s, log, ref stamped);
        }

        /// <summary>
        /// Reinforcements enter before orders are given, so the player can order them this turn. A unit appears at its hex, or the nearest
        /// free hex it can enter within 2 (fixed distance, row, column order); if none is free it waits a turn. No random numbers.
        /// </summary>
        static void Arrivals(BattleState s, List<BattleEvent> log)
        {
            foreach (var u in s.Units)
            {
                if (u.State != FormationState.Reserve || u.ArrivesTurn > s.Turn) continue;
                var at = ArrivalHex(s, u);
                if (!at.HasValue) continue;
                u.Position = at.Value;
                u.State = FormationState.Ready;
                log.Add(new BattleEvent { Kind = BattleEventKind.Message, UnitId = u.Id, From = u.Position, Text = u.Name + " arrives" });
            }
        }

        static Hex? ArrivalHex(BattleState s, Formation u)
        {
            Hex? best = null;
            int bestDist = int.MaxValue;
            foreach (var h in s.Map.AllHexes())
            {
                int d = h.DistanceTo(u.Position);
                if (d > 2 || d >= bestDist) continue; // AllHexes runs row by row, so the first hit at a distance wins the tie
                if (s.UnitAt(h) != null || !TerrainRules.IsPassable(s.Map.TerrainAt(h), u.Profile) || TerrainRules.IsWallLine(s.Map.TerrainAt(h))) continue;
                best = h;
                bestDist = d;
            }
            return best;
        }

        static void BeginTurnEvents(BattleState s, List<BattleEvent> log)
        {
            foreach (var e in s.Def.Events)
            {
                if (e.Turn != s.Turn) continue;
                log.Add(new BattleEvent { Kind = BattleEventKind.Message, Text = e.Text });
                if (e.MoraleChange == 0) continue;
                foreach (var u in s.Units)
                {
                    if (!u.IsActive || (e.Side >= 0 && u.Side != e.Side)) continue;
                    if (e.Units.Count > 0 && !e.Units.Contains(u.Id)) continue;
                    u.Morale += e.MoraleChange;
                    Morale.Update(s, u, log);
                }
            }
        }

        public static TurnReport Resolve(BattleState s, IList<Order> orders)
        {
            if (s.Ended) throw new InvalidOperationException("The battle has ended");
            var report = new TurnReport { Turn = s.Turn };
            var log = report.Events;

            var byUnit = new Dictionary<string, Order>();
            foreach (var o in orders) if (o != null && o.UnitId != null) byUnit[o.UnitId] = o;
            // A unit held back until a later turn takes no orders (the session refuses them; scripts and the AI are dropped here).
            foreach (var u in s.Units) if (u.LockedUntil > s.Turn && u.IsActive) byUnit.Remove(u.Id);
            foreach (var u in s.Units) if (byUnit.TryGetValue(u.Id, out var given)) report.Orders.Add(given);

            foreach (var u in s.Units) { u.Holding = false; u.InSquare = false; }
            // Holding is declared before anyone moves, so it protects against attacks this turn.
            foreach (var u in s.Units)
                if (u.IsActive && (!byUnit.TryGetValue(u.Id, out var o) || o.Type == OrderType.Hold)) u.Holding = true;
            // A holding Square unit with enemy horse close forms square for the turn (no order needed).
            foreach (var u in s.Units)
                if (u.Holding && u.Profile.Square) u.InSquare = Combat.WouldSquare(s, u);

            // General abilities fire now: after holding is declared (a dropped order gets no hold defence), before anyone moves.
            Generals.AbilityRules.FireAll(s, byUnit, log);

            int stamped = 0;
            var queue = InitiativeOrder(s);
            var deferrals = new Dictionary<string, int>();
            for (int i = 0; i < queue.Count; i++)
            {
                var u = queue[i];
                if (!u.OnField) continue;
                byUnit.TryGetValue(u.Id, out var order);
                if (order == null) order = Order.Hold(u.Id);
                // A formation moving into a hex a friend is about to leave waits until that friend has acted,
                // so a column can advance in one turn. The cap stops two formations swapping places forever.
                if (order.Type == OrderType.Move && u.State != FormationState.Routing)
                {
                    var blocker = s.UnitAt(order.Destination);
                    deferrals.TryGetValue(u.Id, out int n);
                    if (blocker != null && blocker != u && blocker.Side == u.Side && n < 4)
                    {
                        int j = queue.IndexOf(blocker, i + 1);
                        if (j > i)
                        {
                            deferrals[u.Id] = n + 1;
                            queue.Insert(j + 1, u);
                            continue;
                        }
                    }
                }
                if (u.State == FormationState.Routing)
                {
                    if (order.Type == OrderType.Rally) Morale.Rally(s, u, log);
                    Stamp(s, log, ref stamped);
                    continue;
                }
                Execute(s, u, order, log);
                Stamp(s, log, ref stamped);
            }

            MoralePhase(s, log);
            Stamp(s, log, ref stamped);
            EndOfTurn(s, report);
            Stamp(s, log, ref stamped);
            return report;
        }

        /// <summary>Records the formations' state on every event logged since the last stamp.</summary>
        public static void Stamp(BattleState s, List<BattleEvent> log, ref int from)
        {
            for (; from < log.Count; from++)
            {
                var e = log[from];
                if (e.UnitId != null) e.Unit = FormationSnapshot.Of(s.Find(e.UnitId));
                if (e.OtherId != null) e.Other = FormationSnapshot.Of(s.Find(e.OtherId));
            }
        }

        /// <summary>Initiative class first; within a class the sides alternate, the leading side swapping each turn.</summary>
        public static List<Formation> InitiativeOrder(BattleState s)
        {
            var result = new List<Formation>();
            for (int cls = 0; cls <= 3; cls++)
            {
                var a = new List<Formation>();
                var b = new List<Formation>();
                int lead = (s.Turn % 2 == 1) ? 0 : 1;
                if (s.Gen != null)
                {
                    // H18: a side that seized the initiative leads every class this turn.
                    bool seize0 = s.SideMods(0)?.SeizeInitiative == true, seize1 = s.SideMods(1)?.SeizeInitiative == true;
                    if (seize0 != seize1) lead = seize0 ? 0 : 1;
                }
                foreach (var u in s.Units)
                {
                    if (!u.OnField || u.Stats.Initiative != cls) continue;
                    if (u.Side == lead) a.Add(u); else b.Add(u);
                }
                for (int i = 0; i < Math.Max(a.Count, b.Count); i++)
                {
                    if (i < a.Count) result.Add(a[i]);
                    if (i < b.Count) result.Add(b[i]);
                }
            }
            return result;
        }

        static void Execute(BattleState s, Formation u, Order order, List<BattleEvent> log)
        {
            switch (order.Type)
            {
                case OrderType.Hold:
                    HoldAndFight(s, u, log);
                    break;

                case OrderType.Move:
                {
                    var reach = Pathfinder.Reachable(s, u);
                    Tactics.MoveTo(s, u, reach, Tactics.ClosestTo(reach, order.Destination), log);
                    break;
                }

                case OrderType.Attack:
                case OrderType.Charge:
                {
                    var target = s.Find(order.TargetId);
                    if (target == null || !target.OnField || target.Side == u.Side) { HoldAndFight(s, u, log); break; }
                    var reach = Pathfinder.Reachable(s, u);
                    int moved;
                    // Horse archers ordered to charge close to melee; everyone else picks their normal attack hex.
                    bool meleeOnly = Tactics.IsMeleeOnlyCharge(u, order.Type);
                    Hex hex;
                    bool haveHex;
                    if (order.AttackHex.HasValue)
                    {
                        // The player picked the approach. If it is impossible, say why and attack the usual way.
                        var chosen = order.AttackHex.Value;
                        if (u.Position == chosen && (meleeOnly ? u.Position.DistanceTo(target.Position) == 1 : Combat.CanStrike(u, u.Position, target))) { hex = chosen; haveHex = true; }
                        else if (Tactics.TryChosenAttackHex(u, target, reach, meleeOnly, chosen, out var why)) { hex = chosen; haveHex = true; }
                        else
                        {
                            log.Add(new BattleEvent { Kind = BattleEventKind.Message, UnitId = u.Id, Text = u.Name + " " + why + "; attacks the usual way" });
                            haveHex = Tactics.BestAttackHex(s, u, target, reach, meleeOnly, out hex);
                        }
                    }
                    else haveHex = Tactics.BestAttackHex(s, u, target, reach, meleeOnly, out hex);
                    if (haveHex) moved = Tactics.MoveTo(s, u, reach, hex, log);
                    else moved = Tactics.MoveTo(s, u, reach, Tactics.ClosestTo(reach, target.Position), log);
                    // Guns that moved this turn cannot fire (limbered).
                    if (u.IsActive && Combat.CanStrike(u, u.Position, target) && !(u.Profile.Guns && moved > 0))
                    {
                        bool charge = order.Type == OrderType.Charge && moved > 0 && Tactics.CanCharge(u);
                        Combat.Resolve(s, u, target, charge, 100, log);
                    }
                    break;
                }

                case OrderType.Withdraw:
                {
                    var reach = Pathfinder.Reachable(s, u);
                    int maxSteps = u.Profile.Mounted ? 2 : 1;
                    var wm = s.ModsOf(u);
                    if (wm != null) maxSteps += wm.WithdrawAdd;
                    Tactics.MoveTo(s, u, reach, Tactics.RetreatHex(s, u, reach, maxSteps), log, keepFacing: true);
                    break;
                }

                case OrderType.Rally:
                    Morale.Rally(s, u, log);
                    break;
            }
        }

        /// <summary>Holding formations strike the weakest enemy in their front arc.</summary>
        static void HoldAndFight(BattleState s, Formation u, List<BattleEvent> log)
        {
            Formation best = null;
            foreach (var e in s.AdjacentEnemies(u, activeOnly: false))
            {
                if (Combat.PositionVs(u, e, e.Position) != AttackPosition.Front) continue;
                if (best == null || e.Morale < best.Morale) best = e;
            }
            if (best == null && Tactics.IsRanged(u))
            {
                foreach (var e in s.Units)
                {
                    if (e.Side == u.Side || !e.OnField || !Combat.CanStrike(u, u.Position, e)) continue;
                    if (best == null || e.Morale < best.Morale) best = e;
                }
            }
            if (best != null) Combat.Resolve(s, u, best, false, Combat.HoldPercent(u), log);
        }

        static void MoralePhase(BattleState s, List<BattleEvent> log)
        {
            // 1. Encirclement: enemies on three sides, or front and rear at once.
            foreach (var u in s.Units)
            {
                if (!u.IsActive) continue;
                var enemies = s.AdjacentEnemies(u);
                if (enemies.Count < 2) continue;
                bool rear = false;
                var dirs = new HashSet<int>();
                foreach (var e in enemies)
                {
                    dirs.Add(u.Position.DirectionToNeighbor(e.Position));
                    if (Combat.PositionOf(u, e.Position) == AttackPosition.Rear) rear = true;
                }
                if (dirs.Count >= 3 || (rear && dirs.Count >= 2))
                {
                    int enc = 10;
                    var encMine = s.ModsOf(u);
                    var encTheirs = s.SideMods(1 - u.Side);
                    if (encMine != null) enc -= encMine.EncircledCut;
                    if (encTheirs != null) enc += encTheirs.EncircleAdd;
                    u.Morale -= Math.Max(0, enc);
                    var st = s.Stats[1 - u.Side];
                    st.Encirclements++;
                    st.FlairPoints += 3;
                    log.Add(new BattleEvent { Kind = BattleEventKind.Surrounded, UnitId = u.Id, From = u.Position, Text = u.Name + " is surrounded" });
                    Morale.Update(s, u, log);
                }
            }

            // 2. Routing formations flee toward their own edge, and leave the field once they reach it.
            foreach (var u in s.Units)
            {
                if (u.State != FormationState.Routing) continue;
                int homeRow = Tactics.HomeRow(s, u.Side);
                if (u.Position.Row == homeRow)
                {
                    u.State = FormationState.Fled;
                    s.Stats[u.Side].FledStrength += u.Strength;
                    log.Add(new BattleEvent { Kind = BattleEventKind.Fled, UnitId = u.Id, From = u.Position, Text = u.Name + " flees the field" });
                    continue;
                }
                bool cavalryAdjacent = false;
                foreach (var e in s.AdjacentEnemies(u)) if (e.Profile.Mounted) cavalryAdjacent = true;
                if (cavalryAdjacent) CutDown(s, u, CutDownPermille(s, u, 100, true), log);
                if (!u.OnField) continue;

                var reach = Pathfinder.Reachable(s, u, ignoreZoc: true);
                var to = Tactics.RetreatHex(s, u, reach, 99);
                if (to == u.Position && s.AdjacentEnemies(u).Count > 0) CutDown(s, u, CutDownPermille(s, u, 150, false), log);
                else Tactics.MoveTo(s, u, reach, to, log);
            }

            // 3. Formations out of contact recover a little.
            foreach (var u in s.Units)
            {
                if (!u.IsActive || s.AdjacentEnemies(u).Count > 0) continue;
                var rec = s.ModsOf(u);
                u.Morale = Math.Min(u.StartMorale, u.Morale + 5 + (rec != null ? rec.RecoveryAdd : 0));
                if (u.State == FormationState.Shaken && u.Morale > Morale.ShakenThreshold) u.State = FormationState.Ready;
            }

            // 4. Objective hexes belong to whoever last stood on them unbroken.
            foreach (var u in s.Units)
                if (u.IsActive && s.Control.ContainsKey(u.Position)) s.Control[u.Position] = u.Side;
        }

        /// <summary>H15 (the router's own side) and H16 (the best adjacent enemy cavalry) scale the cut-down. Unchanged in a Classic battle.</summary>
        static int CutDownPermille(BattleState s, Formation u, int basePermille, bool cavalry)
        {
            if (s.Gen == null) return basePermille;
            long p = basePermille;
            var own = s.ModsOf(u);
            if (own != null) p = p * own.CutDownOwnPct / 100;
            if (cavalry)
            {
                int best = 100;
                foreach (var e in s.AdjacentEnemies(u))
                {
                    var em = s.ModsOf(e);
                    if (e.Profile.Mounted && em != null && em.CutDownCavPct > best) best = em.CutDownCavPct;
                }
                p = p * best / 100;
            }
            return (int)p;
        }

        static void CutDown(BattleState s, Formation u, int permille, List<BattleEvent> log)
        {
            int losses = (int)((long)u.Strength * permille / 1000);
            u.Strength -= losses;
            log.Add(new BattleEvent { Kind = BattleEventKind.CutDown, UnitId = u.Id, From = u.Position, DefenderLosses = losses, Text = u.Name + " is cut down as it flees: " + losses + " lost" });
            Morale.Update(s, u, log);
        }

        static void EndOfTurn(BattleState s, TurnReport report)
        {
            for (int side = 0; side < 2; side++)
            {
                if (s.Stats[side].BrokenOnTurn == 0 && s.IsBroken(side)) s.Stats[side].BrokenOnTurn = s.Turn;
                if (s.Stats[side].CompletedTurn == 0 && Objectives.Evaluate(s, side, s.Turn) >= 1000) s.Stats[side].CompletedTurn = s.Turn;
            }

            bool b0 = s.IsBroken(0), b1 = s.IsBroken(1);
            if (b0 || b1 || s.Turn >= s.Def.MaxTurns)
            {
                s.Ended = true;
                s.Winner = DecideWinner(s, b0, b1);
                report.BattleEnded = true;
                var winner = s.Def.Sides[s.Winner];
                report.Events.Add(new BattleEvent { Kind = BattleEventKind.BattleEnded, Text = winner.Name + " wins the battle" });
            }
            Generals.AbilityRules.EndTurn(s);
            // Square is a per-turn state: clear it so previews and the next turn's AI see no stale squares.
            foreach (var u in s.Units) u.InSquare = false;
            s.Turn++;
        }

        static int DecideWinner(BattleState s, bool b0, bool b1)
        {
            if (b0 && !b1) return 1;
            if (b1 && !b0) return 0;
            if (!b0)
            {
                int o0 = Objectives.Evaluate(s, 0, s.Turn), o1 = Objectives.Evaluate(s, 1, s.Turn);
                if (o0 != o1) return o0 > o1 ? 0 : 1;
            }
            int p0 = s.BrokenPermille(0), p1 = s.BrokenPermille(1);
            if (p0 != p1) return p0 < p1 ? 0 : 1;
            return s.Def.HistoricalWinner;
        }
    }
}
