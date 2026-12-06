using System.Collections.Generic;
using System.Linq;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Player-chosen attack hex: flank and rear approaches, fallback, and no change when none is given.</summary>
    public class AttackApproachTests
    {
        static BattleState Setup(UnitType attacker, int atkCol, int atkRow, int tgtCol, int tgtRow, int tgtFacing)
        {
            var def = TestBattles.Field(11, 11);
            TestBattles.Unit(def, "att", 0, attacker, atkCol, atkRow, HexDir.N);
            TestBattles.Unit(def, "def", 1, UnitType.Infantry, tgtCol, tgtRow, tgtFacing);
            return TestBattles.State(def);
        }

        static List<Order> Orders(Order o) => new List<Order> { o, Order.Hold("def") };

        [Test]
        public void ListsApproachesWithFacingCostAndPath()
        {
            var s = Setup(UnitType.Cavalry, 5, 6, 5, 4, 2);
            var list = Tactics.AttackApproaches(s, s.Find("att"), s.Find("def"));
            Assert.IsNotEmpty(list);
            Assert.AreEqual(1, list.Count(a => a.IsAutomaticChoice));
            foreach (var a in list)
            {
                Assert.AreEqual(1, a.Hex.DistanceTo(s.Find("def").Position));
                Assert.AreEqual(Combat.PositionOf(s.Find("def"), a.Hex), a.Position);
                Assert.AreEqual(a.Steps, a.Path.Count);
                Assert.LessOrEqual(a.Cost, s.Find("att").Stats.MovePoints);
            }
        }

        [Test]
        public void CavalryWithEnoughMovementCanChooseTheRear()
        {
            var s = Setup(UnitType.Cavalry, 5, 6, 5, 4, 2);
            var rear = Tactics.AttackApproaches(s, s.Find("att"), s.Find("def")).FirstOrDefault(a => a.Position == AttackPosition.Rear);
            Assert.IsNotNull(rear, "cavalry should be able to circle to the rear");
            Assert.AreEqual(Hex.FromOffset(4, 4), rear.Hex);
            Assert.Greater(rear.Steps, 2);
            var report = TurnResolver.Resolve(s, Orders(Order.Attack("att", "def", rear.Hex)));
            Assert.AreEqual(rear.Hex, s.Find("att").Position);
            var hit = report.Events.First(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "att");
            Assert.AreEqual(AttackPosition.Rear, hit.Position);
        }

        [Test]
        public void ChosenFrontHexIsHonouredEvenWhenAutomaticWouldFlank()
        {
            var s = Setup(UnitType.Cavalry, 5, 6, 5, 4, 2);
            var list = Tactics.AttackApproaches(s, s.Find("att"), s.Find("def"));
            var front = list.First(a => a.Position == AttackPosition.Front);
            Assert.IsFalse(front.IsAutomaticChoice);
            TurnResolver.Resolve(s, Orders(Order.Attack("att", "def", front.Hex)));
            Assert.AreEqual(front.Hex, s.Find("att").Position);
        }

        [Test]
        public void UnreachableHexFallsBackToTheAutomaticChoiceAndSaysWhy()
        {
            // Infantry (4 MP) cannot get behind a target 3 hexes away.
            var s1 = Setup(UnitType.Infantry, 5, 7, 5, 4, HexDir.S);
            var s2 = Setup(UnitType.Infantry, 5, 7, 5, 4, HexDir.S);
            var behind = Hex.FromOffset(5, 3);
            Assert.IsFalse(Tactics.AttackApproaches(s1, s1.Find("att"), s1.Find("def")).Any(a => a.Hex == behind));
            var r1 = TurnResolver.Resolve(s1, Orders(Order.Attack("att", "def", behind)));
            TurnResolver.Resolve(s2, Orders(Order.Attack("att", "def")));
            Assert.AreEqual(s2.Find("att").Position, s1.Find("att").Position);
            Assert.AreEqual(s2.Find("def").Strength, s1.Find("def").Strength);
            Assert.IsTrue(r1.Events.Any(e => e.Kind == BattleEventKind.Message && e.Text.Contains("cannot reach")));
        }

        [Test]
        public void HexNotInStrikingRangeFallsBack()
        {
            var s = Setup(UnitType.Cavalry, 5, 6, 5, 4, 2);
            var report = TurnResolver.Resolve(s, Orders(Order.Attack("att", "def", Hex.FromOffset(5, 6))));
            Assert.IsTrue(report.Events.Any(e => e.Kind == BattleEventKind.Message && e.Text.Contains("striking range")));
        }

        [Test]
        public void NamingTheAutomaticHexChangesNothing()
        {
            var sa = Setup(UnitType.Cavalry, 5, 6, 5, 4, 2);
            var sb = Setup(UnitType.Cavalry, 5, 6, 5, 4, 2);
            var auto = Tactics.AttackApproaches(sa, sa.Find("att"), sa.Find("def")).First(a => a.IsAutomaticChoice);
            var ra = TurnResolver.Resolve(sa, Orders(Order.Charge("att", "def")));
            var rb = TurnResolver.Resolve(sb, Orders(Order.Charge("att", "def", auto.Hex)));
            Assert.AreEqual(ra.Events.Count, rb.Events.Count);
            Assert.AreEqual(sa.Find("def").Strength, sb.Find("def").Strength);
            Assert.AreEqual(sa.Find("att").Position, sb.Find("att").Position);
            Assert.AreEqual(sa.Find("att").Facing, sb.Find("att").Facing);
        }

        [Test]
        public void ZoneOfControlStillStopsAWideDetour()
        {
            // A second enemy screens the left flank, so a path through its zone of control ends there.
            var def = TestBattles.Field(11, 11);
            TestBattles.Unit(def, "att", 0, UnitType.Cavalry, 5, 7, HexDir.N);
            TestBattles.Unit(def, "def", 1, UnitType.Infantry, 5, 4, HexDir.S);
            TestBattles.Unit(def, "screen", 1, UnitType.Infantry, 4, 5, HexDir.S);
            var s = TestBattles.State(def);
            foreach (var a in Tactics.AttackApproaches(s, s.Find("att"), s.Find("def")))
                foreach (var h in a.Path.Take(a.Path.Count - 1))
                    Assert.IsFalse(s.InEnemyZoc(h, 0), "path crosses a zone of control before its last hex");
        }

        [Test]
        public void OrderToStringNamesTheChosenHex()
        {
            var o = Order.Attack("att", "def", Hex.FromOffset(3, 5));
            Assert.IsTrue(o.AttackHex.HasValue);
            StringAssert.Contains("from", o.ToString());
        }
    }
}
