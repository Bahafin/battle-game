using System.Linq;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    public class PathfinderTests
    {
        [Test]
        public void InfantryWalksTwoOpenHexes()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            var s = TestBattles.State(def);
            var reach = Pathfinder.Reachable(s, s.Find("a"));
            Assert.AreEqual(2, reach.Max(r => r.Steps));
            Assert.IsTrue(reach.Any(r => r.Hex == Hex.FromOffset(4, 2)));
        }

        [Test]
        public void OccupiedHexesBlock()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "b", 0, UnitType.Infantry, 4, 3, HexDir.N);
            var s = TestBattles.State(def);
            var reach = Pathfinder.Reachable(s, s.Find("a"));
            Assert.IsFalse(reach.Any(r => r.Hex == Hex.FromOffset(4, 3)));
        }

        [Test]
        public void EnemyHexesBlock()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 3, HexDir.S);
            var s = TestBattles.State(def);
            var reach = Pathfinder.Reachable(s, s.Find("a"));
            Assert.IsFalse(reach.Any(r => r.Hex == Hex.FromOffset(4, 3) || r.Hex == Hex.FromOffset(4, 2)));
        }

        [Test]
        public void PlannedVacatedHexCountsAsFree()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "b", 0, UnitType.Infantry, 4, 3, HexDir.N);
            var s = TestBattles.State(def);
            var reach = Pathfinder.Reachable(s, s.Find("a"), treatAsEmpty: new[] { Hex.FromOffset(4, 3) });
            Assert.IsTrue(reach.Any(r => r.Hex == Hex.FromOffset(4, 3)));
        }

        [Test]
        public void RearFormationFollowsIntoHexFriendLeaves()
        {
            var def = TestBattles.Field();
            // "a" is listed first, so it would act before "b" without the wait-for-friend rule.
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 5, HexDir.N);
            TestBattles.Unit(def, "b", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "c", 0, UnitType.Infantry, 4, 3, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 0, 8, HexDir.N);
            var s = TestBattles.State(def);
            TurnResolver.Resolve(s, new System.Collections.Generic.List<Order>
            {
                Order.Move("a", Hex.FromOffset(4, 4)),
                Order.Move("b", Hex.FromOffset(4, 3)),
                Order.Move("c", Hex.FromOffset(4, 1)),
            });
            Assert.AreEqual(Hex.FromOffset(4, 1), s.Find("c").Position);
            Assert.AreEqual(Hex.FromOffset(4, 3), s.Find("b").Position);
            Assert.AreEqual(Hex.FromOffset(4, 4), s.Find("a").Position);
        }

        [Test]
        public void SwappingFriendsDoesNotLoop()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "b", 0, UnitType.Infantry, 4, 3, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 0, 8, HexDir.N);
            var s = TestBattles.State(def);
            TurnResolver.Resolve(s, new System.Collections.Generic.List<Order>
            {
                Order.Move("a", Hex.FromOffset(4, 3)),
                Order.Move("b", Hex.FromOffset(4, 4)),
            });
            Assert.AreNotEqual(s.Find("a").Position, s.Find("b").Position);
        }

        [Test]
        public void EnemyZoneOfControlStopsMovement()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "cav", 0, UnitType.Cavalry, 4, 7, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 4, HexDir.S);
            var s = TestBattles.State(def);
            var reach = Pathfinder.Reachable(s, s.Find("cav"));
            // (4,5) touches the enemy, so the cavalry may enter it but not move beyond it.
            var stop = reach.First(r => r.Hex == Hex.FromOffset(4, 5));
            Assert.IsFalse(reach.Any(r => r.HasPrevious && r.Previous == stop.Hex));
        }

        [Test]
        public void MarshSlowsMovement()
        {
            var def = TestBattles.Field();
            TestBattles.SetTerrain(def, 4, 3, Terrain.Marsh);
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            var s = TestBattles.State(def);
            var reach = Pathfinder.Reachable(s, s.Find("a"));
            var marsh = reach.First(r => r.Hex == Hex.FromOffset(4, 3));
            Assert.AreEqual(5, marsh.Cost, "a unit can always take one step, even into costly terrain");
        }
    }

    public class CombatTests
    {
        static int LossesFrom(int attackerCol, int attackerRow, UnitType attackerType = UnitType.Infantry, UnitType defenderType = UnitType.Infantry, bool holding = false, bool charge = false)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "def", 1, defenderType, 4, 4, HexDir.S);
            TestBattles.Unit(def, "att", 0, attackerType, attackerCol, attackerRow, HexDir.N);
            var s = TestBattles.State(def);
            var d = s.Find("def");
            d.Holding = holding;
            var a = s.Find("att");
            var pos = Combat.PositionOf(d, a.Position);
            return Combat.ComputeLosses(s, a, a.Position, d, pos, false, charge, 100, 100);
        }

        [Test]
        public void AttackPositionFollowsFacing()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "d", 1, UnitType.Infantry, 4, 4, HexDir.S);
            var s = TestBattles.State(def);
            var d = s.Find("d");
            Assert.AreEqual(AttackPosition.Front, Combat.PositionOf(d, d.Position.Neighbor(HexDir.S)));
            Assert.AreEqual(AttackPosition.Front, Combat.PositionOf(d, d.Position.Neighbor(HexDir.SE)));
            Assert.AreEqual(AttackPosition.Flank, Combat.PositionOf(d, d.Position.Neighbor(HexDir.NE)));
            Assert.AreEqual(AttackPosition.Flank, Combat.PositionOf(d, d.Position.Neighbor(HexDir.NW)));
            Assert.AreEqual(AttackPosition.Rear, Combat.PositionOf(d, d.Position.Neighbor(HexDir.N)));
        }

        [Test]
        public void RearBeatsFlankBeatsFront()
        {
            var center = Hex.FromOffset(4, 4);
            var front = center.Neighbor(HexDir.S);
            var flank = center.Neighbor(HexDir.NE);
            var rear = center.Neighbor(HexDir.N);
            int f = LossesFrom(front.Col, front.Row);
            int fl = LossesFrom(flank.Col, flank.Row);
            int r = LossesFrom(rear.Col, rear.Row);
            Assert.Greater(fl, f);
            Assert.Greater(r, fl);
            Assert.AreEqual(f * 2, r, 2);
        }

        [Test]
        public void CounterSystem()
        {
            var front = Hex.FromOffset(4, 4).Neighbor(HexDir.S);
            int cavVsRanged = LossesFrom(front.Col, front.Row, UnitType.Cavalry, UnitType.Ranged);
            int cavVsHeavy = LossesFrom(front.Col, front.Row, UnitType.Cavalry, UnitType.HeavyInfantry);
            Assert.Greater(cavVsRanged, cavVsHeavy * 2, "cavalry should shred skirmishers and bounce off heavy infantry");
            Assert.Greater(UnitRules.CounterPercent(UnitType.HeavyInfantry, UnitType.Cavalry), 100);
            Assert.Greater(UnitRules.CounterPercent(UnitType.Ranged, UnitType.HeavyInfantry), 100);
        }

        [Test]
        public void HoldingReducesFrontalLosses()
        {
            var front = Hex.FromOffset(4, 4).Neighbor(HexDir.S);
            Assert.Less(LossesFrom(front.Col, front.Row, holding: true), LossesFrom(front.Col, front.Row));
        }

        [Test]
        public void SpearsStopAFrontalChargeButNotAFlankCharge()
        {
            var center = Hex.FromOffset(4, 4);
            var front = center.Neighbor(HexDir.S);
            var flank = center.Neighbor(HexDir.NE);
            Assert.AreEqual(LossesFrom(front.Col, front.Row, UnitType.Cavalry, UnitType.HeavyInfantry),
                            LossesFrom(front.Col, front.Row, UnitType.Cavalry, UnitType.HeavyInfantry, charge: true));
            Assert.Greater(LossesFrom(flank.Col, flank.Row, UnitType.Cavalry, UnitType.HeavyInfantry, charge: true),
                           LossesFrom(flank.Col, flank.Row, UnitType.Cavalry, UnitType.HeavyInfantry));
        }

        [Test]
        public void HillsDefend()
        {
            var front = Hex.FromOffset(4, 4).Neighbor(HexDir.S);
            int open = LossesFrom(front.Col, front.Row);
            var def = TestBattles.Field();
            TestBattles.SetTerrain(def, 4, 4, Terrain.Hill);
            TestBattles.Unit(def, "def", 1, UnitType.Infantry, 4, 4, HexDir.S);
            TestBattles.Unit(def, "att", 0, UnitType.Infantry, front.Col, front.Row, HexDir.N);
            var s = TestBattles.State(def);
            int hill = Combat.ComputeLosses(s, s.Find("att"), front, s.Find("def"), AttackPosition.Front, false, false, 100, 100);
            Assert.Less(hill, open);
        }

        [Test]
        public void ResolvedAttackLogsAndCountsFlair()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "def", 1, UnitType.Infantry, 4, 4, HexDir.S);
            var rear = Hex.FromOffset(4, 4).Neighbor(HexDir.N);
            TestBattles.Unit(def, "att", 0, UnitType.Infantry, rear.Col, rear.Row, HexDir.S);
            var s = TestBattles.State(def);
            var log = TestBattles.Log();
            var ev = Combat.Resolve(s, s.Find("att"), s.Find("def"), false, 100, log);
            Assert.AreEqual(AttackPosition.Rear, ev.Position);
            Assert.AreEqual(0, ev.AttackerLosses, "no retaliation against a rear attack");
            Assert.AreEqual(2, s.Stats[0].FlairPoints);
            Assert.Less(s.Find("def").Strength, 5000);
        }
    }

    public class FrontageTests
    {
        [Test]
        public void DepthBeyondFrontageStrikesAtAQuarter()
        {
            Assert.AreEqual(4000, Combat.FightingStrength(4000));
            Assert.AreEqual(Combat.Frontage, Combat.FightingStrength(Combat.Frontage));
            Assert.AreEqual(Combat.Frontage + 1250, Combat.FightingStrength(Combat.Frontage + 5000));
        }
    }

    public class AiStrengthTests
    {
        [Test]
        public void ComputerSideDealsItsAiDamagePercentAndAPlayerSideDoesNot()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "b", 1, UnitType.Infantry, 4, 3, HexDir.S);
            def.Sides[1].AiDamagePercent = 150;
            var asAi = TestBattles.State(def, playerSide: 0);
            var asPlayer = TestBattles.State(def, playerSide: 1);
            int ai = Combat.ComputeLosses(asAi, asAi.Find("b"), asAi.Find("b").Position, asAi.Find("a"), AttackPosition.Front, false, false, 100, 100);
            int human = Combat.ComputeLosses(asPlayer, asPlayer.Find("b"), asPlayer.Find("b").Position, asPlayer.Find("a"), AttackPosition.Front, false, false, 100, 100);
            Assert.AreEqual(human * 150 / 100, ai, 1);
        }
    }

    public class ReplayHookTests
    {
        [Test]
        public void ReportCarriesOrdersAndPerEventSnapshots()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "def", 1, UnitType.Infantry, 4, 4, HexDir.S);
            var rear = Hex.FromOffset(4, 4).Neighbor(HexDir.N);
            TestBattles.Unit(def, "att", 0, UnitType.Infantry, rear.Col, rear.Row, HexDir.S);
            var s = TestBattles.State(def);
            var report = TurnResolver.Resolve(s, new System.Collections.Generic.List<Order> { Order.Attack("att", "def"), Order.Hold("def") });
            Assert.AreEqual(2, report.Orders.Count);
            Assert.IsTrue(report.Orders.Any(o => o.UnitId == "def" && o.Type == OrderType.Hold));
            var hit = report.Events.First(e => e.Kind == BattleEventKind.Attacked);
            Assert.IsTrue(hit.Unit.Set && hit.Other.Set);
            Assert.Less(hit.Other.Strength, 5000, "snapshot shows the defender after the blow");
        }

        [Test]
        public void ClearOrderUndoes()
        {
            var session = Session.BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 1);
            session.BeginBattle();
            var unit = session.State.Units.First(u => u.Side == 0);
            Assert.IsTrue(session.TryIssueOrder(Order.Hold(unit.Id), out _));
            Assert.IsTrue(session.ClearOrder(unit.Id));
            Assert.IsNull(session.PendingOrder(unit.Id));
        }
    }

    public class MoraleTests
    {
        [Test]
        public void LowMoraleRoutsAndPanicSpreads()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "weak", 1, UnitType.Infantry, 4, 4, HexDir.S, morale: 22);
            TestBattles.Unit(def, "friend", 1, UnitType.Infantry, 5, 4, HexDir.S, morale: 60);
            TestBattles.Unit(def, "att", 0, UnitType.HeavyInfantry, 4, 5, HexDir.N, strength: 10000);
            var s = TestBattles.State(def);
            var log = TestBattles.Log();
            Combat.Resolve(s, s.Find("att"), s.Find("weak"), false, 100, log);
            Assert.AreEqual(FormationState.Routing, s.Find("weak").State);
            Assert.AreEqual(50, s.Find("friend").Morale);
            Assert.IsTrue(log.Any(e => e.Kind == BattleEventKind.Routed));
        }

        [Test]
        public void RallyOnlyWorksOutOfContact()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "r", 1, UnitType.Infantry, 4, 4, HexDir.S, morale: 10);
            TestBattles.Unit(def, "foe", 0, UnitType.Infantry, 4, 5, HexDir.N);
            var s = TestBattles.State(def);
            var r = s.Find("r");
            r.State = FormationState.Routing;
            Morale.Rally(s, r, TestBattles.Log());
            Assert.AreEqual(FormationState.Routing, r.State);

            s.Find("foe").Position = Hex.FromOffset(8, 8);
            Morale.Rally(s, r, TestBattles.Log());
            Assert.AreEqual(FormationState.Shaken, r.State);
        }

        [Test]
        public void SurroundedUnitsLoseMoraleAndEnemiesGainFlair()
        {
            var def = TestBattles.Field();
            var c = Hex.FromOffset(4, 4);
            // Enemies on the rear and both flanks; the trapped unit faces away from all of them.
            TestBattles.Unit(def, "trapped", 1, UnitType.HeavyInfantry, 4, 4, HexDir.S, strength: 2000, morale: 90);
            int i = 0;
            foreach (var d in new[] { HexDir.N, HexDir.NE, HexDir.NW })
            {
                var h = c.Neighbor(d);
                TestBattles.Unit(def, "e" + i++, 0, UnitType.Infantry, h.Col, h.Row, HexDir.Opposite(d), strength: 500);
            }
            var s = TestBattles.State(def);
            var orders = new System.Collections.Generic.List<Order>();
            foreach (var u in s.Units) orders.Add(Order.Hold(u.Id)); // nobody attacks, only the morale phase acts
            int before = s.Find("trapped").Morale;
            TurnResolver.Resolve(s, orders);
            Assert.Greater(s.Stats[0].Encirclements, 0);
            Assert.GreaterOrEqual(s.Stats[0].FlairPoints, 3);
            Assert.Less(s.Find("trapped").Morale, before);
        }

        [Test]
        public void RoutersFleeTowardHomeAndLeaveTheField()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "r", 1, UnitType.Infantry, 4, 1, HexDir.S, morale: 10);
            TestBattles.Unit(def, "anchor", 1, UnitType.Infantry, 8, 0, HexDir.S, strength: 50000); // keeps side 1 unbroken
            TestBattles.Unit(def, "foe", 0, UnitType.Infantry, 4, 6, HexDir.N);
            var s = TestBattles.State(def);
            s.Find("r").State = FormationState.Routing;
            for (int t = 0; t < 3 && s.Find("r").OnField; t++) TurnResolver.Resolve(s, new System.Collections.Generic.List<Order>());
            Assert.AreEqual(FormationState.Fled, s.Find("r").State);
            Assert.AreEqual(5000, s.Stats[1].FledStrength);
        }
    }
}
