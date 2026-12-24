using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleGame.Core.Data;
using BattleGame.Core.Generals;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>
    /// Which generals are free (offers.json), the weekly rotation, adding a general by data alone, and the shipped Napoleon and
    /// Kutuzov (docs/design/generals.md sections 3.4 and 3.5).
    /// </summary>
    public class OffersTests
    {
        static readonly string[] AllBattles = { "cannae", "thermopylae", "marathon", "leuctra", "mohacs", "vienna", "constantinople", "austerlitz", "waterloo", "zama", "carrhae" };

        static string ReadFile(string folder, string name)
        {
            foreach (var p in new[]
            {
                Path.Combine(TestContext.CurrentContext.TestDirectory, folder, name),
                Path.Combine("Assets", "Game", "Resources", folder, name),
            })
                if (File.Exists(p)) return File.ReadAllText(p);
            Assert.Fail(name + " not found");
            return null;
        }

        static string GeneralsJson() => ReadFile("Generals", "generals.json");
        static GeneralCatalog Shipped() => GeneralLoader.FromJson(GeneralsJson());
        static GeneralOffers ShippedOffers() => GeneralLoader.OffersFromJson(ReadFile("Generals", "offers.json"));
        static BattleDefinition Load(string id) => BattleLoader.FromJson(TestBattles.ReadBattleJson(id));

        const string Weekly = "{ \"free\": [ \"hannibal\" ], \"weekly\": { \"start\": \"2026-12-01\", \"periodDays\": 7, \"list\": [ \"napoleon\", \"kutuzov\" ] } }";
        static int Day(int y, int m, int d) => GeneralOffers.DayOf(y, m, d);

        // ---------------- the free set is data ----------------

        [Test]
        public void TheShippedOffers_AreValid_AndFreeIsTheThreeFromThreeEras()
        {
            var cat = Shipped();
            var offers = ShippedOffers();
            Assert.IsEmpty(GeneralValidator.Validate(offers, cat));
            Assert.AreEqual(new[] { "hannibal", "suleiman", "wellington" }, offers.Free.ToArray());
            Assert.IsNull(offers.Weekly, "no rotation until the owner turns one on");
            Assert.IsFalse(offers.IsFreeOn("napoleon", Day(2027, 1, 1)));
            Assert.IsFalse(offers.IsFreeOn("kutuzov", Day(2027, 1, 1)));
            Assert.IsFalse(offers.IsFreeOn(null, 0));
            Assert.AreEqual(0, offers.WeekIdAt(Day(2027, 1, 1)));
        }

        [Test]
        public void SwappingTheFreeSet_NeedsOnlyTheOffersFile_AndLeavesEveryNumberAlone()
        {
            var cat = Shipped();
            string before = string.Join("|", cat.Generals.Select(g => g.Id + g.Passive.All + g.Passive.FlankAdd + g.Passive.RecoveryAdd + g.Product));
            var swapped = GeneralLoader.OffersFromJson("{ \"free\": [ \"napoleon\", \"kutuzov\", \"hannibal\" ] }");
            Assert.IsEmpty(GeneralValidator.Validate(swapped, cat));
            Assert.IsTrue(swapped.IsFreeOn("napoleon", 0));
            Assert.IsFalse(swapped.IsFreeOn("wellington", 0), "no longer free");
            Assert.AreEqual("com.refought.game.general.wellington", cat.Find("wellington").Product, "a general that stops being free still has its product id");
            Assert.AreEqual(before, string.Join("|", cat.Generals.Select(g => g.Id + g.Passive.All + g.Passive.FlankAdd + g.Passive.RecoveryAdd + g.Product)));
        }

        [Test]
        public void TheValidator_CatchesBadOffers()
        {
            var cat = Shipped();
            List<string> Check(string json) => GeneralValidator.Validate(GeneralLoader.OffersFromJson(json), cat);
            Assert.IsTrue(Check("{ \"free\": [ \"alexander\" ] }").Any(e => e.Contains("not in the roster")));
            Assert.IsTrue(Check("{ \"free\": [ \"hannibal\", \"hannibal\" ] }").Any(e => e.Contains("twice")));
            Assert.IsTrue(Check("{ \"free\": [ \"hannibal\" ], \"weekly\": { \"start\": \"2026-12-01\", \"list\": [ \"hannibal\" ] } }").Any(e => e.Contains("permanently free")));
            Assert.IsTrue(Check("{ \"free\": [], \"weekly\": { \"start\": \"2026-12-01\", \"list\": [] } }").Any(e => e.Contains("empty")));
            Assert.IsTrue(Check("{ \"free\": [], \"weekly\": { \"start\": \"2026-12-01\", \"list\": [ \"napoleon\", \"napoleon\" ] } }").Any(e => e.Contains("twice")));
            Assert.IsTrue(Check("{ \"free\": [], \"weekly\": { \"start\": \"2026-12-01\", \"periodDays\": 0, \"list\": [ \"napoleon\" ] } }").Any(e => e.Contains("periodDays")));
            Assert.IsTrue(Check("{ \"free\": [], \"weekly\": { \"start\": \"2026-12-01\", \"list\": [ \"nobody\" ] } }").Any(e => e.Contains("not in the roster")));
            Assert.IsEmpty(Check(Weekly));
        }

        [Test]
        public void TheOffersLoader_IsStrict()
        {
            void Rejects(string json, string why) => Assert.Throws<BattleDataException>(() => GeneralLoader.OffersFromJson(json), why);
            Rejects("{ }", "free is required");
            Rejects("{ \"free\": [], \"extra\": 1 }", "unknown key");
            Rejects("{ \"free\": [ 5 ] }", "ids are strings");
            Rejects("{ \"free\": \"hannibal\" }", "free is a list");
            Rejects("{ \"free\": [], \"weekly\": { \"start\": \"2026-12-01\", \"list\": [ \"a\" ], \"every\": 3 } }", "unknown weekly key");
            Rejects("{ \"free\": [], \"weekly\": { \"list\": [ \"a\" ] } }", "start is required");
            Rejects("{ \"free\": [], \"weekly\": { \"start\": \"2026-12-01\" } }", "list is required");
            Rejects("{ \"free\": [], \"weekly\": { \"start\": \"2026-12-01\", \"periodDays\": 7.0, \"list\": [ \"a\" ] } }", "a double is not a whole number");
            foreach (var bad in new[] { "2026-13-01", "2026-12-32", "2026-02-30", "2026-1-1", "26-12-01", "2026/12/01", "20261201", "2026-12-0a", "" })
                Rejects("{ \"free\": [], \"weekly\": { \"start\": \"" + bad + "\", \"list\": [ \"a\" ] } }", "date " + bad);
            Rejects("[", "bad json");
        }

        // ---------------- the weekly rotation is a pure function of the day ----------------

        [Test]
        public void DayNumbers_AreUtcCalendarDays()
        {
            Assert.AreEqual(0, GeneralOffers.DayOf(1970, 1, 1));
            Assert.AreEqual(1, GeneralOffers.DayOf(1970, 1, 2));
            Assert.AreEqual(GeneralOffers.DayOf(2026, 12, 1), GeneralOffers.DayOf(new DateTime(2026, 12, 1, 23, 59, 59, DateTimeKind.Utc)));
            Assert.AreEqual(GeneralOffers.DayOf(2026, 12, 2), GeneralOffers.DayOf(new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)));
            Assert.AreEqual(7, GeneralOffers.DayOf(2026, 12, 8) - GeneralOffers.DayOf(2026, 12, 1));
        }

        [Test]
        public void TheWeek_StartsOnTheEpoch_RollsOverOnDay7_AndWraps()
        {
            var o = GeneralLoader.OffersFromJson(Weekly);
            int start = Day(2026, 12, 1);

            Assert.IsNull(o.WeeklyAt(start - 1), "before the first day there is no weekly general");
            Assert.AreEqual(0, o.WeekIdAt(start - 1), "week id 0 means none");
            Assert.IsNull(o.WeeklyAt(int.MinValue / 2));
            Assert.IsFalse(o.IsFreeOn("napoleon", start - 1));

            var first = o.WeeklyAt(start);
            Assert.AreEqual("napoleon", first.Id);
            Assert.AreEqual(1, first.WeekId, "the first week is 1, not 0: 0 is 'none' in ScoreSubmission");
            Assert.AreEqual(start, first.FirstDay);
            Assert.AreEqual(start + 7, first.EndDay);

            var last = o.WeeklyAt(start + 6);
            Assert.AreEqual("napoleon", last.Id, "day 6 is still the first week");
            Assert.AreEqual(1, last.WeekId);

            var second = o.WeeklyAt(start + 7);
            Assert.AreEqual("kutuzov", second.Id, "day 7 starts the second week");
            Assert.AreEqual(2, second.WeekId);
            Assert.AreEqual(start + 14, second.EndDay);

            Assert.AreEqual("napoleon", o.WeeklyAt(start + 14).Id, "the list repeats");
            Assert.AreEqual(3, o.WeeklyAt(start + 14).WeekId, "but the week id keeps counting");
            Assert.AreEqual("kutuzov", o.WeeklyAt(start + 21).Id);

            Assert.IsTrue(o.IsFreeOn("napoleon", start + 6));
            Assert.IsFalse(o.IsFreeOn("napoleon", start + 7));
            Assert.IsTrue(o.IsFreeOn("kutuzov", start + 7));
            Assert.IsTrue(o.IsFreeOn("hannibal", start - 1000), "the permanent set does not depend on the day");
            Assert.IsFalse(o.IsFreeOn("wellington", start));
        }

        [Test]
        public void AnotherPeriodLength_Works()
        {
            var o = GeneralLoader.OffersFromJson("{ \"free\": [], \"weekly\": { \"start\": \"2027-01-01\", \"periodDays\": 3, \"list\": [ \"a\", \"b\", \"c\" ] } }");
            int s = Day(2027, 1, 1);
            Assert.AreEqual("a", o.WeeklyAt(s + 2).Id);
            Assert.AreEqual("b", o.WeeklyAt(s + 3).Id);
            Assert.AreEqual(2, o.WeeklyAt(s + 3).WeekId);
            Assert.AreEqual("a", o.WeeklyAt(s + 9).Id);
        }

        [Test]
        public void TheRotation_IsTheSameEveryTimeItIsAsked()
        {
            var o = GeneralLoader.OffersFromJson(Weekly);
            for (int d = Day(2026, 11, 1); d < Day(2028, 1, 1); d += 5)
                Assert.AreEqual(o.WeeklyAt(d)?.Id, GeneralLoader.OffersFromJson(Weekly).WeeklyAt(d)?.Id);
        }

        [Test]
        public void TheWeekIdFeedsTheVerifier()
        {
            var cat = Shipped();
            var o = GeneralLoader.OffersFromJson(Weekly);
            var def = TestBattles.Cannae();
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 31, cat.Find("hannibal"), cat);
            s.BeginBattle();
            for (int i = 0; i < 50 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            var r = s.GetResult();
            var claim = new ScoreSubmission
            {
                Board = new BoardKey("cannae", 0, BoardClass.Commanders), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed,
                GeneralId = "hannibal", AiGeneralId = s.AiGeneral?.Id,
            };
            var save = SaveData.FromJson(s.ToSave().ToJson());
            int day = Day(2026, 12, 9);
            claim.WeekId = o.WeekIdAt(day);
            Assert.AreEqual(2, claim.WeekId);
            Assert.IsTrue(ReplayVerifier.Matches(def, save, claim, out var why, cat, o.WeekIdAt(day)), why);
            Assert.IsFalse(ReplayVerifier.Matches(def, save, claim, out _, cat, o.WeekIdAt(day + 7)), "a claim from last week is refused");
            Assert.IsFalse(ReplayVerifier.Matches(def, save, claim, out _, cat, o.WeekIdAt(Day(2026, 11, 1))), "before the rule starts, no week is expected");
        }

        // ---------------- adding a general is data only ----------------

        /// <summary>The shipped roster with one more general appended as raw JSON, exactly what a person would type.</summary>
        static string With(string general)
        {
            string json = GeneralsJson();
            int i = json.LastIndexOf("    }\n  ]", StringComparison.Ordinal);
            if (i < 0) i = json.LastIndexOf("    }\r\n  ]", StringComparison.Ordinal);
            Assert.GreaterOrEqual(i, 0, "generals.json keeps its layout");
            return json.Substring(0, i) + "    },\n" + general + "\n" + json.Substring(i + 5);
        }

        const string Alexander = @"    {
      ""id"": ""alexander"", ""name"": ""Alexander"", ""era"": ""ancient"",
      ""passive"": { ""dealt"": { ""cavalry"": 104 } },
      ""ability"": { ""name"": ""Companion charge"", ""target"": ""own"", ""requires"": ""cavalry"", ""turns"": 1, ""mods"": { ""charge"": { ""cavalry"": 10 }, ""ignoreZoc"": true } },
      ""aiUse"": { ""trigger"": ""firstContact"" }
    }";

        List<string> Everything(GeneralCatalog cat, GeneralOffers offers)
        {
            var errors = GeneralValidator.Validate(cat);
            errors.AddRange(GeneralValidator.Validate(offers, cat));
            errors.AddRange(GeneralValidator.ValidateAgainstBattles(cat, AllBattles.Select(Load)));
            return errors;
        }

        [Test]
        public void TheShippedRoster_IsConsistentWithEveryBattleFile()
        {
            Assert.IsEmpty(Everything(Shipped(), ShippedOffers()));
        }

        [Test]
        public void AGeneralAddedByDataAlone_LoadsValidatesAndPlaysInEveryBattle()
        {
            var cat = GeneralLoader.FromJson(With(Alexander));
            Assert.AreEqual(6, cat.Generals.Count);
            Assert.IsEmpty(Everything(cat, ShippedOffers()));
            var alexander = cat.Find("alexander");
            Assert.AreEqual("com.refought.game.general.alexander", alexander.Product, "the product id follows the id");
            foreach (var id in AllBattles)
                for (int side = 0; side < 2; side++)
                {
                    var s = BattleSession.Start(Load(id), side, Difficulty.Normal, 3, alexander, cat);
                    s.BeginBattle();
                    for (int i = 0; i < 50 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
                    Assert.AreEqual(BattlePhase.Ended, s.Phase, id + " " + side);
                    Assert.AreNotEqual("alexander", s.AiGeneral.Id);
                }
        }

        [Test]
        public void ADataMistake_IsCaughtByTheValidatorsAndNeverShips()
        {
            var offers = ShippedOffers();
            List<string> Errors(string general) => Everything(GeneralLoader.FromJson(With(general)), offers);

            Assert.IsTrue(Errors(Alexander.Replace("\"alexander\", \"name\"", "\"napoleon\", \"name\"")).Any(e => e.Contains("Duplicate")), "duplicate id");
            Assert.IsTrue(Errors(Alexander.Replace("\"ancient\"", "\"stone\"")).Any(e => e.Contains("era")), "unknown era");
            Assert.IsTrue(Errors(Alexander.Replace("\"cavalry\": 104", "\"cavalry\": 120")).Any(e => e.Contains("over")), "passive over the cap");
            Assert.IsTrue(Errors(Alexander.Replace("\"ignoreZoc\": true", "\"ignoreZoc\": true, \"startMorale\": 3")).Any(e => e.Contains("start morale")), "ability changing start morale");
            Assert.IsTrue(Errors(Alexander.Replace("\"name\": \"Alexander\",", "\"name\": \"Alexander\", \"product\": \"com.example.alexander\",")).Any(e => e.Contains("product")), "product id off the convention");
            Assert.IsTrue(Errors(Alexander.Replace("\"passive\"", "\"home\": [ { \"battle\": \"gaugamela\", \"side\": 1 } ], \"passive\"")).Any(e => e.Contains("does not exist")), "home battle that is not in the game yet");
            Assert.IsTrue(Errors(Alexander.Replace("\"passive\"", "\"home\": [ { \"battle\": \"cannae\", \"side\": 3 } ], \"passive\"")).Any(e => e.Contains("side")), "home side out of range");
            Assert.IsTrue(Errors(Alexander.Replace("\"passive\"", "\"home\": [ { \"battle\": \"mohacs\", \"side\": 1 } ], \"passive\"")).Any(e => e.Contains("era")), "home battle of another era");
            Assert.Throws<BattleDataException>(() => GeneralLoader.FromJson(With(Alexander.Replace("\"passive\"", "\"pasive\""))), "typo in a key");
            Assert.Throws<BattleDataException>(() => GeneralLoader.FromJson(With(Alexander.Replace("\"cavalry\": 104", "\"cavalry\": 104.5"))), "a fraction");
        }

        [Test]
        public void ABattleThatNamesAGeneral_NeedsTheGeneralToListItAsHome()
        {
            var cat = Shipped();
            var austerlitz = Load("austerlitz");
            Assert.IsEmpty(GeneralValidator.ValidateBattle(austerlitz, cat));
            austerlitz.Sides[1].General = "kutuzov";   // what the owner's sign-off would add to the battle file
            Assert.IsTrue(GeneralValidator.ValidateBattle(austerlitz, cat).Any(e => e.Contains("home")), "the general must list the battle too");
            cat.Find("kutuzov").Home.Add(new HomeRef { Battle = "austerlitz", Side = 1 });
            Assert.IsEmpty(GeneralValidator.ValidateBattle(austerlitz, cat), "both lines present: valid");
            austerlitz.Sides[1].General = "nobody";
            Assert.IsTrue(GeneralValidator.ValidateBattle(austerlitz, cat).Any(e => e.Contains("unknown general")));
        }

        // ---------------- Napoleon and Kutuzov as shipped ----------------

        [Test]
        public void NapoleonAndKutuzov_AreNapoleonic_Paid_AndWithinTheCaps()
        {
            var cat = Shipped();
            var offers = ShippedOffers();
            foreach (var id in new[] { "napoleon", "kutuzov" })
            {
                var g = cat.Find(id);
                Assert.AreEqual("napoleonic", g.Era);
                Assert.IsFalse(offers.IsPermanentlyFree(id), id + " is paid");
                Assert.IsEmpty(GeneralValidator.Validate(g), id);
                // The era bonus is the same small step as for every other general (the cap is checked by the validator on the worst case).
                var worst = GeneralRules.WorstCase(g);
                Assert.LessOrEqual(worst.DealtPercent(UnitRules.Musketeers), GeneralValidator.MaxDealtOne, id);
            }
            Assert.IsTrue(cat.Find("napoleon").IsHome("austerlitz", 0));
            Assert.IsTrue(cat.Find("napoleon").IsHome("waterloo", 0));
            Assert.IsFalse(cat.Find("kutuzov").Home.Any(), "Kutuzov has no home battle until the owner signs off ledger row 5");
        }

        [Test]
        public void NapoleonsAbility_LiftsOneGroupsDamage_AndKutuzovsLetsTheGroupWithdrawFurtherAndTakeLess()
        {
            var cat = Shipped();
            // Napoleon: the chosen formation and friends within 2 hexes deal 106%; a distant friend does not.
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 6, 0);
            TestBattles.Unit(def, "b", 0, UnitRules.InfantryProfile, 5, 6, 0);
            TestBattles.Unit(def, "far", 0, UnitRules.InfantryProfile, 0, 8, 0);
            TestBattles.Unit(def, "e", 1, UnitRules.InfantryProfile, 4, 3, 3);
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 1, cat.Find("napoleon"), cat, null, true);
            s.BeginBattle();
            long Dealt(string id) => s.State.ModsOf(s.State.Find(id)).ApplyDealt(1000, s.State.Find(id).Profile);
            long a0 = Dealt("a"), b0 = Dealt("b"), far0 = Dealt("far");
            Assert.IsTrue(AbilityRules.CanUse(s.State, 0, "a", out var err), err);
            s.State.Pending[0] = new PendingAbility { TargetId = "a" };
            AbilityRules.FireAll(s.State, new Dictionary<string, Order>(), new List<BattleEvent>());
            Assert.Greater(Dealt("a"), a0);
            Assert.Greater(Dealt("b"), b0, "a friend within 2 hexes is lifted too");
            Assert.AreEqual(far0, Dealt("far"), "a distant friend is not");

            // Kutuzov: one step further on a withdrawal for the chosen formation.
            int Moved(bool useAbility)
            {
                var d = TestBattles.Field();
                TestBattles.Unit(d, "a", 0, UnitRules.InfantryProfile, 4, 5, 0);
                TestBattles.Unit(d, "e", 1, UnitRules.InfantryProfile, 4, 4, 3);
                var k = BattleSession.Start(d, 0, Difficulty.Normal, 1, cat.Find("kutuzov"), cat, null, true);
                k.BeginBattle();
                k.TryIssueOrder(Order.Withdraw("a"), out _);
                if (useAbility) Assert.IsTrue(k.TryUseAbility("a", out var e2), e2);
                var from = k.State.Find("a").Position;
                k.EndTurn();
                return k.State.Find("a").Position.DistanceTo(from);
            }
            Assert.AreEqual(Moved(false) + 1, Moved(true));
            Assert.AreEqual(97, cat.Find("kutuzov").Ability.Mods.AllTaken);
        }
    }
}
