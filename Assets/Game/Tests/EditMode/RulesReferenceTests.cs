using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BattleGame.Core.Hexes;
using BattleGame.Core.Json;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>
    /// The manual must never disagree with the rules. These tests rebuild each fact the manual states through an independent
    /// path (TestBattles fields, real turns, real orders) and compare it with RulesReference; they also check that the
    /// exported tables and the manual text in docs/design are up to date.
    /// </summary>
    public class RulesReferenceTests
    {
        const string Regenerate = "Regenerate with: dotnet run --project tools/dotnet/BalanceRunner -- --manual";

        /// <summary>The entry of a counter class's ancient profile (the ids the manual always used).</summary>
        static UnitTypeInfo UnitInfo(UnitType t) => RulesReference.Units().Single(u => u.Profile == UnitRules.ClassProfile(t));
        static TerrainInfo TerrainInfo(Terrain t) => RulesReference.Terrains().Single(x => x.Terrain == t);
        static OrderInfo OrderInfo(OrderType t) => RulesReference.Orders().Single(o => o.Type == t);

        // ---------------- tables vs rule tables ----------------

        [Test]
        public void EveryUnitTypeIsListedWithItsRealStats()
        {
            CollectionAssert.AreEqual(UnitRules.AllProfiles, RulesReference.Units().Select(u => u.Profile).ToList(), "one entry per unit profile");
            Assert.AreEqual(10, RulesReference.Units().Count);
            CollectionAssert.AllItemsAreUnique(RulesReference.Units().Select(u => u.Id));
            // The four ancient entries keep the ids every manual token was written with.
            CollectionAssert.AreEqual(new[] { "infantry", "heavy_infantry", "cavalry", "ranged" }, RulesReference.Units().Take(4).Select(u => u.Id));
            foreach (var u in RulesReference.Units())
            {
                var st = u.Profile.Stats;
                Assert.AreEqual(u.Profile.Class, u.Type, u.Id);
                Assert.AreEqual(u.Profile.Id, u.ProfileId, u.Id);
                Assert.AreEqual(RulesReference.IdOf(u.Profile.Class), u.ClassId, u.Id);
                Assert.AreEqual(u.Profile.Mounted, u.Mounted, u.Id);
                Assert.AreEqual(u.Profile.Spear, u.Spear, u.Id);
                Assert.AreEqual(u.Profile.Firearm, u.Firearm, u.Id);
                Assert.AreEqual(u.Profile.Guns, u.Guns, u.Id);
                Assert.AreEqual(u.Profile.CanChargeFromRange, u.CanChargeFromRange, u.Id);
                Assert.AreEqual(u.Profile.FirepowerPercent, u.FirepowerPercent, u.Id);
                if (!u.Profile.IsAncient) Assert.AreEqual(u.Profile.Id, u.Id, "a new profile is listed under its own id");
                Assert.AreEqual(st.MovePoints, u.MovePoints, u.Id);
                Assert.AreEqual(st.Attack, u.Attack, u.Id);
                Assert.AreEqual(st.Defense, u.Defense, u.Id);
                Assert.AreEqual(st.Range, u.Range, u.Id);
                Assert.AreEqual(st.ChargeBonus, u.ChargeBonusPercent, u.Id);
                Assert.AreEqual(st.Initiative, u.Initiative, u.Id);
                Assert.IsFalse(string.IsNullOrEmpty(u.Name), u.Id);
            }
        }

        [Test]
        public void TurnOrderFollowsInitiative()
        {
            var units = RulesReference.Units();
            foreach (var a in units)
                foreach (var b in units)
                    Assert.AreEqual(Math.Sign(a.Initiative - b.Initiative), Math.Sign(a.ActsInGroup - b.ActsInGroup), a.Id + " vs " + b.Id);
        }

        [Test]
        public void EveryTerrainIsListedWithItsRealCostsAndDefence()
        {
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(Terrain)), RulesReference.Terrains().Select(t => t.Terrain));
            foreach (var t in RulesReference.Terrains())
            {
                Assert.AreEqual(TerrainRules.DefensePercent(t.Terrain), t.DefensePercent, t.Id);
                foreach (var u in RulesReference.Units())
                {
                    Assert.AreEqual(TerrainRules.MoveCost(t.Terrain, u.Profile), t.MoveCost[u.Id], t.Id + " " + u.Id);
                    if (TerrainRules.MoveCost(t.Terrain, u.Profile) >= TerrainRules.Impassable)
                        Assert.AreEqual(0, t.HexesPerTurn[u.Id], t.Id + " is impassable");
                    else
                        Assert.GreaterOrEqual(t.HexesPerTurn[u.Id], 1, "every formation can always move one hex");
                }
                // A unit 25% harder to hurt takes 80% damage: the measured figure must be the inverse of the table, give or take rounding.
                Assert.AreEqual(10000.0 / t.DefensePercent, t.DamageTakenPercent, 1.0, t.Id);
            }
        }

        [Test]
        public void HexesPerTurnMatchesAWalkOnARealField()
        {
            var def = TestBattles.Field(9, 9);
            TestBattles.Unit(def, "c", 0, UnitType.Cavalry, 4, 8, HexDir.N);
            TestBattles.Unit(def, "i", 0, UnitType.Infantry, 0, 8, HexDir.N);
            var s = TestBattles.State(def);
            Assert.AreEqual(UnitInfo(UnitType.Cavalry).OpenHexesPerTurn, Pathfinder.Reachable(s, s.Find("c")).Max(r => r.Steps));
            Assert.AreEqual(UnitInfo(UnitType.Infantry).OpenHexesPerTurn, Pathfinder.Reachable(s, s.Find("i")).Max(r => r.Steps));
            foreach (var u in RulesReference.Units())
            {
                var d = TestBattles.Field(21, 21);
                TestBattles.Unit(d, "u", 0, u.Profile, 10, 10, HexDir.N);
                var st = TestBattles.State(d);
                Assert.AreEqual(u.OpenHexesPerTurn, Pathfinder.Reachable(st, st.Find("u")).Max(r => r.Steps), u.Id);
            }
        }

        [Test]
        public void WaterIsAWallForEveryUnit()
        {
            var water = TerrainInfo(Terrain.Water);
            foreach (var u in RulesReference.Units())
            {
                Assert.GreaterOrEqual(water.MoveCost[u.Id], TerrainRules.Impassable, u.Id);
                Assert.AreEqual(0, water.HexesPerTurn[u.Id], u.Id);
                var def = TestBattles.Field();
                TestBattles.Unit(def, "u", 0, u.Profile, 4, 4, HexDir.N);
                foreach (int dir in new[] { HexDir.N, HexDir.NE, HexDir.SE, HexDir.S, HexDir.SW, HexDir.NW })
                {
                    var h = Hex.FromOffset(4, 4).Neighbor(dir);
                    TestBattles.SetTerrain(def, h.Col, h.Row, Terrain.Water);
                }
                var s = TestBattles.State(def);
                Assert.IsFalse(Pathfinder.Reachable(s, s.Find("u")).Any(r => r.Steps > 0), u.Id + " is walled in by water");
            }
        }

        [Test]
        public void EveryOrderHasPlainWords()
        {
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(OrderType)), RulesReference.Orders().Select(o => o.Type));
            foreach (var o in RulesReference.Orders())
            {
                Assert.IsFalse(string.IsNullOrEmpty(o.Summary), o.Id);
                Assert.IsFalse(string.IsNullOrEmpty(o.WhenToUse), o.Id);
                Assert.IsTrue(Order.TryParseType(o.Id, out var parsed) && parsed == o.Type, o.Id + " must be the order's own name");
            }
        }

        // ---------------- matchup matrix vs Combat ----------------

        /// <summary>Builds the matchup on a real field with real geometry, so the attack position comes from the hexes.</summary>
        static (BattleGame.Core.Sim.BattleState s, Formation a, Formation d) Pair(UnitType attacker, UnitType defender, AttackPosition pos, bool shooting)
        {
            var def = TestBattles.Field();
            var target = Hex.FromOffset(4, 4);
            int dir = Enumerable.Range(0, 6).First(k => Combat.PositionOf(target, HexDir.N, target.Neighbor(k)) == pos);
            var from = target.Neighbor(dir);
            if (shooting) from = from.Neighbor(dir);
            TestBattles.Unit(def, "a", 0, attacker, from.Col, from.Row, HexDir.Opposite(dir));
            TestBattles.Unit(def, "d", 1, defender, 4, 4, HexDir.N);
            var s = TestBattles.State(def);
            return (s, s.Find("a"), s.Find("d"));
        }

        [Test]
        public void MatchupDamageIsWhatCombatDealsOnARealField()
        {
            foreach (var m in RulesReference.Matchups())
                foreach (var (pos, cell) in new[] { (AttackPosition.Front, m.Front), (AttackPosition.Flank, m.Flank), (AttackPosition.Rear, m.Rear) })
                {
                    var (s, a, d) = Pair(m.Attacker, m.Defender, pos, m.Ranged);
                    bool ranged = a.Position.DistanceTo(d.Position) > 1;
                    Assert.AreEqual(m.Ranged, ranged);
                    var where = Combat.PositionOf(d, a.Position);
                    Assert.AreEqual(pos, where);
                    int expected = Combat.ComputeLosses(s, a, a.Position, d, where, ranged, false, 100, 100);
                    Assert.AreEqual(expected, cell.Dealt, m.Attacker + " vs " + m.Defender + " " + pos);
                }
        }

        [Test]
        public void MatchupDamageMatchesAResolvedAttackWithinTheLuckBand()
        {
            var c = RulesReference.CombatRules();
            foreach (var m in RulesReference.Matchups())
                for (ulong seed = 1; seed <= 5; seed++)
                {
                    var (s0, a0, d0) = Pair(m.Attacker, m.Defender, AttackPosition.Flank, m.Ranged);
                    var s = new BattleState(s0.Def, 0, Difficulty.Normal, seed);
                    var ev = Combat.Resolve(s, s.Find("a"), s.Find("d"), false, 100, TestBattles.Log());
                    Assert.AreEqual(AttackPosition.Flank, ev.Position);
                    Assert.GreaterOrEqual(ev.DefenderLosses, m.Flank.Dealt * c.RandomMinPercent / 100 - 1, m.Attacker + " vs " + m.Defender);
                    Assert.LessOrEqual(ev.DefenderLosses, m.Flank.Dealt * c.RandomMaxPercent / 100 + 1, m.Attacker + " vs " + m.Defender);
                    if (m.Ranged) Assert.AreEqual(0, ev.AttackerLosses, "nobody strikes back at range");
                }
        }

        [Test]
        public void HandWorkedExampleMatches()
        {
            // 5000 line infantry hit 5000 line infantry head-on: 5000 men x 80 per mille x 10/10 attack/defence = 400.
            Assert.AreEqual(400, RulesReference.Matchup(UnitType.Infantry, UnitType.Infantry).Front.Dealt);
            Assert.AreEqual(600, RulesReference.Matchup(UnitType.Infantry, UnitType.Infantry).Flank.Dealt);
            Assert.AreEqual(800, RulesReference.Matchup(UnitType.Infantry, UnitType.Infantry).Rear.Dealt);
        }

        [Test]
        public void RatiosAndRatingsFollowTheirDefinition()
        {
            foreach (var m in RulesReference.Matchups())
            {
                var back = RulesReference.Matchup(m.Defender, m.Attacker);
                Assert.AreEqual(back.Front.Dealt, m.Mirror);
                foreach (var cell in new[] { m.Front, m.Flank, m.Rear, m.ChargeFront, m.ChargeFlank, m.ChargeRear })
                {
                    Assert.AreEqual(cell.Dealt * 1000L / Math.Max(1, m.Mirror), cell.RatioPermille);
                    Assert.AreEqual(RulesReference.RatingOf(cell.RatioPermille), cell.Rating);
                }
                // Symmetric thresholds: strong one way is weak the other way, head-on.
                if (m.Front.Rating == RulesReference.Strong) Assert.AreEqual(RulesReference.Weak, back.Front.Rating, m.Attacker + " vs " + m.Defender);
                if (m.Attacker == m.Defender) Assert.AreEqual(RulesReference.Even, m.Front.Rating);
                // A charge never does less than a plain attack, and only a frontal one can lose its bonus.
                Assert.GreaterOrEqual(m.ChargeFront.Dealt, m.Front.Dealt);
                Assert.GreaterOrEqual(m.ChargeFlank.Dealt, m.Flank.Dealt);
                Assert.GreaterOrEqual(m.ChargeRear.Dealt, m.Rear.Dealt);
            }
        }

        [Test]
        public void StrikeBackMatchesResolve()
        {
            // Roll-free check: the strike back the matrix shows is the one Combat.Resolve makes, give or take the two luck rolls.
            var c = RulesReference.CombatRules();
            var m = RulesReference.Matchup(UnitType.Cavalry, UnitType.Infantry);
            var (s, a, d) = Pair(UnitType.Cavalry, UnitType.Infantry, AttackPosition.Front, false);
            var ev = Combat.Resolve(s, a, d, false, 100, TestBattles.Log());
            Assert.Greater(ev.AttackerLosses, 0);
            Assert.AreEqual(m.Front.TakenBack, ev.AttackerLosses, m.Front.TakenBack * (c.RandomMaxPercent - 100) / 50.0 + 2);
            Assert.AreEqual(0, RulesReference.Matchup(UnitType.Cavalry, UnitType.Infantry).Rear.TakenBack);
            Assert.IsFalse(c.StrikeBackFromRear);
            Assert.IsFalse(c.StrikeBackAtRange);
        }

        // ---------------- special rules, pinned by real turns ----------------

        /// <summary>
        /// The attacker comes from the south at the defender in (4,3). The defender's three northern neighbours are filled
        /// with its friends, so the attack lands on the south side: the front when the defender faces south, the rear when north.
        /// </summary>
        static int ChargeLosses(UnitType attacker, UnitType defender, int startRow, bool charge, int defenderFacing = HexDir.S) =>
            ChargeLosses(UnitRules.ClassProfile(attacker), UnitRules.ClassProfile(defender), startRow, charge, defenderFacing);

        static int ChargeLosses(UnitProfile attacker, UnitProfile defender, int startRow, bool charge, int defenderFacing = HexDir.S)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, attacker, 4, startRow, HexDir.N);
            TestBattles.Unit(def, "d", 1, defender, 4, 3, defenderFacing);
            var target = Hex.FromOffset(4, 3);
            var blockers = new[] { HexDir.N, HexDir.NE, HexDir.NW };
            for (int i = 0; i < blockers.Length; i++)
            {
                var h = target.Neighbor(blockers[i]);
                TestBattles.Unit(def, "b" + i, 1, UnitType.Infantry, h.Col, h.Row, defenderFacing);
            }
            var s = TestBattles.State(def, seed: 7);
            var orders = new List<Order> { charge ? Order.Charge("a", "d") : Order.Attack("a", "d") };
            foreach (var u in s.Units) if (u.Side == 1) orders.Add(Order.Move(u.Id, u.Position));
            var report = TurnResolver.Resolve(s, orders);
            var hit = report.Events.First(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "a");
            Assert.AreEqual(defenderFacing == HexDir.S ? AttackPosition.Front : AttackPosition.Rear, hit.Position);
            return hit.DefenderLosses;
        }

        [Test]
        public void ChargeBonusNeedsARunUp()
        {
            Assert.IsTrue(RulesReference.CombatRules().ChargeNeedsMove);
            // Adjacent: charge and attack are the same.
            Assert.AreEqual(ChargeLosses(UnitType.Cavalry, UnitType.Infantry, 4, false), ChargeLosses(UnitType.Cavalry, UnitType.Infantry, 4, true));
            // Two hexes away: the charge adds the bonus the table shows.
            int plain = ChargeLosses(UnitType.Cavalry, UnitType.Infantry, 5, false);
            int charged = ChargeLosses(UnitType.Cavalry, UnitType.Infantry, 5, true);
            Assert.AreEqual(plain * (100 + UnitInfo(UnitType.Cavalry).ChargeBonusPercent) / 100.0, charged, 2.0);
        }

        [Test]
        public void SpearsStopAFrontalChargeOnly()
        {
            foreach (var u in RulesReference.Units())
            {
                int plain = ChargeLosses(UnitRules.CavalryProfile, u.Profile, 5, false);
                int charged = ChargeLosses(UnitRules.CavalryProfile, u.Profile, 5, true);
                Assert.AreEqual(u.Profile.Spear, u.StopsFrontalCharge, u.Id);
                // Firearm defenders volley the charger first, which muddies a whole-turn comparison; their spear is checked by Combat alone.
                if (u.Firearm || u.Guns) continue;
                if (u.StopsFrontalCharge) Assert.AreEqual(plain, charged, u.Id);
                else Assert.Greater(charged, plain, u.Id);
            }
            // From behind the spears do not help.
            var heavy = UnitType.HeavyInfantry;
            Assert.Greater(ChargeLosses(UnitType.Cavalry, heavy, 5, true, HexDir.N), ChargeLosses(UnitType.Cavalry, heavy, 5, false, HexDir.N));
        }

        [Test]
        public void ShootersCannotCharge()
        {
            foreach (var u in RulesReference.Units().Where(u => u.Shoots))
            {
                // Horse archers are the exception: they shoot and can still charge home.
                Assert.AreEqual(u.Profile.CanChargeFromRange, u.CanCharge, u.Id);
                var def = TestBattles.Field();
                TestBattles.Unit(def, "a", 0, u.Profile, 4, 6, HexDir.N);
                TestBattles.Unit(def, "d", 1, UnitType.Infantry, 4, 3, HexDir.S);
                var s = TestBattles.State(def);
                var report = TurnResolver.Resolve(s, new[] { Order.Charge("a", "d"), Order.Move("d", s.Find("d").Position) });
                Assert.AreEqual(u.CanCharge, report.Events.Any(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "a" && e.Charge), u.Id);
            }
            foreach (var u in RulesReference.Units().Where(u => !u.Shoots && u.ChargeBonusPercent > 0)) Assert.IsTrue(u.CanCharge, u.Id);
        }

        [Test]
        public void WithdrawDistanceMatchesARealTurn()
        {
            foreach (var u in RulesReference.Units())
            {
                var def = TestBattles.Field();
                TestBattles.Unit(def, "u", 0, u.Profile, 4, 4, HexDir.N);
                TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 2, HexDir.S);
                var s = TestBattles.State(def);
                var start = s.Find("u").Position;
                TurnResolver.Resolve(s, new[] { Order.Withdraw("u"), Order.Move("foe", s.Find("foe").Position) });
                Assert.AreEqual(u.WithdrawHexes, start.DistanceTo(s.Find("u").Position), u.Id);
                Assert.AreEqual(HexDir.N, s.Find("u").Facing, "withdraw keeps facing");
            }
        }

        [Test]
        public void OnlyHoldKeepsTheHoldBonus()
        {
            foreach (var o in RulesReference.Orders())
            {
                // The same enemy attack lands on a formation given each order.
                var def = TestBattles.Field();
                TestBattles.Unit(def, "u", 0, UnitType.Infantry, 4, 4, HexDir.N);
                TestBattles.Unit(def, "foe", 1, UnitType.Cavalry, 4, 3, HexDir.S);
                var s = TestBattles.State(def, seed: 3);
                Order mine;
                switch (o.Type)
                {
                    case OrderType.Move: mine = Order.Move("u", Hex.FromOffset(4, 4)); break;
                    case OrderType.Attack: mine = Order.Attack("u", "foe"); break;
                    case OrderType.Charge: mine = Order.Charge("u", "foe"); break;
                    case OrderType.Withdraw: mine = Order.Withdraw("u"); break;
                    case OrderType.Rally: mine = Order.Rally("u"); break;
                    default: mine = Order.Hold("u"); break;
                }
                TurnResolver.Resolve(s, new[] { mine, Order.Attack("foe", "u") });
                Assert.AreEqual(o.KeepsHoldBonus, s.Find("u").Holding, o.Id);
                Assert.AreEqual(o.Type == OrderType.Hold, o.KeepsHoldBonus, o.Id);
            }
        }

        [Test]
        public void HoldCutsFrontalDamageByTheStatedShare()
        {
            var c = RulesReference.CombatRules();
            var (s, a, d) = Pair(UnitType.Infantry, UnitType.Infantry, AttackPosition.Front, false);
            int open = Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Front, false, false, 100, 100);
            d.Holding = true;
            int held = Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Front, false, false, 100, 100);
            int flank = Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Flank, false, false, 100, 100);
            Assert.AreEqual(open * 100 / c.HoldDefensePercent, held);
            Assert.AreEqual(RulesReference.Matchup(UnitType.Infantry, UnitType.Infantry).Flank.Dealt, flank, "no hold bonus on the flank");
        }

        [Test]
        public void RallyRulesMatchRealTurns()
        {
            var m = RulesReference.MoraleRules();
            var rally = OrderInfo(OrderType.Rally);
            Assert.IsTrue(rally.AllowedWhileRouting);
            foreach (var o in RulesReference.Orders().Where(o => o.Type != OrderType.Rally)) Assert.IsFalse(o.AllowedWhileRouting, o.Id);

            // Out of contact: a shaken formation gains the stated morale.
            var def = TestBattles.Field();
            TestBattles.Unit(def, "u", 0, UnitType.Infantry, 4, 6, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 0, HexDir.S);
            var s = TestBattles.State(def);
            s.Find("u").Morale = 30;
            s.Find("u").State = FormationState.Shaken;
            TurnResolver.Resolve(s, new[] { Order.Rally("u"), Order.Hold("foe") });
            // Rally, then the out-of-contact recovery in the morale phase.
            Assert.AreEqual(30 + m.RallyGain + m.RecoveryPerTurn, s.Find("u").Morale);

            // In contact: nothing.
            def = TestBattles.Field();
            TestBattles.Unit(def, "u", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 3, HexDir.N);
            s = TestBattles.State(def);
            s.Find("u").Morale = 30;
            s.Find("u").State = FormationState.Shaken;
            var log = TestBattles.Log();
            Morale.Rally(s, s.Find("u"), log);
            Assert.AreEqual(m.RallyWorksInContact, s.Find("u").Morale != 30);
            Assert.IsFalse(m.RallyWorksInContact);

            // From a rout: back to shaken, never above the starting morale.
            s.Find("foe").Position = Hex.FromOffset(4, 0);
            s.Find("u").Morale = 5;
            s.Find("u").State = FormationState.Routing;
            Morale.Rally(s, s.Find("u"), log);
            Assert.AreEqual(FormationState.Shaken, s.Find("u").State);
            Assert.AreEqual(Math.Max(5 + m.RallyFromRoutGain, m.RallyFromRoutMinimum), s.Find("u").Morale);
            s.Find("u").Morale = 75;
            s.Find("u").State = FormationState.Ready;
            Morale.Rally(s, s.Find("u"), log);
            Assert.AreEqual(80, s.Find("u").Morale, "capped at the starting morale");
        }

        [Test]
        public void MoraleThresholdsMatchMorale()
        {
            var m = RulesReference.MoraleRules();
            Assert.AreEqual(Morale.ShakenThreshold, m.ShakenAt);
            Assert.AreEqual(Morale.RoutThreshold, m.RoutAt);
            var def = TestBattles.Field();
            TestBattles.Unit(def, "u", 0, UnitType.Infantry, 4, 4, HexDir.N);
            var s = TestBattles.State(def);
            var u = s.Find("u");
            u.Morale = m.ShakenAt; Morale.Update(s, u, TestBattles.Log());
            Assert.AreEqual(FormationState.Shaken, u.State);
            u.Morale = m.RoutAt; Morale.Update(s, u, TestBattles.Log());
            Assert.AreEqual(FormationState.Routing, u.State);
            Assert.AreEqual(Combat.MoraleLoss(u, u.StartStrength / 100), m.MoralePerPercentLost);
        }

        [Test]
        public void CavalryCutsDownRouters()
        {
            foreach (var u in RulesReference.Units())
            {
                var def = TestBattles.Field();
                TestBattles.Unit(def, "r", 0, UnitType.Infantry, 4, 4, HexDir.N);
                TestBattles.Unit(def, "foe", 1, u.Profile, 4, 3, HexDir.S);
                var s = TestBattles.State(def);
                s.Find("r").State = FormationState.Routing;
                s.Find("r").Morale = 5;
                var report = TurnResolver.Resolve(s, new[] { Order.Move("foe", s.Find("foe").Position) });
                var cut = report.Events.FirstOrDefault(e => e.Kind == BattleEventKind.CutDown);
                int permille = cut == null ? 0 : cut.DefenderLosses * 1000 / 5000;
                Assert.AreEqual(u.CutsDownRoutersPermille, permille, u.Id);
            }
        }

        [Test]
        public void SurroundedFormationLosesTheStatedMorale()
        {
            var m = RulesReference.MoraleRules();
            var def = TestBattles.Field();
            TestBattles.Unit(def, "u", 0, UnitType.Infantry, 4, 4, HexDir.N);
            var centre = Hex.FromOffset(4, 4);
            var orders = new List<Order> { Order.Rally("u") };
            int i = 0;
            foreach (int d in new[] { HexDir.N, HexDir.S })
            {
                var h = centre.Neighbor(d);
                TestBattles.Unit(def, "e" + i, 1, UnitType.Infantry, h.Col, h.Row, HexDir.Opposite(d));
                i++;
            }
            var s = TestBattles.State(def);
            for (int k = 0; k < i; k++) orders.Add(Order.Move("e" + k, s.Find("e" + k).Position));
            TurnResolver.Resolve(s, orders);
            // Front and rear at once counts as surrounded too.
            Assert.AreEqual(80 - m.SurroundedLoss, s.Find("u").Morale);
            Assert.AreEqual(RulesReference.CombatRules().FlairSurround, s.Stats[1].FlairPoints);
        }

        /// <summary>Morale lost in one turn by a formation facing north with enemies (doing nothing) in the given directions.</summary>
        static int SurroundLoss(params int[] dirs)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "u", 0, UnitType.Infantry, 4, 4, HexDir.N);
            var centre = Hex.FromOffset(4, 4);
            for (int i = 0; i < dirs.Length; i++)
            {
                var h = centre.Neighbor(dirs[i]);
                TestBattles.Unit(def, "e" + i, 1, UnitType.Infantry, h.Col, h.Row, HexDir.Opposite(dirs[i]));
            }
            var s = TestBattles.State(def);
            var orders = new List<Order> { Order.Rally("u") };
            for (int i = 0; i < dirs.Length; i++) orders.Add(Order.Move("e" + i, s.Find("e" + i).Position));
            TurnResolver.Resolve(s, orders);
            return 80 - s.Find("u").Morale;
        }

        [Test]
        public void SurroundMeansThreeEnemiesOrOneBehindPlusAnother()
        {
            // As the manual says: any three sides, or the rear plus any other side.
            int loss = RulesReference.MoraleRules().SurroundedLoss;
            Assert.AreEqual(loss, SurroundLoss(HexDir.N, HexDir.NE, HexDir.NW), "three in front");
            Assert.AreEqual(loss, SurroundLoss(HexDir.S, HexDir.SE), "rear and flank");
            Assert.AreEqual(0, SurroundLoss(HexDir.NE, HexDir.SE), "two flank hexes only");
        }

        [Test]
        public void RoutingFormationsDoNotRecoverOnTheirOwn()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "r", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 0, HexDir.S);
            var s = TestBattles.State(def);
            s.Find("r").State = FormationState.Routing;
            s.Find("r").Morale = 10;
            TurnResolver.Resolve(s, new[] { Order.Hold("foe") });
            Assert.AreEqual(10, s.Find("r").Morale);
        }

        [Test]
        public void ScoringAndRanksMatchTheScorer()
        {
            var sc = RulesReference.ScoringRules();
            CollectionAssert.AreEqual(BattleGame.Core.Scoring.CareerRecord.RankNames, sc.RankNames);
            CollectionAssert.AreEqual(BattleGame.Core.Scoring.CareerRecord.RankThresholds, sc.RankThresholds);
            Assert.AreEqual(BattleGame.Core.Scoring.Scorer.MatchBand, sc.MatchBand);
            var cannae = TestBattles.Cannae();
            var score = BattleGame.Core.Scoring.Scorer.Score(cannae.Sides[0], new BattleGame.Core.Scoring.OutcomeStats(), cannae.MaxTurns);
            CollectionAssert.AreEqual(score.Categories.Select(c => c.Category), sc.Categories);
            Assert.AreEqual(cannae.BreakThreshold / 10, RulesReference.MoraleRules().DefaultBreakPercent, "the battles use the default break line");
        }

        // ---------------- profiles: traits and fire ----------------

        /// <summary>A real field with the striker at <paramref name="dist"/> hexes straight south of an infantry defender facing south (a frontal strike).</summary>
        static (BattleState s, Formation a, Formation d) FireField(UnitProfile attacker, int dist, ulong seed = 1)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, attacker, 4, 3 + dist, HexDir.N);
            TestBattles.Unit(def, "d", 1, UnitRules.InfantryProfile, 4, 3, HexDir.S);
            var s = TestBattles.State(def, seed: seed);
            return (s, s.Find("a"), s.Find("d"));
        }

        [Test]
        public void FireSummaryIsWhatCombatDealsAtEachDistance()
        {
            int yardstick = RulesReference.Matchup(UnitType.Infantry, UnitType.Infantry).Front.Dealt;
            var c = RulesReference.CombatRules();
            foreach (var u in RulesReference.Units())
            {
                Assert.AreEqual(u.Profile.Firearm || u.Profile.Guns, u.Fire.Count > 0, u.Id);
                Assert.AreEqual(u.Fire.Count > 0 ? u.Range : 0, u.Fire.Count, u.Id + ": one entry per distance it can strike from");
                for (int i = 0; i < u.Fire.Count; i++)
                {
                    var f = u.Fire[i];
                    Assert.AreEqual(i + 1, f.Distance);
                    var (s, a, d) = FireField(u.Profile, f.Distance);
                    Assert.AreEqual(f.Distance, a.Position.DistanceTo(d.Position));
                    Assert.AreEqual(AttackPosition.Front, Combat.PositionOf(d, a.Position));
                    Assert.IsTrue(Combat.CanStrike(a, a.Position, d), u.Id);
                    Assert.IsTrue(Combat.IsFire(a, f.Distance, false), u.Id + " fires");
                    Assert.AreEqual(Combat.ComputeLosses(s, a, a.Position, d, AttackPosition.Front, true, false, 100, 100), f.Dealt, u.Id + " at " + f.Distance);
                    Assert.AreEqual(f.Dealt * 1000L / yardstick, f.RatioPermille, u.Id);
                    // A resolved shot lands inside the luck band around the table figure.
                    for (ulong seed = 1; seed <= 5; seed++)
                    {
                        var (s2, a2, d2) = FireField(u.Profile, f.Distance, seed);
                        var ev = Combat.Resolve(s2, a2, d2, false, 100, TestBattles.Log());
                        Assert.GreaterOrEqual(ev.DefenderLosses, f.Dealt * c.RandomMinPercent / 100 - 1, u.Id);
                        Assert.LessOrEqual(ev.DefenderLosses, f.Dealt * c.RandomMaxPercent / 100 + 1, u.Id);
                    }
                }
            }
            // Gun fire falls off with distance, canister at 1 being the hardest.
            var guns = RulesReference.Units().Single(u => u.Guns);
            Assert.Greater(guns.Fire[0].Dealt, guns.Fire[1].Dealt);
            Assert.Greater(guns.Fire[1].Dealt, guns.Fire[2].Dealt);
        }

        [Test]
        public void TraitsInPlainWordsMatchTheProfileAndRealBehaviour()
        {
            foreach (var u in RulesReference.Units())
            {
                bool Says(string text) => u.Traits.Any(t => t.Contains(text));
                Assert.AreEqual(u.Guns, Says("Cannot fire after moving"), u.Id);
                Assert.AreEqual(u.Spear, Says("Spear against cavalry charges"), u.Id);
                Assert.AreEqual(u.CanChargeFromRange, Says("shoot while charging"), u.Id);
                Assert.AreEqual(u.Firearm, Says("Firearm volleys"), u.Id);
                Assert.AreEqual(u.Mounted, Says("Mounted"), u.Id);
                Assert.AreEqual(u.Mounted, u.WithdrawHexes == 2 && u.CutsDownRoutersPermille > 0, u.Id + ": mounted units withdraw two hexes and cut down routers");
                Assert.AreEqual(u.Firearm || u.Guns, Says("meets a volley first"), u.Id);
                Assert.AreEqual(u.Firearm || u.Guns, u.Traits.Count > 0 && u.Fire.Count > 0, u.Id);
            }
        }

        [Test]
        public void GunsCannotFireAfterMoving()
        {
            foreach (var u in RulesReference.Units())
            {
                // The enemy is 4 hexes away; a move of one hex brings it into range 3 but a gun may not then fire.
                var def = TestBattles.Field();
                TestBattles.Unit(def, "a", 0, u.Profile, 4, 7, HexDir.N);
                TestBattles.Unit(def, "d", 1, UnitRules.InfantryProfile, 4, 3, HexDir.S);
                var s = TestBattles.State(def);
                var report = TurnResolver.Resolve(s, new[] { Order.Attack("a", "d"), Order.Hold("d") });
                bool fired = report.Events.Any(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "a");
                if (u.Guns) Assert.IsFalse(fired, u.Id + " moved and must not fire");
                // A gun that stays put does fire, from range.
                var def2 = TestBattles.Field();
                TestBattles.Unit(def2, "a", 0, u.Profile, 4, 6, HexDir.N);
                TestBattles.Unit(def2, "d", 1, UnitRules.InfantryProfile, 4, 3, HexDir.S);
                var s2 = TestBattles.State(def2);
                var report2 = TurnResolver.Resolve(s2, new[] { Order.Hold("a"), Order.Hold("d") });
                if (u.Range >= 3) Assert.IsTrue(report2.Events.Any(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "a"), u.Id);
            }
        }

        [Test]
        public void ProfileRowsOfTheMatrixAreTheirClassRows()
        {
            foreach (var a in RulesReference.Units())
                foreach (var d in RulesReference.Units())
                {
                    var m = RulesReference.Matchup(a.Type, d.Type);
                    Assert.AreEqual(m.Front.Dealt, RulesReference.Lookup("matchups." + a.Id + "." + d.Id + ".front.dealt"), a.Id + " vs " + d.Id);
                    Assert.AreEqual(m.ChargeRear.Rating, RulesReference.Lookup("matchups." + a.Id + "." + d.Id + ".chargeRear.rating"), a.Id + " vs " + d.Id);
                }
        }

        [Test]
        public void EveryProfileHasItsTokens()
        {
            foreach (var u in RulesReference.Units())
                foreach (var key in new[] { "name", "classId", "profileId", "movePoints", "openHexesPerTurn", "attack", "defense", "range", "chargeBonusPercent",
                                            "withdrawHexes", "firepowerPercent", "firearm", "guns", "spear", "mounted", "canChargeFromRange", "traits.0".Replace(".0", "") })
                    Assert.IsNotNull(RulesReference.Lookup("units." + u.Id + "." + key), u.Id + " " + key);
            var gun = RulesReference.Units().Single(u => u.Guns);
            Assert.AreEqual(gun.Fire[2].Dealt, RulesReference.Lookup("units.artillery.fire.3.dealt"));
            Assert.AreEqual(UnitRules.Artillery.Stats.Range, RulesReference.Lookup("units.artillery.range"));
            Assert.AreEqual(UnitRules.HorseArchers.Stats.Range, RulesReference.Lookup("units.horse_archers.range"));
            Assert.AreEqual("heavy_infantry", RulesReference.Lookup("units.pike_shot.classId"));
            Assert.AreEqual("heavy", RulesReference.Lookup("units.heavy_infantry.profileId"));
        }

        // ---------------- docs/design stays in step ----------------

        static string RepoFile(params string[] parts)
        {
            foreach (var start in new[] { TestContext.CurrentContext.TestDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    if (Directory.Exists(Path.Combine(dir.FullName, "Assets")) && Directory.Exists(Path.Combine(dir.FullName, "docs", "design")))
                        return Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
                    dir = dir.Parent;
                }
            }
            return null;
        }

        [Test]
        public void ExportedTablesAreUpToDate()
        {
            var path = RepoFile("docs", "design", "manual-tables.json");
            if (path == null || !File.Exists(path)) Assert.Ignore("docs/design/manual-tables.json not found from here");
            string onDisk = File.ReadAllText(path).Replace("\r\n", "\n");
            Assert.AreEqual(RulesReference.ToJson(), onDisk, "manual-tables.json is stale. " + Regenerate);
        }

        [Test]
        public void JsonRoundTripsAndLookupWorks()
        {
            var parsed = MiniJson.Parse(RulesReference.ToJson()) as Dictionary<string, object>;
            Assert.IsNotNull(parsed);
            Assert.AreEqual((long)UnitRules.Stats(UnitType.Cavalry).MovePoints, ((Dictionary<string, object>)((Dictionary<string, object>)parsed["units"])["cavalry"])["movePoints"]);
            Assert.AreEqual(UnitRules.Stats(UnitType.Cavalry).MovePoints, RulesReference.Lookup("units.cavalry.movePoints"));
            Assert.AreEqual(BattleGame.Core.Scoring.CareerRecord.RankNames[1], RulesReference.Lookup("scoring.ranks.1.name"));
            Assert.IsNull(RulesReference.Lookup("units.dragoons.movePoints"));
            Assert.AreEqual(UnitRules.Musketeers.Stats.MovePoints, RulesReference.Lookup("units.musketeers.movePoints"));
        }

        static readonly Regex Token = new Regex(@"\{\{([a-zA-Z0-9_.]+)\}\}");

        [Test]
        public void ManualTokensAllResolve()
        {
            var path = RepoFile("docs", "design", "manual-content.md");
            if (path == null || !File.Exists(path)) Assert.Ignore("docs/design/manual-content.md not found from here");
            var bad = new List<string>();
            int count = 0;
            foreach (Match m in Token.Matches(File.ReadAllText(path)))
            {
                count++;
                var v = RulesReference.Lookup(m.Groups[1].Value);
                if (v == null || v is Dictionary<string, object> || v is List<object>) bad.Add(m.Groups[1].Value);
            }
            Assert.Greater(count, 50, "the manual should take its numbers from the tables");
            Assert.IsEmpty(bad, "Tokens in manual-content.md that name no value in RulesReference.ToTable()");
        }

        [Test]
        public void ManualPagesFitAPhoneScreen()
        {
            var path = RepoFile("docs", "design", "manual-content.md");
            if (path == null || !File.Exists(path)) Assert.Ignore("docs/design/manual-content.md not found from here");
            var pages = ManualPages(File.ReadAllText(path));
            Assert.AreEqual(11, pages.Count, "eleven pages");
            foreach (var kv in pages)
                Assert.LessOrEqual(kv.Value, 120, "page '" + kv.Key + "' is too long for a phone screen (" + kv.Value + " words)");
        }

        /// <summary>
        /// Word counts of the pages ("## " headings) between the PAGES-START and PAGES-END markers. Tables, comments and
        /// "Live:" notes for the UI do not count; a {{token}} counts as one word.
        /// </summary>
        public static Dictionary<string, int> ManualPages(string text)
        {
            var pages = new Dictionary<string, int>();
            int a = text.IndexOf("<!-- PAGES-START -->", StringComparison.Ordinal), b = text.IndexOf("<!-- PAGES-END -->", StringComparison.Ordinal);
            if (a < 0 || b < a) return pages;
            text = Regex.Replace(text.Substring(a, b - a), "<!--.*?-->", "", RegexOptions.Singleline);
            string current = null;
            foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                var line = raw.Trim();
                if (line.StartsWith("## ", StringComparison.Ordinal)) { current = line.Substring(3); pages[current] = 0; continue; }
                if (current == null || line.Length == 0 || line.StartsWith("|", StringComparison.Ordinal) || line.StartsWith("> Live:", StringComparison.Ordinal)) continue;
                line = Token.Replace(line, "X");
                pages[current] += line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit));
            }
            return pages;
        }
    }
}
