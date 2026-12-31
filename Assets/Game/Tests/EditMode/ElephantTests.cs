using System.Collections.Generic;
using System.Linq;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>War elephants (Zama): the trait only affects units that have it, so ancient battles are unchanged.</summary>
    public class ElephantTests
    {
        static BattleState ArchersAndElephants()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "archers", 1, UnitType.Ranged, 4, 2, HexDir.S, 4000);
            TestBattles.Unit(def, "ele", 0, UnitRules.Elephants, 4, 4, HexDir.N, 3000);
            return TestBattles.State(def);
        }

        [Test]
        public void ElephantsTakeMoreFromMissilesThanFromMelee()
        {
            var s = ArchersAndElephants();
            var a = s.Find("archers"); var e = s.Find("ele");
            int fire = Combat.ComputeLosses(s, a, a.Position, e, AttackPosition.Front, true, false, 100, 100);
            long full = (long)Combat.FightingStrength(a.Strength) * Combat.RangedBase * a.Stats.Attack / e.Stats.Defense;
            long expected = full * UnitRules.CounterPercent(UnitType.Ranged, UnitType.Cavalry) / 100 * Combat.ElephantVsMissilesPercent / 100 / 1000;
            Assert.AreEqual((int)expected, fire);
            Assert.Greater(Combat.ElephantVsMissilesPercent, 100);
        }

        [Test]
        public void MissilesAlsoShakeElephantMorale()
        {
            var s = ArchersAndElephants();
            var a = s.Find("archers"); var e = s.Find("ele");
            int before = e.Morale;
            var log = new List<BattleEvent>();
            Combat.Resolve(s, a, e, false, 100, log);
            int lost = before - e.Morale;
            int fromLosses = Combat.MoraleLoss(e, log.First(x => x.Kind == BattleEventKind.Attacked).DefenderLosses);
            Assert.AreEqual(fromLosses + Combat.ElephantMissileMoraleHit, lost);
        }

        [Test]
        public void BrokenElephantsStampedeThroughAdjacentFriendsOnly()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "ele", 0, UnitRules.Elephants, 4, 4, HexDir.N, 2000);
            TestBattles.Unit(def, "friend", 0, UnitType.Infantry, 4, 5, HexDir.N, 5000);
            TestBattles.Unit(def, "far", 0, UnitType.Infantry, 1, 8, HexDir.N, 5000);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 2, HexDir.S, 5000);
            var s = TestBattles.State(def);
            var ele = s.Find("ele");
            ele.Morale = 0;
            Morale.Update(s, ele, new List<BattleEvent>());
            Assert.AreEqual(FormationState.Routing, ele.State);
            Assert.AreEqual(5000 - 5000 * Combat.ElephantTramplePermille / 1000, s.Find("friend").Strength);
            Assert.AreEqual(5000, s.Find("far").Strength);
            Assert.AreEqual(5000, s.Find("foe").Strength);
        }

        [Test]
        public void OtherProfilesAreNotElephants()
        {
            foreach (var p in UnitRules.AllProfiles.Where(x => x != UnitRules.Elephants)) Assert.IsFalse(p.Elephant, p.Id);
            Assert.AreSame(UnitRules.Elephants, UnitRules.ParseProfile("elephants"));
        }
    }
}
