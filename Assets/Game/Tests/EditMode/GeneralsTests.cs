using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleGame.Core.AI;
using BattleGame.Core.Data;
using BattleGame.Core.Generals;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Generals (docs/design/generals.md section 8): tests G1-G6 and G8-G13.</summary>
    public class GeneralsTests
    {
        static readonly string[] AllBattles = { "cannae", "thermopylae", "marathon", "leuctra", "mohacs", "vienna", "constantinople", "austerlitz", "waterloo", "zama", "carrhae" };

        // ---------------- helpers ----------------

        static string ReadGeneralsJson()
        {
            var candidates = new[]
            {
                Path.Combine(TestContext.CurrentContext.TestDirectory, "Generals", "generals.json"),  // dotnet test
                Path.Combine("Assets", "Game", "Resources", "Generals", "generals.json"),             // Unity editor
            };
            foreach (var p in candidates) if (File.Exists(p)) return File.ReadAllText(p);
            Assert.Fail("generals.json not found");
            return null;
        }

        static GeneralCatalog Shipped() => GeneralLoader.FromJson(ReadGeneralsJson());

        static GeneralOffers ShippedOffers()
        {
            var candidates = new[]
            {
                Path.Combine(TestContext.CurrentContext.TestDirectory, "Generals", "offers.json"),
                Path.Combine("Assets", "Game", "Resources", "Generals", "offers.json"),
            };
            foreach (var p in candidates) if (File.Exists(p)) return GeneralLoader.OffersFromJson(File.ReadAllText(p));
            Assert.Fail("offers.json not found");
            return null;
        }

        /// <summary>A one-general catalog; the general's mods come from JSON so the loader is part of every test.</summary>
        static GeneralCatalog Cat(string id, string passive, string ability, string era = "modern", string extra = "")
        {
            string json = "{ \"rev\": 1, \"generals\": [ { \"id\": \"" + id + "\", \"name\": \"" + id + "\", \"era\": \"" + era + "\"," +
                          " \"passive\": " + passive + ", \"ability\": " + ability + extra + " } ] }";
            return GeneralLoader.FromJson(json);
        }

        const string NoAbility = "{ \"name\": \"None\", \"target\": \"none\" }";

        /// <summary>A general whose every number is the identity: must never change a battle.</summary>
        static GeneralCatalog IdentityCatalog() => Cat("ident", "{}", NoAbility);

        /// <summary>Two identity generals: the player picks the first and the AI gets the second, so the AI-general paths run too.</summary>
        static GeneralCatalog TwoIdentityCatalog()
        {
            string g(string id) => "{ \"id\": \"" + id + "\", \"name\": \"" + id + "\", \"era\": \"modern\", \"passive\": {}, \"ability\": " + NoAbility + " }";
            return GeneralLoader.FromJson("{ \"rev\": 1, \"generals\": [ " + g("ident_a") + ", " + g("ident_b") + " ] }");
        }

        static string Strip(string fingerprint)
        {
            int i = fingerprint.IndexOf("|G", StringComparison.Ordinal);
            return i < 0 ? fingerprint : fingerprint.Substring(0, i);
        }

        static BattleDefinition Load(string id) => BattleLoader.FromJson(TestBattles.ReadBattleJson(id));

        static BattleSession Play(BattleDefinition def, int side, ulong seed, string mode, General g = null, GeneralCatalog cat = null)
        {
            var s = BattleSession.Start(def, side, Difficulty.Normal, seed, g, cat);
            s.BeginBattle();
            for (int guard = 0; guard < 50 && s.Phase == BattlePhase.Command; guard++)
            {
                if (mode == "ai") s.AutoOrderPlayer();
                else if (mode == "scripted") foreach (var o in EnemyAI.Decide(s.State, side, false)) s.TryIssueOrder(o, out _);
                s.EndTurn();
            }
            return s;
        }

        static BattleSession Field(GeneralCatalog cat, Action<BattleDefinition> setup, int side = 0)
        {
            var def = TestBattles.Field();
            setup(def);
            return BattleSession.Start(def, side, Difficulty.Normal, 1, cat?.Generals[0], cat);
        }

        static Formation F(BattleSession s, string id) => s.State.Find(id);

        // ---------------- G1: Classic is bit-identical ----------------

        [Test]
        public void G1_Classic_FingerprintHasNoGeneralSuffix()
        {
            var s = Play(TestBattles.Cannae(), 0, 5, "ai");
            Assert.IsFalse(s.State.Fingerprint().Contains("|G"));
            Assert.IsNull(s.PlayerGeneral);
            Assert.IsNull(s.AiGeneral);
        }

        [Test]
        public void G1_IdentityGeneral_ChangesNothing_InEveryBattleSideAndSeed()
        {
            var cat = TwoIdentityCatalog();
            foreach (var id in AllBattles)
            {
                string json = TestBattles.ReadBattleJson(id);
                foreach (var mode in new[] { "ai", "scripted" })
                    for (int side = 0; side < 2; side++)
                        for (ulong seed = 1; seed <= 4; seed++)
                        {
                            var classic = Play(BattleLoader.FromJson(json), side, seed, mode);
                            var general = Play(BattleLoader.FromJson(json), side, seed, mode, cat.Generals[0], cat);
                            Assert.IsNotNull(general.State.Gen);
                            Assert.AreEqual("ident_b", general.AiGeneral.Id);
                            Assert.IsTrue(general.State.AbilityUsed[1 - side], "the AI general used his (identity) ability, so DecideAbility and FireAll ran");
                            Assert.AreEqual(Strip(classic.State.Fingerprint()), Strip(general.State.Fingerprint()), id + " " + mode + " side " + side + " seed " + seed);
                            Assert.AreEqual(classic.GetResult().Score.Total, general.GetResult().Score.Total);
                        }
            }
        }

        // ---------------- G2 / G3: the damage step ----------------

        static BattleState TwoUnitState(GeneralCatalog catOrNull, int generalSide, Action<BattleDefinition> tweak = null)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitRules.CavalryProfile, 4, 6, 0);
            TestBattles.Unit(def, "b", 1, UnitRules.InfantryProfile, 4, 5, 3);
            tweak?.Invoke(def);
            BattleGenerals gens = null;
            if (catOrNull != null)
            {
                var g = catOrNull.Generals[0];
                gens = generalSide == 0 ? BattleGenerals.Build(def, g, null) : BattleGenerals.Build(def, null, g);
            }
            return new BattleState(def, 0, Difficulty.Normal, 1, gens);
        }

        static int Losses(BattleState s, string striker, string target, AttackPosition pos = AttackPosition.Front, bool charge = false)
        {
            var a = s.Find(striker);
            var t = s.Find(target);
            return Combat.ComputeLosses(s, a, a.Position, t, pos, false, charge, 100, 100);
        }

        [Test]
        public void G2_IdentitySet_LeavesComputeLossesUnchanged()
        {
            var classic = TwoUnitState(null, 0);
            var withIdentity = TwoUnitState(IdentityCatalog(), 0);
            Assert.IsNotNull(withIdentity.ModsOf(withIdentity.Find("a")));
            foreach (var pos in new[] { AttackPosition.Front, AttackPosition.Flank, AttackPosition.Rear })
                foreach (var charge in new[] { false, true })
                {
                    Assert.AreEqual(Losses(classic, "a", "b", pos, charge), Losses(withIdentity, "a", "b", pos, charge));
                    Assert.AreEqual(Losses(classic, "b", "a", pos, charge), Losses(withIdentity, "b", "a", pos, charge));
                }
        }

        [Test]
        public void G3_ABonus_AffectsOnlyItsOwnSide()
        {
            var cat = Cat("tester", "{ \"dealt\": { \"cavalry\": 108 }, \"flankAdd\": 20, \"charge\": { \"cavalry\": 10 } }", NoAbility);
            var classic = TwoUnitState(null, 0);
            var side0 = TwoUnitState(cat, 0);
            var side1 = TwoUnitState(cat, 1);
            Assert.Greater(Losses(side0, "a", "b"), Losses(classic, "a", "b"));
            Assert.AreEqual(Losses(classic, "a", "b"), Losses(side1, "a", "b"));
            Assert.Greater(Losses(side0, "a", "b", AttackPosition.Flank), Losses(classic, "a", "b", AttackPosition.Flank));
            Assert.Greater(Losses(side0, "a", "b", AttackPosition.Front, true), Losses(classic, "a", "b", AttackPosition.Front, true));
            Assert.AreEqual(Losses(classic, "b", "a"), Losses(side0, "b", "a"));
        }

        [Test]
        public void G3_TakenBonus_ProtectsOnlyItsOwnSide()
        {
            var cat = Cat("guard", "{ \"taken\": { \"all\": 94 } }", NoAbility);
            var classic = TwoUnitState(null, 0);
            var side0 = TwoUnitState(cat, 0);
            Assert.Less(Losses(side0, "b", "a"), Losses(classic, "b", "a"));
            Assert.AreEqual(Losses(classic, "a", "b"), Losses(side0, "a", "b"));
        }

        // ---------------- G4: shared profiles are never mutated ----------------

        static string ProfileSnapshot() => string.Join(";", UnitRules.AllProfiles.Select(p =>
            p.Id + "," + p.Stats.MovePoints + "," + p.Stats.Attack + "," + p.Stats.Defense + "," + p.Stats.Range + "," + p.Stats.ChargeBonus + "," + p.Stats.Initiative + "," + p.FirepowerPercent));

        [Test]
        public void G4_SharedProfiles_AreUnchangedAfterBattlesWithGenerals()
        {
            string before = ProfileSnapshot();
            var cat = Shipped();
            foreach (var id in AllBattles)
                foreach (var g in cat.Generals)
                    Play(Load(id), 0, 3, "ai", g, cat);
            Assert.AreEqual(before, ProfileSnapshot());
        }

        // ---------------- G5 / G6: save v2 and replay ----------------

        [Test]
        public void G5_Save_V1_StillLoads_AndClassicStaysVersion1()
        {
            var s = Play(TestBattles.Cannae(), 0, 9, "ai");
            string json = s.ToSave().ToJson();
            StringAssert.Contains("\"version\":1", json.Replace(" ", ""));
            StringAssert.DoesNotContain("general", json);
            var loaded = SaveData.FromJson(json);
            Assert.AreEqual(1, loaded.Version);
            Assert.IsNull(loaded.General);
            Assert.IsNull(loaded.Ability);
            var back = BattleSession.FromSave(TestBattles.Cannae(), loaded);
            Assert.AreEqual(s.State.Fingerprint(), back.State.Fingerprint());
        }

        [Test]
        public void G5_Save_V2_RoundTrips()
        {
            var cat = Shipped();
            var s = Play(TestBattles.Cannae(), 0, 11, "ai", cat.Find("hannibal"), cat);
            var save = s.ToSave();
            Assert.AreEqual("hannibal", save.General);
            Assert.IsNotNull(save.AiGeneral);
            Assert.AreEqual(1, save.GeneralsRev);
            var loaded = SaveData.FromJson(save.ToJson());
            Assert.AreEqual(2, loaded.Version);
            Assert.AreEqual(save.General, loaded.General);
            Assert.AreEqual(save.AiGeneral, loaded.AiGeneral);
            Assert.AreEqual(save.GeneralsRev, loaded.GeneralsRev);
            var back = BattleSession.FromSave(TestBattles.Cannae(), loaded, cat);
            Assert.AreEqual(s.State.Fingerprint(), back.State.Fingerprint());
        }

        [Test]
        public void G5_Save_V2_WithoutGeneral_Loads_AndV3_IsRefused()
        {
            string v2 = "{\"version\":2,\"battle\":\"cannae\",\"side\":0,\"difficulty\":\"normal\",\"seed\":\"4\",\"started\":false,\"deployments\":[],\"turns\":[]}";
            var save = SaveData.FromJson(v2);
            Assert.AreEqual(2, save.Version);
            Assert.IsNull(save.General);
            Assert.Throws<Core.Json.JsonException>(() => SaveData.FromJson(v2.Replace("\"version\":2", "\"version\":3")));
        }

        static BattleSession PlayWithAbility(GeneralCatalog cat, string id, int abilityTurn, string targetUnit, int side = 0, ulong seed = 21)
        {
            var s = BattleSession.Start(TestBattles.Cannae(), side, Difficulty.Normal, seed, cat.Find(id), cat);
            s.BeginBattle();
            for (int guard = 0; guard < 50 && s.Phase == BattlePhase.Command; guard++)
            {
                s.AutoOrderPlayer();
                if (s.State.Turn == abilityTurn) Assert.IsTrue(s.TryUseAbility(targetUnit, out var err), err);
                s.EndTurn();
            }
            return s;
        }

        [Test]
        public void G6_FromSave_ReplaysTheAbility()
        {
            var cat = Shipped();
            var s = PlayWithAbility(cat, "hannibal", 3, null);
            Assert.IsTrue(s.AbilityUsed);
            var save = SaveData.FromJson(s.ToSave().ToJson());
            Assert.AreEqual(3, save.Ability.Turn);
            var back = BattleSession.FromSave(TestBattles.Cannae(), save, cat);
            Assert.AreEqual(s.State.Fingerprint(), back.State.Fingerprint());
            Assert.AreEqual(s.GetResult().Score.Total, back.GetResult().Score.Total);

            // Without the ability the same orders play out differently: the ability really did something.
            var plain = Play(TestBattles.Cannae(), 0, 21, "ai", cat.Find("hannibal"), cat);
            Assert.AreNotEqual(Strip(plain.State.Fingerprint()), Strip(s.State.Fingerprint()));
        }

        [Test]
        public void G6_FromSave_IsStrict()
        {
            var cat = Shipped();
            var s = PlayWithAbility(cat, "hannibal", 2, null);
            var save = s.ToSave();
            Assert.Throws<ArgumentException>(() => BattleSession.FromSave(TestBattles.Cannae(), save), "a general save needs the catalog");
            save.AiGeneral = "hannibal";
            Assert.Throws<ArgumentException>(() => BattleSession.FromSave(TestBattles.Cannae(), save, cat), "the AI general is recomputed");
            save.AiGeneral = s.AiGeneral.Id;
            save.GeneralsRev = 2;
            Assert.Throws<ArgumentException>(() => BattleSession.FromSave(TestBattles.Cannae(), save, cat), "revision must match");
            save.GeneralsRev = 1;
            save.General = "nobody";
            Assert.Throws<ArgumentException>(() => BattleSession.FromSave(TestBattles.Cannae(), save, cat));
        }

        [Test]
        public void G6_TheAbilityIsOnceOnly_AndCanBeTakenBack()
        {
            var cat = Shipped();
            var s = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 1, cat.Find("hannibal"), cat);
            Assert.IsFalse(s.TryUseAbility(null, out _), "not before the battle starts");
            s.BeginBattle();
            Assert.IsFalse(s.TryUseAbility("c_hcav", out _), "Hannibal's ability has no target");
            Assert.IsTrue(s.TryUseAbility(null, out _));
            Assert.IsFalse(s.TryUseAbility(null, out _), "already chosen");
            Assert.IsTrue(s.ClearAbility());
            Assert.IsNull(s.PendingAbility);
            Assert.IsTrue(s.TryUseAbility(null, out _));
            s.EndTurn();
            Assert.IsTrue(s.AbilityUsed);
            Assert.IsFalse(s.TryUseAbility(null, out var why));
            StringAssert.Contains("used", why);
        }

        [Test]
        public void G6_AClassicSession_HasNoAbility()
        {
            var s = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 1);
            s.BeginBattle();
            Assert.IsFalse(s.TryUseAbility(null, out _));
            Assert.Throws<ArgumentException>(() => BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 1, Shipped().Generals[0], null));
        }

        // ---------------- G8: validator ----------------

        [Test]
        public void G8_TheShippedGenerals_AreValid()
        {
            var cat = Shipped();
            Assert.AreEqual(new[] { "hannibal", "suleiman", "wellington", "napoleon", "kutuzov" }, cat.Generals.Select(g => g.Id).ToArray());
            Assert.IsEmpty(GeneralValidator.Validate(cat));
            var offers = ShippedOffers();
            Assert.IsEmpty(GeneralValidator.Validate(offers, cat));
            Assert.AreEqual(new[] { "hannibal", "suleiman", "wellington" }, offers.Free.ToArray(), "the free three");
            Assert.AreEqual(3, offers.Free.Select(id => cat.Find(id).Era).Distinct().Count(), "the free three come from three eras");
        }

        static List<string> Check(string passive, string ability = "{ \"name\": \"A\", \"target\": \"none\" }", string era = "modern") =>
            GeneralValidator.Validate(Cat("tester", passive, ability, era).Generals[0]);

        [Test]
        public void G8_PassiveCaps()
        {
            Assert.IsEmpty(Check("{ \"dealt\": { \"cavalry\": 106 } }"));
            Assert.IsNotEmpty(Check("{ \"dealt\": { \"cavalry\": 109 } }"), "one scope over 108");
            Assert.IsNotEmpty(Check("{ \"dealt\": { \"all\": 105 } }"), "all scopes over 104");
            Assert.IsEmpty(Check("{ \"dealt\": { \"all\": 103 } }"));
            Assert.IsNotEmpty(Check("{ \"taken\": { \"cavalry\": 91 } }"), "one scope under 92");
            Assert.IsNotEmpty(Check("{ \"taken\": { \"all\": 95 } }"), "all scopes under 96");
            Assert.IsNotEmpty(Check("{ \"startMorale\": 9 }"), "over the cap of 8 (era and home add nothing since the first sweep, see generals-balance.md)");
            Assert.IsEmpty(Check("{ \"startMorale\": 8 }"));
            Assert.IsNotEmpty(Check("{ \"flankAdd\": 21 }"));
            Assert.IsNotEmpty(Check("{ \"rearAdd\": 21 }"));
            Assert.IsNotEmpty(Check("{ \"rally\": 9 }"));
            Assert.IsNotEmpty(Check("{ \"recovery\": 6 }"));
            Assert.IsNotEmpty(Check("{ \"dealt\": { \"cavalry\": 99 } }"), "a passive cannot hurt its own side");
            Assert.IsNotEmpty(Check("{ \"moveAdd\": 1 }"), "ability-only hook");
            Assert.IsNotEmpty(Check("{ \"seizeInitiative\": true }"), "ability-only hook");
        }

        [Test]
        public void G8_CombinedCap_CountsAllMatchingScopes_AndEraAndHome()
        {
            // Musketeers match Infantry and Firearm: 104 x 105 = 109 > 108, although each scope alone is fine.
            Assert.IsNotEmpty(Check("{ \"dealt\": { \"infantry\": 104, \"firearm\": 105 } }"));
            Assert.IsEmpty(Check("{ \"dealt\": { \"infantry\": 103, \"firearm\": 104 } }"));
            // Artillery matches Ranged and Guns.
            Assert.IsNotEmpty(Check("{ \"dealt\": { \"ranged\": 104, \"guns\": 104 } }"));
            // The era step multiplies in: Guns 107 x era 101 = 108 is the most a Guns general can have.
            Assert.IsEmpty(Check("{ \"dealt\": { \"guns\": 107 } }"));
            Assert.IsNotEmpty(Check("{ \"dealt\": { \"guns\": 108 } }"));
        }

        [Test]
        public void G8_AbilityCaps_AndStructure()
        {
            Assert.IsEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"turns\": 2, \"mods\": { \"dealt\": { \"all\": 125 } } }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"mods\": { \"dealt\": { \"all\": 130 } } }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"mods\": { \"taken\": { \"all\": 70 } } }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"turns\": 3 }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"radius\": 4 }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"mods\": { \"moveAdd\": 4 } }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"moraleInstant\": 21 }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"none\", \"radius\": 1 }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"dropOrder\": true }"), "dropOrder needs an enemy");
            Assert.IsEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"enemy\", \"dropOrder\": true }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"enemy\", \"mods\": { \"dealt\": { \"all\": 110 } } }"));
            Assert.IsNotEmpty(Check("{}", "{ \"name\": \"A\", \"target\": \"own\", \"mods\": { \"moraleFloor\": 30 } }"));
        }

        [Test]
        public void G8_CatalogRules()
        {
            var one = Cat("tester", "{}", NoAbility).Generals[0];
            var cat = new GeneralCatalog { Rev = 1 };
            cat.Generals.Add(one);
            cat.Generals.Add(one);
            Assert.IsTrue(GeneralValidator.Validate(cat).Any(e => e.Contains("Duplicate")));
            Assert.IsTrue(Check("{}", era: "stone").Any(e => e.Contains("era")));
            foreach (var bad in new[] { "Hannibal", "han-ibal", "han1bal", "" }) Assert.IsFalse(GeneralValidator.IsValidId(bad), bad);
            Assert.IsTrue(GeneralValidator.IsValidId("jan_iii_sobieski"));
            var withProduct = Cat("tester", "{}", NoAbility).Generals[0];
            Assert.AreEqual("com.refought.game.general.tester", withProduct.Product, "every general gets the conventional product id, free or paid");
            Assert.IsEmpty(GeneralValidator.Validate(withProduct));
            withProduct.Product = "com.example.other";
            Assert.IsNotEmpty(GeneralValidator.Validate(withProduct), "a product id that breaks the convention is refused");
        }

        [Test]
        public void G8_BattleFiles_AreChecked_AgainstTheRoster()
        {
            var cat = Shipped();
            foreach (var id in AllBattles)
            {
                var def = Load(id);
                Assert.IsEmpty(BattleValidator.Validate(def), id);
                Assert.IsEmpty(GeneralValidator.ValidateBattle(def, cat), id);
            }
            var cannae = TestBattles.Cannae();
            cannae.Sides[1].General = "hannibal";      // not his home side
            Assert.IsNotEmpty(GeneralValidator.ValidateBattle(cannae, cat));
            cannae.Sides[1].General = "someone";
            Assert.IsNotEmpty(GeneralValidator.ValidateBattle(cannae, cat));
            cannae = TestBattles.Cannae();
            cannae.Sides[0].AiDamagePercentWithGeneral = cannae.Sides[0].AiDamagePercent + 16;
            Assert.IsTrue(BattleValidator.Validate(cannae).Any(e => e.Contains("aiDamagePercentWithGeneral")));
            cannae.Sides[0].AiDamagePercentWithGeneral = cannae.Sides[0].AiDamagePercent - 5;
            Assert.IsEmpty(BattleValidator.Validate(cannae));
            cannae.Sides[0].AiDamagePercent = 195;
            cannae.Sides[0].AiDamagePercentWithGeneral = -1;
            Assert.IsTrue(BattleValidator.Validate(cannae).Any(e => e.Contains("would pass")));
            cannae = TestBattles.Cannae();
            cannae.Era = "stone";
            Assert.IsTrue(BattleValidator.Validate(cannae).Any(e => e.Contains("era")));
        }

        // ---------------- G9: every instant effect on a small map ----------------

        static BattleSession AbilityField(string ability, Action<BattleDefinition> units, string passive = "{}")
        {
            var cat = Cat("tester", passive, ability);
            return Field(cat, def =>
            {
                units(def);
                // A spare far-away pair keeps the battle going.
                TestBattles.Unit(def, "far0", 0, UnitRules.InfantryProfile, 0, 8, 0);
                TestBattles.Unit(def, "far1", 1, UnitRules.InfantryProfile, 8, 0, 3);
            });
        }

        [Test]
        public void G9_MoveAdd_ExtendsAMove_ForTheChosenFormationOnly()
        {
            string ability = "{ \"name\": \"March\", \"target\": \"own\", \"mods\": { \"moveAdd\": 2 } }";
            Action<BattleDefinition> units = def =>
            {
                TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 8, 0);
                TestBattles.Unit(def, "b", 0, UnitRules.InfantryProfile, 6, 8, 0);
            };
            int otherMoved = -1;
            int Moved(bool useAbility)
            {
                var s = AbilityField(ability, units);
                s.BeginBattle();
                s.TryIssueOrder(Order.Move("a", Hex.FromOffset(4, 0)), out _);
                s.TryIssueOrder(Order.Move("b", Hex.FromOffset(6, 0)), out _);
                if (useAbility) Assert.IsTrue(s.TryUseAbility("a", out var err), err);
                var a0 = F(s, "a").Position; var b0 = F(s, "b").Position;
                s.EndTurn();
                int da = F(s, "a").Position.DistanceTo(a0), db = F(s, "b").Position.DistanceTo(b0);
                if (otherMoved >= 0) Assert.AreEqual(otherMoved, db, "the other formation is not affected");
                otherMoved = db;
                return da;
            }
            int plain = Moved(false);
            Assert.Greater(Moved(true), plain, "2 more move points buy at least one more hex");
        }

        [Test]
        public void G9_WithdrawAdd_AddsAStep()
        {
            string ability = "{ \"name\": \"Refuse\", \"target\": \"own\", \"mods\": { \"withdrawAdd\": 1 } }";
            int Moved(bool useAbility)
            {
                var s = AbilityField(ability, def =>
                {
                    TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 5, 0);
                    TestBattles.Unit(def, "e", 1, UnitRules.InfantryProfile, 4, 4, 3);
                });
                s.BeginBattle();
                s.TryIssueOrder(Order.Withdraw("a"), out _);
                if (useAbility) Assert.IsTrue(s.TryUseAbility("a", out var err), err);
                var a0 = F(s, "a").Position;
                s.EndTurn();
                return F(s, "a").Position.DistanceTo(a0);
            }
            Assert.AreEqual(Moved(false) + 1, Moved(true));
        }

        [Test]
        public void G9_IgnoreZoc_ReachesPastAnEnemy()
        {
            string ability = "{ \"name\": \"Slip\", \"target\": \"own\", \"mods\": { \"ignoreZoc\": true } }";
            var s = AbilityField(ability, def =>
            {
                TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 6, 0);
                TestBattles.Unit(def, "e", 1, UnitRules.InfantryProfile, 3, 4, 3);
                TestBattles.Unit(def, "e2", 1, UnitRules.InfantryProfile, 4, 4, 3);
                TestBattles.Unit(def, "e3", 1, UnitRules.InfantryProfile, 5, 4, 3);
            });
            s.BeginBattle();
            int before = Pathfinder.Reachable(s.State, F(s, "a")).Count;
            s.State.Active.Add(new ActiveAbility { Side = 0, Ability = s.PlayerGeneral.Ability, Units = new HashSet<string> { "a" }, TurnsLeft = 1 });
            s.State.ModsChanged();
            Assert.Greater(Pathfinder.Reachable(s.State, F(s, "a")).Count, before);
            var twin = new BattleState(s.Definition, 0, Difficulty.Normal, 1);
            Assert.AreEqual(Pathfinder.Reachable(twin, twin.Find("far0")).Count, Pathfinder.Reachable(s.State, F(s, "far0")).Count, "other formations are unaffected");
        }

        [Test]
        public void G9_SeizeInitiative_LeadsEveryClass()
        {
            string ability = "{ \"name\": \"Seize\", \"target\": \"none\", \"mods\": { \"seizeInitiative\": true } }";
            var s = AbilityField(ability, def =>
            {
                TestBattles.Unit(def, "a", 0, UnitRules.CavalryProfile, 4, 6, 0);
                TestBattles.Unit(def, "e", 1, UnitRules.CavalryProfile, 4, 3, 3);
            });
            s.BeginBattle();
            s.EndTurn();  // turn 2: side 1 normally leads
            var normal = TurnResolver.InitiativeOrder(s.State);
            Assert.AreEqual(1, normal[0].Side);
            s.State.Active.Add(new ActiveAbility { Side = 0, Ability = s.PlayerGeneral.Ability, Units = null, TurnsLeft = 1 });
            var seized = TurnResolver.InitiativeOrder(s.State);
            Assert.AreEqual(0, seized[0].Side);
            Assert.AreEqual(normal.Count, seized.Count);
        }

        [Test]
        public void G9_MoraleFloor_KeepsAFormationFromRouting_ForTwoTurns()
        {
            string ability = "{ \"name\": \"Hold\", \"target\": \"own\", \"turns\": 2, \"mods\": { \"moraleFloor\": 21 } }";
            var s = AbilityField(ability, def => TestBattles.Unit(def, "a", 0, UnitRules.HeavyProfile, 4, 6, 0));
            s.BeginBattle();
            Assert.IsTrue(s.TryUseAbility("a", out _));
            s.EndTurn();
            Assert.AreEqual(1, s.State.Active.Count, "still on for turn 2");
            var a = F(s, "a");
            a.Morale = 3;
            Morale.Update(s.State, a, new List<BattleEvent>());
            Assert.AreEqual(21, a.Morale);
            Assert.AreEqual(FormationState.Shaken, a.State);
            s.EndTurn();
            Assert.AreEqual(0, s.State.Active.Count, "expired after two turns");
            a.Morale = 3;
            Morale.Update(s.State, a, new List<BattleEvent>());
            Assert.AreEqual(FormationState.Routing, a.State);
        }

        [Test]
        public void G9_MoraleInstant_RaisesMorale_UpToStartPlus10_ForFormationsInRadius()
        {
            string ability = "{ \"name\": \"Rally\", \"target\": \"own\", \"radius\": 2, \"moraleInstant\": 15 }";
            var s = AbilityField(ability, def =>
            {
                TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 6, 0, 5000, 80);
                TestBattles.Unit(def, "b", 0, UnitRules.InfantryProfile, 5, 6, 0, 5000, 80);
                TestBattles.Unit(def, "c", 0, UnitRules.InfantryProfile, 0, 6, 0, 5000, 80);
            });
            s.BeginBattle();
            F(s, "a").Morale = 40; F(s, "a").State = FormationState.Shaken;
            F(s, "b").Morale = 75;
            F(s, "c").Morale = 40;
            Assert.IsTrue(s.TryUseAbility("a", out _));
            // Fire without the recovery phase: only the instant effect.
            AbilityRules.FireAll(s.State, new Dictionary<string, Order>(), new List<BattleEvent>());
            Assert.AreEqual(55, F(s, "a").Morale);
            Assert.AreEqual(FormationState.Ready, F(s, "a").State, "back above the shaken line");
            Assert.AreEqual(90, F(s, "b").Morale, "75 + 15 capped at start morale 80 + 10");
            Assert.AreEqual(40, F(s, "c").Morale, "out of radius");
        }

        [Test]
        public void G9_FaceEnemy_TurnsFormationsInContact()
        {
            string ability = "{ \"name\": \"Reform\", \"target\": \"own\", \"radius\": 1, \"faceEnemy\": true }";
            var s = AbilityField(ability, def =>
            {
                TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 5, 0);
                TestBattles.Unit(def, "e", 1, UnitRules.InfantryProfile, 5, 5, 3);
            });
            s.BeginBattle();
            F(s, "a").Facing = HexDir.Normalize(F(s, "a").Facing + 3);
            Assert.IsTrue(s.TryUseAbility("a", out _));
            AbilityRules.FireAll(s.State, new Dictionary<string, Order>(), new List<BattleEvent>());
            var a = F(s, "a"); var e = F(s, "e");
            Assert.AreEqual(a.Position.DirectionToNeighbor(e.Position), a.Facing, "faces the enemy it fights");
        }

        [Test]
        public void G9_DropOrder_ReplacesAnEnemyOrder_AndNeedsAnEnemyInReach()
        {
            string ability = "{ \"name\": \"Ambush\", \"target\": \"enemy\", \"dropOrder\": true }";
            Action<BattleDefinition> units = def =>
            {
                TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 6, 0);
                TestBattles.Unit(def, "e", 1, UnitRules.InfantryProfile, 4, 3, 3);
            };
            Hex EnemyAfter(bool useAbility)
            {
                var s = AbilityField(ability, units);
                s.BeginBattle();
                if (useAbility) Assert.IsTrue(s.TryUseAbility("e", out var err), err);
                s.EndTurn();
                return F(s, "e").Position;
            }
            Assert.AreNotEqual(Hex.FromOffset(4, 3), EnemyAfter(false), "the AI advances");
            Assert.AreEqual(Hex.FromOffset(4, 3), EnemyAfter(true), "the dropped order leaves it where it stood");

            var s2 = AbilityField(ability, units);
            s2.BeginBattle();
            Assert.IsFalse(s2.TryUseAbility("a", out _), "not an enemy");
            Assert.IsFalse(s2.TryUseAbility("far1", out var why), "too far from every formation of yours");
            StringAssert.Contains("reach", why);
        }

        [Test]
        public void G9_IgnoreShaken_RemovesTheShakenStrikePenalty()
        {
            var cat = Cat("tester", "{}", NoAbility);
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 6, 0);
            TestBattles.Unit(def, "b", 1, UnitRules.InfantryProfile, 4, 5, 3);
            var s = new BattleState(def, 0, Difficulty.Normal, 1, BattleGenerals.Build(def, cat.Generals[0], null));
            int ready = Losses(s, "a", "b");
            s.Find("a").State = FormationState.Shaken;
            int shaken = Losses(s, "a", "b");
            s.Active.Add(new ActiveAbility { Side = 0, Ability = new GeneralAbility { Mods = new ModifierSet { IgnoreShaken = true } }, TurnsLeft = 1 });
            s.ModsChanged();
            Assert.Less(shaken, ready);
            Assert.AreEqual(ready, Losses(s, "a", "b"));
        }

        [Test]
        public void G9_MoraleHooks_Rally_Recovery_RoutSpread()
        {
            var s = AbilityField(NoAbility, def =>
            {
                TestBattles.Unit(def, "a", 0, UnitRules.InfantryProfile, 4, 7, 0, 5000, 60);
                TestBattles.Unit(def, "b", 0, UnitRules.InfantryProfile, 5, 7, 0, 5000, 60);
            }, "{ \"rally\": 5, \"recovery\": 3, \"routSpreadCut\": 3 }");
            s.BeginBattle();
            var a = F(s, "a"); var b = F(s, "b");
            a.Morale = 30; a.State = FormationState.Shaken;
            Morale.Rally(s.State, a, new List<BattleEvent>());
            Assert.AreEqual(50, a.Morale, "30 + 15 + 5");
            b.Morale = 30; b.State = FormationState.Shaken;
            s.EndTurn();
            Assert.AreEqual(38, b.Morale, "30 + 5 + 3 out of contact");

            b.Morale = 60; b.State = FormationState.Ready;
            a.Morale = 5;
            Morale.Update(s.State, a, new List<BattleEvent>());
            Assert.AreEqual(FormationState.Routing, a.State);
            Assert.AreEqual(53, b.Morale, "rout spread 10 - 3");
        }

        [Test]
        public void G9_FlankHit_AndBreakMorale_AreAddedExactly()
        {
            var cat = Cat("tester", "{ \"flankMoraleHitAdd\": 3, \"breakMorale\": 3 }", NoAbility);
            void Strike(GeneralCatalog c, out Formation att, out Formation def)
            {
                var d = TestBattles.Field();
                TestBattles.Unit(d, "a", 0, UnitRules.InfantryProfile, 4, 6, 0);
                TestBattles.Unit(d, "b", 1, UnitRules.InfantryProfile, 4, 5, 1);  // facing NE: struck from the south = flank
                var st = new BattleState(d, 0, Difficulty.Normal, 1, c == null ? null : BattleGenerals.Build(d, c.Generals[0], null));
                att = st.Find("a"); def = st.Find("b");
                Assert.AreEqual(AttackPosition.Flank, Combat.PositionOf(def, att.Position));
                def.Morale = 40;  // not low enough to rout from the plain hit
                Combat.Resolve(st, att, def, false, 100, new List<BattleEvent>());
            }
            Strike(null, out var attPlain, out var defPlain);
            Strike(cat, out var attGen, out var defGen);
            Assert.AreEqual(defPlain.Strength, defGen.Strength, "same rolls, same losses");
            Assert.AreEqual(defPlain.Morale - 3, defGen.Morale, "3 more morale lost to a flank attack");

            // Break morale: a defender that routs from the blow gives the attacker +5, plus 3 with Suleiman-style bonus.
            void Break(GeneralCatalog c, out Formation att, out Formation def)
            {
                var d = TestBattles.Field();
                TestBattles.Unit(d, "a", 0, UnitRules.InfantryProfile, 4, 6, 0, 5000, 70);
                TestBattles.Unit(d, "b", 1, UnitRules.InfantryProfile, 4, 5, 1);
                var st = new BattleState(d, 0, Difficulty.Normal, 1, c == null ? null : BattleGenerals.Build(d, c.Generals[0], null));
                att = st.Find("a"); def = st.Find("b");
                def.Morale = 22;
                Combat.Resolve(st, att, def, false, 100, new List<BattleEvent>());
            }
            Break(null, out attPlain, out defPlain);
            Break(cat, out attGen, out defGen);
            Assert.AreEqual(FormationState.Routing, defPlain.State);
            Assert.AreEqual(FormationState.Routing, defGen.State);
            Assert.AreEqual(attPlain.Morale + 3, attGen.Morale, "break morale +3 on top of the usual +5");
        }

        static int VictimMorale(GeneralCatalog side1, bool fire1, string passive1Unused = null)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "v", 0, UnitRules.InfantryProfile, 4, 4, 0, 5000, 80);
            TestBattles.Unit(def, "e1", 1, UnitRules.InfantryProfile, 4, 3, 3);
            TestBattles.Unit(def, "e2", 1, UnitRules.InfantryProfile, 3, 4, 1);
            TestBattles.Unit(def, "e3", 1, UnitRules.InfantryProfile, 5, 4, 5);
            var s = new BattleState(def, 0, Difficulty.Normal, 1, side1 == null ? null : BattleGenerals.Build(def, null, side1.Generals[0]));
            if (fire1) s.Pending[1] = new PendingAbility();
            TurnResolver.Resolve(s, new List<Order> { Order.Hold("v") });
            Assert.IsTrue(s.Find("v").OnField);
            return s.Find("v").Morale;
        }

        static int VictimMoraleWithOwnGeneral(GeneralCatalog side0)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "v", 0, UnitRules.InfantryProfile, 4, 4, 0, 5000, 80);
            TestBattles.Unit(def, "e1", 1, UnitRules.InfantryProfile, 4, 3, 3);
            TestBattles.Unit(def, "e2", 1, UnitRules.InfantryProfile, 3, 4, 1);
            TestBattles.Unit(def, "e3", 1, UnitRules.InfantryProfile, 5, 4, 5);
            var s = new BattleState(def, 0, Difficulty.Normal, 1, BattleGenerals.Build(def, side0.Generals[0], null));
            TurnResolver.Resolve(s, new List<Order> { Order.Hold("v") });
            return s.Find("v").Morale;
        }

        [Test]
        public void G9_Encirclement_EncircledCut_AndEncircleAdd()
        {
            int plain = VictimMorale(null, false);
            var cutter = Cat("cutter", "{ \"encircledCut\": 3 }", NoAbility);
            Assert.AreEqual(plain + 3, VictimMoraleWithOwnGeneral(cutter), "the surrounded side's general softens it: 10 - 3");
            var jaws = Cat("jaws", "{}", "{ \"name\": \"Jaws\", \"target\": \"none\", \"mods\": { \"encircleAdd\": 5 } }");
            Assert.AreEqual(plain, VictimMorale(jaws, false), "not yet used");
            Assert.AreEqual(plain - 5, VictimMorale(jaws, true), "the encircling side's ability: 10 + 5");
        }

        static int StrengthAfterCutDown(GeneralCatalog side0, GeneralCatalog side1)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "v", 0, UnitRules.InfantryProfile, 4, 4, 0, 5000, 80);
            TestBattles.Unit(def, "c", 1, UnitRules.CavalryProfile, 4, 3, 0);   // faces away (north): never strikes the router
            TestBattles.Unit(def, "far0", 0, UnitRules.InfantryProfile, 0, 8, 0);
            var g0 = side0?.Generals[0]; var g1 = side1?.Generals[0];
            var s = new BattleState(def, 0, Difficulty.Normal, 1, g0 == null && g1 == null ? null : BattleGenerals.Build(def, g0, g1));
            s.Find("v").State = FormationState.Routing;
            s.Find("v").Morale = 10;
            TurnResolver.Resolve(s, new List<Order>());
            var v = s.Find("v");
            Assert.IsTrue(v.OnField);
            return v.Strength;
        }

        [Test]
        public void G9_CutDown_OwnAndCavalry()
        {
            Assert.AreEqual(4500, StrengthAfterCutDown(null, null), "cavalry cuts down 10% of a router");
            Assert.AreEqual(4650, StrengthAfterCutDown(Cat("kut", "{ \"cutDownOwn\": 70 }", NoAbility), null), "his own routers lose 7%");
            Assert.AreEqual(4425, StrengthAfterCutDown(null, Cat("mon", "{ \"cutDownCav\": 115 }", NoAbility)), "the enemy's cavalry cut down 11.5%");
            Assert.AreEqual(4500, StrengthAfterCutDown(null, Cat("mon", "{ \"cutDownOwn\": 70 }", NoAbility)), "the enemy's own-router bonus is not ours");
        }

        // ---------------- G10: era, home and cap arithmetic ----------------

        [Test]
        public void G10_EraAndHome_Arithmetic()
        {
            var cat = Shipped();
            var hannibal = cat.Find("hannibal");
            var cannaeDef = TestBattles.Cannae();
            Assert.AreEqual("ancient", cannaeDef.Era);

            var home = GeneralRules.SetFor(hannibal, cannaeDef.Era, cannaeDef.Id, 0);
            Assert.AreEqual(101, home.All, "era: +1% dealt for every scope");
            Assert.AreEqual(GeneralRules.EraStartMorale + GeneralRules.HomeStartMorale, home.StartMoraleAdd, "era and home start morale (0 each since the first balance sweep)");
            Assert.AreEqual(hannibal.Passive.FlankAdd, home.FlankAdd);
            var awayFromHome = GeneralRules.SetFor(hannibal, cannaeDef.Era, cannaeDef.Id, 1);
            Assert.AreEqual(GeneralRules.EraStartMorale, awayFromHome.StartMoraleAdd, "era only");
            var otherEra = GeneralRules.SetFor(hannibal, "earlymodern", "mohacs", 0);
            Assert.AreEqual(100, otherEra.All);
            Assert.AreEqual(0, otherEra.StartMoraleAdd);
            var noEra = GeneralRules.SetFor(hannibal, null, "x", 0);
            Assert.AreEqual(0, noEra.StartMoraleAdd);

            var suleiman = cat.Find("suleiman");
            var mohacs = GeneralRules.SetFor(suleiman, "earlymodern", "mohacs", 0);
            Assert.AreEqual(103, mohacs.DealtPercent(UnitRules.Musketeers), "Firearm 102 then era 101: 103, under the cap of 108");
            Assert.AreEqual(101, mohacs.DealtPercent(UnitRules.InfantryProfile));
            Assert.AreEqual(101, mohacs.DealtPercent(UnitRules.CavalryProfile));
            Assert.AreEqual(0, mohacs.StartMoraleAdd);
            Assert.AreEqual(0, mohacs.BreakMoraleAdd);
        }

        [Test]
        public void G10_StartMorale_IsRaisedOnTheGeneralsSideOnly_AndCapsAt100()
        {
            var def = TestBattles.Cannae();
            var cat = Cat("sm", "{ \"startMorale\": 4 }", NoAbility, "ancient");
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 1, cat.Find("sm"), cat);
            foreach (var u in s.State.Units)
            {
                var original = def.Units.First(d => d.Id == u.Id);
                int expected = u.Side == 0 ? Math.Min(100, original.Morale + 4) : original.Morale;
                Assert.AreEqual(expected, u.Morale, u.Id);
                Assert.AreEqual(expected, u.StartMorale, u.Id);
            }
        }

        [Test]
        public void G10_TheEraBonus_IsLiveOnlyInABattleOfThatEra()
        {
            var wellington = Shipped().Find("wellington");
            // The bonus is live exactly in the Napoleonic battles (Austerlitz, Waterloo); every older era stays unaffected.
            foreach (var id in AllBattles)
                if (id == "austerlitz" || id == "waterloo") Assert.AreEqual(wellington.Era, Load(id).Era, id);
                else Assert.AreNotEqual(wellington.Era, Load(id).Era, id);
        }

        static string FindBattleFile(string name)
        {
            var candidates = new[]
            {
                Path.Combine(TestContext.CurrentContext.TestDirectory, "Battles", name),
                Path.Combine("Assets", "Game", "Resources", "Battles", name),
            };
            foreach (var p in candidates) if (File.Exists(p)) return p;
            Assert.Fail("not found: " + name);
            return null;
        }

        [Test]
        public void G10_CatalogIndex_AgreesWithTheBattleFiles()
        {
            var index = BattleCatalog.FromJson(File.ReadAllText(FindBattleFile("index.json")));
            Assert.AreEqual(AllBattles.Length, index.Count);
            foreach (var e in index)
            {
                Assert.IsNotNull(e.Era, e.Id);
                Assert.AreEqual(Load(e.Id).Era, e.Era, e.Id);
            }
            Assert.AreEqual("earlymodern", index.First(e => e.Id == "mohacs").Era);
            Assert.AreEqual("medieval", index.First(e => e.Id == "mohacs").Pack, "the pack is only the sold item");
            Assert.Throws<BattleDataException>(() => BattleCatalog.FromJson("{ \"battles\": [ { \"id\": \"x\", \"era\": \"stone\" } ] }"));
            Assert.IsNull(BattleCatalog.FromJson("{ \"battles\": [ { \"id\": \"x\" } ] }")[0].Era);
        }

        // ---------------- G11: loader strictness ----------------

        static void LoaderRejects(string json, string why) => Assert.Throws<BattleDataException>(() => GeneralLoader.FromJson(json), why);

        const string Good = "{ \"id\": \"g\", \"name\": \"G\", \"era\": \"ancient\", \"passive\": {}, \"ability\": { \"name\": \"A\", \"target\": \"none\" } }";

        static string One(string general) => "{ \"rev\": 1, \"generals\": [ " + general + " ] }";

        [Test]
        public void G11_Loader_ReadsTheShippedFile()
        {
            var cat = Shipped();
            Assert.AreEqual(1, cat.Rev);
            var h = cat.Find("hannibal");
            Assert.AreEqual(4, h.Passive.FlankAdd);
            Assert.AreEqual(AbilityTarget.None, h.Ability.Target);
            Assert.AreEqual(10, h.Ability.Mods.FlankAdd);
            Assert.IsTrue(h.IsHome("cannae", 0));
            Assert.IsFalse(h.IsHome("cannae", 1));
            var s = cat.Find("suleiman");
            Assert.AreEqual(102, s.Passive.Dealt[(int)ModScope.Firearm]);
            Assert.AreEqual(ModScope.Firearm, s.Ability.Requires);
            Assert.AreEqual(112, s.Ability.Mods.All);
            Assert.AreEqual(99, cat.Find("wellington").Passive.AllTaken);
            Assert.IsNull(cat.Find("nobody"));
            Assert.IsNull(cat.Find(null));
        }

        [Test]
        public void G11_Loader_IsStrict()
        {
            Assert.DoesNotThrow(() => GeneralLoader.FromJson(One(Good)));
            LoaderRejects(One(Good).Replace("\"rev\": 1,", "\"rev\": 1, \"extra\": 1,"), "unknown file key");
            LoaderRejects(One(Good.Replace("\"era\"", "\"free\": true, \"era\"")), "free now lives in offers.json, not in a general");
            LoaderRejects(One(Good.Replace("\"era\"", "\"eras\"")), "unknown general key (and missing era)");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"flankAd\": 5 }")), "typo in a mod name");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"flankAdd\": 5.5 }")), "fraction");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"flankAdd\": 5.0 }")), "a double even when whole");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"flankAdd\": \"5\" }")), "string for a number");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"flankAdd\": true }")), "bool for a number");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"ignoreZoc\": 1 }")), "number for a flag");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"dealt\": { \"navy\": 105 } }")), "unknown scope");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": { \"charge\": { \"all\": 5 } }")), "charge has no 'all'");
            LoaderRejects(One(Good.Replace("\"none\"", "\"everyone\"")), "unknown ability target");
            LoaderRejects(One(Good.Replace("\"name\": \"A\"", "\"name\": \"A\", \"speed\": 2")), "unknown ability key");
            LoaderRejects(One(Good.Replace("\"id\": \"g\", ", "")), "missing id");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": {}, \"home\": [ { \"battle\": \"x\", \"side\": 0, \"hex\": 1 } ]")), "unknown home key");
            LoaderRejects(One(Good.Replace("\"passive\": {}", "\"passive\": {}, \"aiUse\": { \"trigger\": \"turn\", \"when\": 3 }")), "unknown aiUse key");
            LoaderRejects("{ \"rev\": \"1\", \"generals\": [] }", "rev must be a number");
            LoaderRejects("{ \"generals\": [] }", "rev is required");
            LoaderRejects("[", "bad json");
            LoaderRejects("{ \"rev\": 1, \"generals\": [ 5 ] }", "general must be an object");
        }

        [Test]
        public void G11_BattleLoader_ReadsTheNewOptionalFields()
        {
            var cannae = TestBattles.Cannae();
            Assert.AreEqual("hannibal", cannae.Sides[0].General);
            Assert.IsNull(cannae.Sides[1].General);
            Assert.AreEqual(-1, cannae.Sides[0].AiDamagePercentWithGeneral);
            Assert.AreEqual("suleiman", Load("mohacs").Sides[0].General);
            Assert.IsNull(Load("leuctra").Sides[0].General);
        }

        // ---------------- G12: the AI general ----------------

        [Test]
        public void G12_Fnv1a32_MatchesPublishedVectors_SoItIsTheSameInEveryProcess()
        {
            Assert.AreEqual(0x811C9DC5u, GeneralPicker.Fnv1a32(""));
            Assert.AreEqual(0xE40C292Cu, GeneralPicker.Fnv1a32("a"));
            Assert.AreEqual(0xBF9CF968u, GeneralPicker.Fnv1a32("foobar"));
        }

        [Test]
        public void G12_Picker_GivesFixedAnswers()
        {
            var cat = Shipped();
            // Hard-coded: another process, platform or run gives the same picks.
            Assert.AreEqual("wellington", GeneralPicker.PickAi(TestBattles.Cannae(), 1, cat.Find("hannibal"), cat).Id);
            Assert.AreEqual("hannibal", GeneralPicker.PickAi(TestBattles.Cannae(), 0, cat.Find("suleiman"), cat).Id, "rule 1: the battle names Hannibal for side 0");
            Assert.AreEqual("suleiman", GeneralPicker.PickAi(Load("mohacs"), 0, cat.Find("hannibal"), cat).Id, "rule 1: Suleiman at Mohacs");
            for (int i = 0; i < 5; i++)
                Assert.AreEqual("wellington", GeneralPicker.PickAi(TestBattles.Cannae(), 1, cat.Find("hannibal"), cat).Id);
        }

        [Test]
        public void G12_Picker_ExcludesThePlayersPick_AndTheOppositeSidesHome()
        {
            var cat = Shipped();
            var ai = GeneralPicker.PickAi(TestBattles.Cannae(), 0, cat.Find("hannibal"), cat);
            Assert.AreNotEqual("hannibal", ai.Id, "never the player's pick, even when the battle names him for the AI side");
            // A synthetic Waterloo: Wellington's home is side 1, so he is never the side-0 AI general; era-matching prefers him on side 1.
            var waterloo = TestBattles.Field();
            waterloo.Id = "waterloo";
            waterloo.Era = "napoleonic";
            // Re-pinned when Napoleon and Kutuzov joined the roster: Wellington is excluded (his home is the opposite side), so the
            // napoleonic pool is now [kutuzov, napoleon] instead of empty (which used to fall back to the whole roster and give Suleiman).
            // The synthetic battle names nobody, so the hash chooses; the real Waterloo names Napoleon (see G12_Picker_OffersNapoleonAndKutuzov).
            Assert.AreEqual("napoleon", GeneralPicker.PickAi(waterloo, 0, cat.Find("hannibal"), cat).Id);
            // Re-pinned with Napoleon and Kutuzov in the roster: the napoleonic pool for side 1 is [kutuzov, wellington] (Napoleon's home is
            // side 0, so he is excluded) and the hash picks Kutuzov. The real Waterloo names Wellington for side 1, so rule 1 still gives him there.
            Assert.AreEqual("kutuzov", GeneralPicker.PickAi(waterloo, 1, cat.Find("hannibal"), cat).Id, "same era as the battle, by hash");
            Assert.AreEqual("wellington", GeneralPicker.PickAi(Load("waterloo"), 1, cat.Find("hannibal"), cat).Id, "rule 1 at the real Waterloo");
            var lone = IdentityCatalog();
            Assert.IsNull(GeneralPicker.PickAi(TestBattles.Field(), 1, lone.Generals[0], lone), "nobody left: null, no crash");
        }

        [Test]
        public void G12_Picker_OffersNapoleonAndKutuzov_AtAusterlitzAndWaterloo()
        {
            var cat = Shipped();
            var napoleon = cat.Find("napoleon"); var kutuzov = cat.Find("kutuzov"); var wellington = cat.Find("wellington");
            var austerlitz = Load("austerlitz"); var waterloo = Load("waterloo");
            Assert.AreEqual("napoleon", austerlitz.Sides[0].General);
            Assert.AreEqual("napoleon", waterloo.Sides[0].General);
            Assert.IsNull(austerlitz.Sides[1].General, "Kutuzov's command at Austerlitz is [DEBATED]: no home battle until the owner signs it off");

            // The player may pick either of them in either battle on either side, and the AI answers with a different general.
            foreach (var b in new[] { austerlitz, waterloo })
                foreach (var pick in new[] { napoleon, kutuzov })
                    for (int side = 0; side < 2; side++)
                    {
                        var s = BattleSession.Start(b, side, Difficulty.Normal, 1, pick, cat);
                        Assert.AreEqual(pick, s.PlayerGeneral);
                        Assert.AreNotEqual(pick.Id, s.AiGeneral.Id, b.Id + " " + pick.Id + " " + side);
                    }

            // The AI side named in the battle file takes the named general; against a player who picked him, the pool answers.
            Assert.AreEqual("napoleon", GeneralPicker.PickAi(waterloo, 0, kutuzov, cat).Id);
            Assert.AreEqual("wellington", GeneralPicker.PickAi(waterloo, 1, napoleon, cat).Id);
            Assert.AreEqual("napoleon", GeneralPicker.PickAi(austerlitz, 0, kutuzov, cat).Id);
            // Player is Napoleon (home: side 0): the Russian-side AI never gets him, and the same-era pool is Kutuzov and Wellington.
            string[] russian = { "kutuzov", "wellington" };
            Assert.Contains(GeneralPicker.PickAi(austerlitz, 1, napoleon, cat).Id, russian);
            // Napoleon is never the AI's general on the side opposite his home (the Russian side, the Allied side).
            Assert.AreNotEqual("napoleon", GeneralPicker.PickAi(austerlitz, 1, wellington, cat).Id);
            Assert.AreNotEqual("napoleon", GeneralPicker.PickAi(waterloo, 1, kutuzov, cat).Id);
        }

        [Test]
        public void G12_Rule0_TheAiHasNoGeneralUnlessThePlayerPicked()
        {
            var classic = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 1);
            Assert.IsNull(classic.AiGeneral);
            Assert.IsNull(classic.State.Gen);
            var cat = Shipped();
            var s = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 1, cat.Find("hannibal"), cat);
            Assert.AreEqual(s.AiGeneral, s.State.Gen.Leader[1]);
            Assert.AreEqual(s.PlayerGeneral, s.State.Gen.Leader[0]);
            var asRome = BattleSession.Start(TestBattles.Cannae(), 1, Difficulty.Normal, 1, cat.Find("wellington"), cat);
            Assert.AreEqual("hannibal", asRome.AiGeneral.Id);
            Assert.AreEqual(asRome.AiGeneral, asRome.State.Gen.Leader[0]);
        }

        [Test]
        public void G12_TheAiUsesItsAbility_Deterministically()
        {
            var cat = Shipped();
            string Run()
            {
                var s = BattleSession.Start(TestBattles.Cannae(), 1, Difficulty.Normal, 31, cat.Find("wellington"), cat);
                s.BeginBattle();
                for (int i = 0; i < 50 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
                Assert.IsTrue(s.State.AbilityUsed[0], "the AI's Hannibal used his ability once");
                Assert.IsFalse(s.State.AbilityUsed[1], "the player never chose one");
                return s.State.Fingerprint();
            }
            Assert.AreEqual(Run(), Run());
        }

        // ---------------- G13: aiDamagePercentWithGeneral ----------------

        [Test]
        public void G13_AiDamagePercentWithGeneral_ReplacesTheClassicPercent_OnlyForAnAiSideWithAGeneral()
        {
            var cat = IdentityCatalog();
            int Dealt(int withGeneral, bool general, string striker)
            {
                var s = TwoUnitState(general ? cat : null, 1, def =>
                {
                    def.Sides[1].AiDamagePercent = 120;
                    def.Sides[1].AiDamagePercentWithGeneral = withGeneral;
                });
                return striker == "b" ? Losses(s, "b", "a") : Losses(s, "a", "b");
            }
            int classic120 = Dealt(-1, false, "b");
            int absent = Dealt(-1, true, "b");
            int at100 = Dealt(100, true, "b");
            int at110 = Dealt(110, true, "b");
            Assert.AreEqual(classic120, absent, "absent: aiDamagePercent still applies");
            Assert.AreEqual(classic120, Dealt(100, false, "b"), "no general on the AI side: the override is ignored");
            Assert.Less(at100, at110);
            Assert.Less(at110, absent);
            Assert.AreEqual(classic120 * 100 / 120, at100, 2, "100 instead of 120");
            Assert.AreEqual(Dealt(-1, true, "a"), Dealt(100, true, "a"), "the player's side is never scaled by it");
        }

        [Test]
        public void G13_TheAiEstimate_SeesGeneralBonuses()
        {
            var cat = Cat("tester", "{ \"dealt\": { \"cavalry\": 108 } }", NoAbility);
            var classic = TwoUnitState(null, 0);
            var with = TwoUnitState(cat, 0);
            var c = classic.Find("a"); var u = with.Find("a");
            int a = Combat.EstimateExchange(classic, c, c.Position, classic.Find("b"), false, out _);
            int b = Combat.EstimateExchange(with, u, u.Position, with.Find("b"), false, out _);
            Assert.Greater(b, a);
        }

        // ---------------- the three free generals do what the doc says ----------------

        [Test]
        public void TheFreeGenerals_AbilitiesWork()
        {
            var cat = Shipped();
            var noOrders = new Dictionary<string, Order>();
            var log = new List<BattleEvent>();

            // Hannibal: flank and rear attacks +20 this turn, then it wears off.
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitRules.CavalryProfile, 4, 6, 0);
            TestBattles.Unit(def, "b", 1, UnitRules.InfantryProfile, 4, 5, 3);
            var s = new BattleState(def, 0, Difficulty.Normal, 1, BattleGenerals.Build(def, cat.Find("hannibal"), null));
            int flank = Losses(s, "a", "b", AttackPosition.Flank);
            s.Pending[0] = new PendingAbility();
            AbilityRules.FireAll(s, noOrders, log);
            Assert.Greater(Losses(s, "a", "b", AttackPosition.Flank), flank);
            AbilityRules.EndTurn(s);
            Assert.AreEqual(flank, Losses(s, "a", "b", AttackPosition.Flank));

            // Suleiman: only Firearm formations may be chosen; the other formation is not helped.
            var def2 = TestBattles.Field();
            TestBattles.Unit(def2, "m", 0, UnitRules.Musketeers, 4, 6, 0);
            TestBattles.Unit(def2, "i", 0, UnitRules.InfantryProfile, 5, 6, 0);
            TestBattles.Unit(def2, "e", 1, UnitRules.InfantryProfile, 4, 5, 3);
            var s2 = new BattleState(def2, 0, Difficulty.Normal, 1, BattleGenerals.Build(def2, cat.Find("suleiman"), null));
            Assert.IsFalse(AbilityRules.CanUse(s2, 0, "i", out _));
            Assert.IsFalse(AbilityRules.CanUse(s2, 0, "e", out _));
            Assert.IsFalse(AbilityRules.CanUse(s2, 0, null, out _));
            Assert.IsTrue(AbilityRules.CanUse(s2, 0, "m", out _));
            int before = Losses(s2, "m", "e"), infantryBefore = Losses(s2, "i", "e");
            s2.Pending[0] = new PendingAbility { TargetId = "m" };
            AbilityRules.FireAll(s2, noOrders, log);
            Assert.Greater(Losses(s2, "m", "e"), before);
            Assert.AreEqual(infantryBefore, Losses(s2, "i", "e"));

            // Wellington: one formation takes -20% this turn.
            var def3 = TestBattles.Field();
            TestBattles.Unit(def3, "w", 0, UnitRules.InfantryProfile, 4, 6, 0);
            TestBattles.Unit(def3, "v", 0, UnitRules.InfantryProfile, 6, 6, 0);
            TestBattles.Unit(def3, "e", 1, UnitRules.InfantryProfile, 4, 5, 3);
            var s3 = new BattleState(def3, 0, Difficulty.Normal, 1, BattleGenerals.Build(def3, cat.Find("wellington"), null));
            int takenW = Losses(s3, "e", "w"), takenV = Losses(s3, "e", "v");
            s3.Pending[0] = new PendingAbility { TargetId = "w" };
            AbilityRules.FireAll(s3, noOrders, log);
            Assert.Less(Losses(s3, "e", "w"), takenW);
            Assert.AreEqual(takenV, Losses(s3, "e", "v"));
        }

        [Test]
        public void TheBattles_PlayOutWithEachFreeGeneral_OnBothSides()
        {
            var cat = Shipped();
            foreach (var id in AllBattles)
                foreach (var g in cat.Generals)
                    for (int side = 0; side < 2; side++)
                    {
                        var s = Play(Load(id), side, 2, "ai", g, cat);
                        Assert.AreEqual(BattlePhase.Ended, s.Phase, id + " " + g.Id + " " + side);
                        Assert.IsNotNull(s.AiGeneral);
                        Assert.AreNotEqual(g.Id, s.AiGeneral.Id);
                    }
        }
    }
}
