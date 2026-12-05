using System.Collections.Generic;
using System.Linq;
using BattleGame.Core.AI;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Gunpowder rules (era-engine-extensions.md Phase A), tests E2-E5, E7, E8, E11, E13.</summary>
    public class EraRulesTests
    {
        static List<Order> Orders(params Order[] o) => new List<Order>(o);

        // ---------- E2: profiles ----------

        [Test]
        public void AncientProfilesKeepTheirNumbersAndTraits()
        {
            var inf = UnitRules.InfantryProfile.Stats;
            Assert.AreEqual(new[] { 4, 10, 10, 1, 20, 2 }, new[] { inf.MovePoints, inf.Attack, inf.Defense, inf.Range, inf.ChargeBonus, inf.Initiative });
            var hv = UnitRules.HeavyProfile.Stats;
            Assert.AreEqual(new[] { 3, 12, 14, 1, 10, 3 }, new[] { hv.MovePoints, hv.Attack, hv.Defense, hv.Range, hv.ChargeBonus, hv.Initiative });
            var cav = UnitRules.CavalryProfile.Stats;
            Assert.AreEqual(new[] { 8, 12, 8, 1, 60, 0 }, new[] { cav.MovePoints, cav.Attack, cav.Defense, cav.Range, cav.ChargeBonus, cav.Initiative });
            var rng = UnitRules.RangedProfile.Stats;
            Assert.AreEqual(new[] { 4, 7, 6, 2, 0, 1 }, new[] { rng.MovePoints, rng.Attack, rng.Defense, rng.Range, rng.ChargeBonus, rng.Initiative });

            Assert.IsTrue(UnitRules.HeavyProfile.Spear);
            Assert.IsTrue(UnitRules.CavalryProfile.Mounted);
            foreach (var p in new[] { UnitRules.InfantryProfile, UnitRules.HeavyProfile, UnitRules.CavalryProfile, UnitRules.RangedProfile })
            {
                Assert.IsFalse(p.Firearm || p.Guns || p.CanChargeFromRange, p.Id);
                Assert.AreEqual(100, p.FirepowerPercent, p.Id);
                Assert.IsTrue(p.IsAncient);
                Assert.AreSame(p, UnitRules.ClassProfile(p.Class));
            }
        }

        [Test]
        public void EveryProfileParsesAndHasAValidInitiative()
        {
            foreach (var p in UnitRules.AllProfiles)
            {
                Assert.AreSame(p, UnitRules.ParseProfile(p.Id));
                Assert.That(p.Stats.Initiative, Is.InRange(0, 3), p.Id + " would never act");
            }
            Assert.AreEqual(UnitType.Infantry, UnitRules.Parse("musketeers"));
            Assert.AreEqual(UnitType.Ranged, UnitRules.Parse("artillery"));
            Assert.Throws<System.FormatException>(() => UnitRules.ParseProfile("dragoons"));
        }

        [Test]
        public void FormationWithoutAProfileUsesItsClass()
        {
            var f = new Formation { Type = UnitType.Cavalry };
            Assert.AreSame(UnitRules.CavalryProfile, f.Profile);
            Assert.AreEqual(8, f.Stats.MovePoints);
        }

        // ---------- E3: volleys and return fire ----------

        [Test]
        public void VolleyGetsNoReplyFromNonFirearms()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "m", 0, UnitRules.Musketeers, 4, 4, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 3, HexDir.S);
            var s = TestBattles.State(def);
            var ev = Combat.Resolve(s, s.Find("m"), s.Find("foe"), false, 100, TestBattles.Log());
            Assert.IsTrue(ev.Ranged, "a volley is fire");
            Assert.Greater(ev.DefenderLosses, 0);
            Assert.AreEqual(0, ev.AttackerLosses);
        }

        [Test]
        public void VolleyIsAnsweredByFirearmsAtHalf()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "m", 0, UnitRules.Musketeers, 4, 4, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitRules.Musketeers, 4, 3, HexDir.S);
            var s = TestBattles.State(def);
            var ev = Combat.Resolve(s, s.Find("m"), s.Find("foe"), false, 100, TestBattles.Log());
            Assert.Greater(ev.AttackerLosses, 0);
            // 50% reply from a slightly weakened unit, with rolls of 85-115 on both sides.
            Assert.That(ev.AttackerLosses, Is.InRange(ev.DefenderLosses * 30 / 100, ev.DefenderLosses * 70 / 100));
        }

        [Test]
        public void VolleyUsesFireBaseAndSkipsTheTerrainAttackStep()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "m", 0, UnitRules.Musketeers, 4, 4, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 3, HexDir.S);
            TestBattles.SetTerrain(def, 4, 4, Terrain.Hill);
            var s = TestBattles.State(def);
            var m = s.Find("m"); var foe = s.Find("foe");
            int fire = Combat.ComputeLosses(s, m, m.Position, foe, AttackPosition.Front, true, false, 100, 100);
            // 5000 x 70 x 10/10 x counter 100 / 1000 = 350, no downhill bonus for fire.
            Assert.AreEqual(350, fire);
            int melee = Combat.ComputeLosses(s, m, m.Position, foe, AttackPosition.Front, false, false, 100, 100);
            Assert.AreEqual(5000 * 80 * 10 / 10 * 115 / 100 / 1000, melee);
        }

        // ---------- E4: closing volley ----------

        static BattleState ChargeIntoLine(UnitProfile target, FormationState targetState, int targetFacing)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "cav", 0, UnitType.Cavalry, 4, 6, HexDir.N);
            TestBattles.Unit(def, "line", 1, target, 4, 2, targetFacing);
            var s = TestBattles.State(def);
            s.Find("line").State = targetState;
            return s;
        }

        [Test]
        public void ChargeIntoReadyFirearmsMeetsAClosingVolley()
        {
            var s = ChargeIntoLine(UnitRules.Musketeers, FormationState.Ready, HexDir.S);
            var report = TurnResolver.Resolve(s, Orders(Order.Charge("cav", "line")));
            var volley = report.Events.FirstOrDefault(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "line" && e.Text.Contains("volley"));
            Assert.IsNotNull(volley, "closing volley");
            int i = report.Events.IndexOf(volley);
            Assert.IsTrue(report.Events.Skip(i + 1).Any(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "cav" && e.Charge), "the charge goes in after the volley");
        }

        [Test]
        public void NoClosingVolleyFromShakenOrNonFirearmTargets()
        {
            foreach (var (profile, state) in new[] { (UnitRules.Musketeers, FormationState.Shaken), (UnitRules.InfantryProfile, FormationState.Ready) })
            {
                var s = ChargeIntoLine(profile, state, HexDir.S);
                if (state == FormationState.Shaken) s.Find("line").Morale = 40;
                var report = TurnResolver.Resolve(s, Orders(Order.Charge("cav", "line")));
                Assert.IsFalse(report.Events.Any(e => e.UnitId == "line" && e.Kind == BattleEventKind.Attacked && e.Text.Contains("volley")), profile.Id + " " + state);
            }
        }

        [Test]
        public void NoClosingVolleyFromTheRear()
        {
            var s = ChargeIntoLine(UnitRules.Musketeers, FormationState.Ready, HexDir.N); // facing away
            var report = TurnResolver.Resolve(s, Orders(Order.Charge("cav", "line")));
            Assert.IsFalse(report.Events.Any(e => e.UnitId == "line" && e.Text.Contains("volley")));
        }

        [Test]
        public void ChargeOnlyDrawsExtraRandomNumbersAgainstFirearms()
        {
            // The same charge against plain infantry and musketeers (who do not hold, so they do not volley back on their turn):
            // the musketeer case draws one extra roll for the closing volley.
            ulong StateAfter(UnitProfile p)
            {
                var s = ChargeIntoLine(p, FormationState.Ready, HexDir.S);
                var att = s.Find("cav"); var def = s.Find("line");
                att.Position = Hex.FromOffset(4, 3);
                att.Morale = 100; att.StartMorale = 100;
                Combat.Resolve(s, att, def, true, 100, TestBattles.Log());
                return s.Rng.State;
            }
            var plain = new Rng(1); plain.Range(85, 116); plain.Range(85, 116);
            Assert.AreEqual(plain.State, StateAfter(UnitRules.InfantryProfile), "attack + retaliation");
            var extra = new Rng(1); extra.Range(85, 116); extra.Range(85, 116); extra.Range(85, 116);
            Assert.AreEqual(extra.State, StateAfter(UnitRules.Musketeers), "closing volley + attack + retaliation");
        }

        // ---------- E5: guns ----------

        static BattleState Battery(int enemyRow, UnitProfile enemy = null)
        {
            var def = TestBattles.Field(9, 12);
            TestBattles.Unit(def, "guns", 0, UnitRules.Artillery, 4, 8, HexDir.N, 1500);
            TestBattles.Unit(def, "foe", 1, enemy ?? UnitRules.InfantryProfile, 4, enemyRow, HexDir.S);
            return TestBattles.State(def);
        }

        [Test]
        public void GunDamageFallsOffWithRange()
        {
            var s = Battery(5);
            var g = s.Find("guns"); var foe = s.Find("foe");
            int at(int dist) => Combat.ComputeLosses(s, g, g.Position, foe, dist, AttackPosition.Front, true, false, 100, 100);
            int d1 = at(1), d2 = at(2), d3 = at(3);
            // 1500 x 70 x 300% x step x 10/10 x counter 110 / 1000
            Assert.AreEqual(1500 * 70 * 3 * 150 / 100 * 110 / 100 / 1000, d1);
            Assert.AreEqual(1500 * 70 * 3 * 110 / 100 / 1000, d2);
            Assert.AreEqual(1500 * 70 * 3 * 60 / 100 * 110 / 100 / 1000, d3);
        }

        [Test]
        public void GunHitsCostExtraMoraleAndGetNoReplyAtRange()
        {
            var s = Battery(5);
            var foe = s.Find("foe");
            var ev = Combat.Resolve(s, s.Find("guns"), foe, false, 100, TestBattles.Log());
            Assert.AreEqual(0, ev.AttackerLosses);
            Assert.AreEqual(80 - Combat.MoraleLoss(foe, ev.DefenderLosses) - Combat.GunMoraleHit, foe.Morale);
        }

        [Test]
        public void GunsCannotFireAfterMoving()
        {
            var s = Battery(4); // distance 4: one step brings the guns into range, but they moved
            var report = TurnResolver.Resolve(s, Orders(Order.Attack("guns", "foe"), Order.Hold("foe")));
            Assert.AreNotEqual(Hex.FromOffset(4, 8), s.Find("guns").Position, "moved");
            Assert.IsFalse(report.Events.Any(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "guns"));
        }

        [Test]
        public void GunsFireWhenHoldingWithAnEnemyInRange()
        {
            var s = Battery(5);
            var report = TurnResolver.Resolve(s, Orders(Order.Hold("guns"), Order.Hold("foe")));
            Assert.IsTrue(report.Events.Any(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "guns" && e.Ranged));
        }

        [Test]
        public void GunsAnswerAFrontalAssaultWithCanister()
        {
            var s = Battery(7);
            var foe = s.Find("foe"); var g = s.Find("guns");
            var ev = Combat.Resolve(s, foe, g, false, 100, TestBattles.Log());
            Assert.IsFalse(ev.Ranged, "the assault is melee");
            Assert.Greater(ev.AttackerLosses, 0);
            // Canister is fire at the distance-1 step: much heavier than the guns' melee answer would be.
            int melee = Combat.ComputeLosses(s, g, g.Position, foe, AttackPosition.Front, false, false, Combat.RetaliateFrontPercent, 115);
            Assert.Greater(ev.AttackerLosses, melee);
        }

        [Test]
        public void GunsNeverCharge()
        {
            var s = Battery(6);
            var report = TurnResolver.Resolve(s, Orders(Order.Charge("guns", "foe"), Order.Hold("foe")));
            Assert.IsFalse(report.Events.Any(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "guns" && e.Charge));
        }

        // ---------- horse archers ----------

        [Test]
        public void HorseArchersShootOnAttackAndCloseOnCharge()
        {
            var def = TestBattles.Field(9, 12);
            TestBattles.Unit(def, "ha", 0, UnitRules.HorseArchers, 4, 9, HexDir.N, 2000);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 4, HexDir.S);
            var s = TestBattles.State(def);
            var shot = TurnResolver.Resolve(s, Orders(Order.Attack("ha", "foe"), Order.Hold("foe")));
            var a = shot.Events.First(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "ha");
            Assert.IsTrue(a.Ranged);
            Assert.AreEqual(2, s.Find("ha").Position.DistanceTo(s.Find("foe").Position));

            var def2 = TestBattles.Field(9, 12);
            TestBattles.Unit(def2, "ha", 0, UnitRules.HorseArchers, 4, 9, HexDir.N, 2000);
            TestBattles.Unit(def2, "foe", 1, UnitType.Infantry, 4, 4, HexDir.S);
            var s2 = TestBattles.State(def2);
            var charge = TurnResolver.Resolve(s2, Orders(Order.Charge("ha", "foe"), Order.Hold("foe")));
            var c = charge.Events.First(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "ha");
            Assert.IsTrue(c.Charge);
            Assert.IsFalse(c.Ranged);
        }

        // ---------- E7: quality ----------

        [Test]
        public void QualityScalesDamageDealt()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            TestBattles.Unit(def, "elite", 0, UnitRules.InfantryProfile, 5, 4, HexDir.N, quality: 120);
            TestBattles.Unit(def, "foe", 1, UnitType.Infantry, 4, 3, HexDir.S);
            var s = TestBattles.State(def);
            var foe = s.Find("foe");
            int plain = Combat.ComputeLosses(s, s.Find("a"), s.Find("a").Position, foe, AttackPosition.Front, false, false, 100, 100);
            int elite = Combat.ComputeLosses(s, s.Find("elite"), s.Find("a").Position, foe, AttackPosition.Front, false, false, 100, 100);
            Assert.AreEqual(400, plain);
            Assert.AreEqual(480, elite);
        }

        // ---------- E8: water ----------

        [Test]
        public void WaterIsNeverReachableEvenAsTheFirstStep()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 4, 4, HexDir.N);
            for (int d = 0; d < 6; d++) { var n = Hex.FromOffset(4, 4).Neighbor(d); TestBattles.SetTerrain(def, n.Col, n.Row, Terrain.Water); }
            var s = TestBattles.State(def);
            var reach = Pathfinder.Reachable(s, s.Find("a"));
            Assert.AreEqual(1, reach.Count, "only the start hex");
            // A marsh hex costing more than the budget can still be entered as the one free step.
            var def2 = TestBattles.Field();
            TestBattles.Unit(def2, "a", 0, UnitType.HeavyInfantry, 4, 4, HexDir.N);
            TestBattles.SetTerrain(def2, 4, 3, Terrain.Marsh);
            var s2 = TestBattles.State(def2);
            Assert.IsTrue(Pathfinder.Reachable(s2, s2.Find("a")).Any(r => r.Hex == Hex.FromOffset(4, 3)));
        }

        [Test]
        public void FireDefenceEqualsMeleeDefenceOnOldTerrain()
        {
            foreach (Terrain t in new[] { Terrain.Open, Terrain.Forest, Terrain.Hill, Terrain.River, Terrain.Marsh, Terrain.Road })
                Assert.AreEqual(TerrainRules.DefensePercent(t), TerrainRules.FireDefensePercent(t), t.ToString());
            Assert.IsTrue(TerrainRules.TryFromChar('W', out var w));
            Assert.AreEqual(Terrain.Water, w);
            Assert.AreEqual('W', TerrainRules.ToChar(Terrain.Water));
        }

        // ---------- E11: loader and validator ----------

        [Test]
        public void ValidatorRejectsGunpowderMistakes()
        {
            var def = TestBattles.Field();
            for (int i = 0; i < 6; i++) TestBattles.Unit(def, "n" + i, 1, UnitType.Infantry, i, 0, HexDir.S);
            for (int i = 0; i < 4; i++) TestBattles.Unit(def, "g" + i, 0, UnitRules.Artillery, i, 8, HexDir.N, 1000);
            TestBattles.Unit(def, "q", 0, UnitRules.Musketeers, 5, 8, HexDir.N, quality: 130);
            TestBattles.Unit(def, "wet", 0, UnitRules.InfantryProfile, 6, 8, HexDir.N);
            TestBattles.SetTerrain(def, 6, 8, Terrain.Water);
            def.AiScript.Add(new ScriptedOrder { Turn = 1, UnitId = "g0", Order = OrderType.Attack, TargetId = "n0" });
            var errors = BattleValidator.Validate(def);
            Assert.IsTrue(errors.Any(e => e.Contains("artillery units")), "gun cap");
            Assert.IsTrue(errors.Any(e => e.Contains("Unit q") && e.Contains("quality")), "quality range");
            Assert.IsTrue(errors.Any(e => e.Contains("Unit wet") && e.Contains("cannot enter")), "on water");
            Assert.IsTrue(errors.Any(e => e.Contains("guns cannot be scripted")), "scripted guns attack");
        }

        [Test]
        public void LoaderReadsProfilesAndQuality()
        {
            string json = TestBattles.ReadBattleJson("cannae")
                .Replace("\"id\": \"c_numid\"", "\"quality\": 115, \"id\": \"c_numid\"");
            var def = BattleLoader.FromJson(json);
            Assert.AreEqual(115, def.Units.First(u => u.Id == "c_numid").Quality);
            Assert.AreEqual(100, def.Units.First(u => u.Id == "c_hcav").Quality);
            var bad = TestBattles.ReadBattleJson("cannae").Replace("\"type\": \"cavalry\"", "\"type\": \"dragoons\"");
            var ex = Assert.Throws<BattleDataException>(() => BattleLoader.FromJson(bad));
            StringAssert.Contains("dragoons", ex.Message);
        }

        // ---------- E13: AI on toy maps ----------

        [Test]
        public void AiGunsFireFromWhereTheyStandWhenInRange()
        {
            var s = Battery(6);
            var o = EnemyAI.DecideOne(s, s.Find("guns"), false);
            Assert.AreEqual(OrderType.Attack, o.Type);
            Assert.AreEqual("foe", o.TargetId);
        }

        [Test]
        public void AiGunsCloseToRangeButNotToContact()
        {
            var s = Battery(1);
            var o = EnemyAI.DecideOne(s, s.Find("guns"), false);
            Assert.AreEqual(OrderType.Move, o.Type);
            Assert.GreaterOrEqual(o.Destination.DistanceTo(s.Find("foe").Position), 2);
            Assert.IsFalse(s.InEnemyZoc(o.Destination, 0));
        }

        [Test]
        public void AiCountsTheClosingVolleyWhenChargingFirearms()
        {
            var s = ChargeIntoLine(UnitRules.Musketeers, FormationState.Ready, HexDir.S);
            var cav = s.Find("cav"); var line = s.Find("line");
            var hex = Hex.FromOffset(4, 3);
            Combat.EstimateExchange(s, cav, hex, line, true, out int takenVsMuskets);
            var s2 = ChargeIntoLine(UnitRules.InfantryProfile, FormationState.Ready, HexDir.S);
            Combat.EstimateExchange(s2, s2.Find("cav"), hex, s2.Find("line"), true, out int takenVsFoot);
            Assert.Greater(takenVsMuskets, takenVsFoot);
        }
    }
}
