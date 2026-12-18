using System.Linq;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Scoring;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    public class ScoringTests
    {
        [Test]
        public void CasualtyRatingAnchors()
        {
            Assert.AreEqual(1000, Scorer.CasualtyRating(0, 300));
            Assert.AreEqual(500, Scorer.CasualtyRating(300, 300));
            Assert.AreEqual(0, Scorer.CasualtyRating(600, 300));
            Assert.AreEqual(0, Scorer.CasualtyRating(900, 300));
        }

        [Test]
        public void CannaeBenchmarksMatchHandCalculation()
        {
            var def = TestBattles.Cannae();
            // Carthage: objective 35.0 + casualties 10.0 + tempo 3.7 + survival 9.3 + flair 20.0 = 78.0
            Assert.AreEqual(78, Scorer.Benchmark(def, 0));
            // Rome: objective 14.5 + casualties 12.5 + tempo 0 + survival 13.5 + flair 0 = 40.5, rounds to 41
            Assert.AreEqual(41, Scorer.Benchmark(def, 1));
        }

        [Test]
        public void ScoreIsDeterministicAndBounded()
        {
            var def = TestBattles.Cannae();
            var perfect = new OutcomeStats { LossPermille = 0, ObjectivePermille = 1000, CompletedTurn = 1, SavedPermille = 1000, TurnsSurvived = 12, FlairPoints = 999, Won = true };
            Assert.AreEqual(100, Scorer.Score(def.Sides[0], perfect, def.MaxTurns).Total);
            var nothing = new OutcomeStats { LossPermille = 1000 };
            Assert.AreEqual(0, Scorer.Score(def.Sides[0], nothing, def.MaxTurns).Total);
            Assert.AreEqual(Scorer.Score(def.Sides[1], perfect, 12).Total, Scorer.Score(def.Sides[1], perfect, 12).Total);
        }

        [Test]
        public void Verdicts()
        {
            var def = TestBattles.Cannae();
            var carthage = def.Sides[0];
            var rome = def.Sides[1];
            Assert.AreEqual(Verdict.RewroteHistory, Scorer.Judge(rome, won: true, score: 30, benchmark: 41));
            Assert.AreEqual(Verdict.BeatHistory, Scorer.Judge(rome, won: false, score: 60, benchmark: 41));
            Assert.AreEqual(Verdict.MatchedHistory, Scorer.Judge(rome, won: false, score: 44, benchmark: 41));
            Assert.AreEqual(Verdict.WorseThanHistory, Scorer.Judge(rome, won: false, score: 20, benchmark: 41));
            Assert.AreEqual(Verdict.WorseThanHistory, Scorer.Judge(carthage, won: false, score: 90, benchmark: 78));
            Assert.AreEqual(Verdict.BeatHistory, Scorer.Judge(carthage, won: true, score: 90, benchmark: 78));
        }

        [Test]
        public void CareerKeepsBestScoresAndRanks()
        {
            var c = new CareerRecord();
            Assert.AreEqual("Captain", c.RankName);
            Assert.IsTrue(c.Record("cannae", 0, 60));
            Assert.IsFalse(c.Record("cannae", 0, 50));
            Assert.IsTrue(c.Record("cannae", 1, 45));
            Assert.AreEqual(105, c.TotalBest);
            Assert.AreEqual("Major", c.RankName);
            var copy = CareerRecord.FromJson(c.ToJson());
            Assert.AreEqual(60, copy.Best("cannae", 0));
            Assert.AreEqual(105, copy.TotalBest);
        }
    }

    public class ValidatorTests
    {
        [Test]
        public void CannaeIsValid()
        {
            var errors = BattleValidator.Validate(TestBattles.Cannae());
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void WeightsMustSumTo100()
        {
            var def = TestBattles.Cannae();
            def.Sides[1].Weights.Flair += 5;
            Assert.IsTrue(BattleValidator.Validate(def).Any(e => e.Contains("sum to 105")));
        }

        [Test]
        public void UnitsMustStartInTheirZone()
        {
            var def = TestBattles.Cannae();
            def.Units.First(u => u.Id == "r_leg1").Position = Hex.FromOffset(3, 8);
            Assert.IsTrue(BattleValidator.Validate(def).Any(e => e.Contains("r_leg1") && e.Contains("deployment zone")));
        }

        [Test]
        public void StructuralErrorsNameTheField()
        {
            string json = TestBattles.ReadBattleJson("cannae").Replace("\"facing\": \"S\"", "\"facing\": \"Up\"");
            var ex = Assert.Throws<BattleDataException>(() => BattleLoader.FromJson(json));
            StringAssert.Contains("facing", ex.Message);
        }
    }

    public class CatalogTests
    {
        [Test]
        public void EveryCatalogBattleLoadsAndIsValid()
        {
            var catalog = BattleCatalog.FromJson(TestBattles.ReadBattleJson("index"));
            Assert.IsNotEmpty(catalog);
            Assert.AreEqual("free", catalog[0].Pack, "the first battle is free");
            foreach (var entry in catalog)
            {
                var def = BattleLoader.FromJson(TestBattles.ReadBattleJson(entry.Id));
                Assert.AreEqual(entry.Id, def.Id, "file name and id agree");
                var errors = BattleValidator.Validate(def);
                Assert.IsEmpty(errors, entry.Id + ": " + string.Join("; ", errors));
            }
        }

        [Test]
        public void EveryBattleFileIsInTheCatalog()
        {
            var ids = BattleCatalog.FromJson(TestBattles.ReadBattleJson("index"), true).Select(e => e.Id).ToList();
            string dir = System.IO.Directory.Exists(System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "Battles"))
                ? System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "Battles")
                : System.IO.Path.Combine("Assets", "Game", "Resources", "Battles");
            foreach (var file in System.IO.Directory.GetFiles(dir, "*.json"))
            {
                string id = System.IO.Path.GetFileNameWithoutExtension(file);
                if (id != "index") Assert.Contains(id, ids, "battle file '" + id + "' is not listed in index.json");
            }
        }

        [Test]
        public void BadCatalogsAreRejected()
        {
            Assert.Throws<BattleDataException>(() => BattleCatalog.FromJson("{}"));
            Assert.Throws<BattleDataException>(() => BattleCatalog.FromJson("{\"battles\":[{\"id\":\"a\"},{\"id\":\"a\"}]}"));
        }
    }

    public class SessionTests
    {
        static BattleSession PlayAiVsAi(BattleDefinition def, int playerSide, ulong seed, int maxTurns = 99)
        {
            var session = BattleSession.Start(def, playerSide, Difficulty.Normal, seed);
            session.BeginBattle();
            for (int t = 0; t < maxTurns && session.Phase == BattlePhase.Command; t++)
            {
                session.AutoOrderPlayer();
                session.EndTurn();
            }
            return session;
        }

        [Test]
        public void SameSeedSameOrdersSameResult()
        {
            var def = TestBattles.Cannae();
            var a = PlayAiVsAi(def, 0, 12345);
            var b = PlayAiVsAi(def, 0, 12345);
            Assert.AreEqual(a.State.Fingerprint(), b.State.Fingerprint());
            Assert.AreEqual(a.GetResult().Score.Total, b.GetResult().Score.Total);
        }

        [Test]
        public void DifferentSeedsGiveDifferentBattles()
        {
            var def = TestBattles.Cannae();
            var prints = Enumerable.Range(1, 5).Select(i => PlayAiVsAi(def, 0, (ulong)i).State.Fingerprint()).Distinct().Count();
            Assert.Greater(prints, 1);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void CannaePlaysToAResultFromEitherSide(int side)
        {
            var def = TestBattles.Cannae();
            var s = PlayAiVsAi(def, side, 7);
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            var r = s.GetResult();
            Assert.That(r.TurnsPlayed, Is.InRange(1, def.MaxTurns));
            Assert.That(r.Score.Total, Is.InRange(0, 100));
            Assert.AreEqual(5, r.Score.Categories.Count);
        }

        [Test]
        public void SaveAndResumeRebuildsTheExactState()
        {
            var def = TestBattles.Cannae();
            var original = BattleSession.Start(def, 1, Difficulty.Cadet, 99);
            Assert.IsTrue(original.TryDeploy("r_cav", Hex.FromOffset(2, 1), out _));
            original.SetFacing("r_cav", HexDir.SE);
            original.BeginBattle();
            for (int t = 0; t < 3; t++) { original.AutoOrderPlayer(); original.EndTurn(); }

            string json = original.ToSave().ToJson();
            var resumed = BattleSession.FromSave(def, SaveData.FromJson(json));
            Assert.AreEqual(original.State.Fingerprint(), resumed.State.Fingerprint());

            while (original.Phase == BattlePhase.Command)
            {
                original.AutoOrderPlayer(); original.EndTurn();
                resumed.AutoOrderPlayer(); resumed.EndTurn();
            }
            Assert.AreEqual(BattlePhase.Ended, resumed.Phase);
            Assert.AreEqual(original.State.Fingerprint(), resumed.State.Fingerprint());
            Assert.AreEqual(original.GetResult().Score.Total, resumed.GetResult().Score.Total);
        }

        [Test]
        public void DeploymentIsLimitedToTheZone()
        {
            var def = TestBattles.Cannae();
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 1);
            Assert.IsFalse(s.TryDeploy("c_numid", Hex.FromOffset(10, 2), out var err));
            StringAssert.Contains("zone", err);
            Assert.IsFalse(s.TryDeploy("r_cav", Hex.FromOffset(1, 8), out _), "cannot move enemy formations");
            // Swapping two of your own formations works.
            Assert.IsTrue(s.TryDeploy("c_hcav", Hex.FromOffset(10, 7), out _));
            Assert.AreEqual(Hex.FromOffset(1, 7), s.State.Find("c_numid").Position);
        }

        [Test]
        public void OrdersAreValidated()
        {
            var def = TestBattles.Cannae();
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 1);
            s.BeginBattle();
            Assert.IsFalse(s.TryIssueOrder(Order.Attack("c_hcav", "c_numid"), out _), "cannot attack a friend");
            Assert.IsFalse(s.TryIssueOrder(Order.Hold("r_cav"), out _), "cannot order the enemy");
            Assert.IsTrue(s.TryIssueOrder(Order.Charge("c_hcav", "r_cav"), out _));
            Assert.AreEqual(OrderType.Charge, s.PendingOrder("c_hcav").Type);
        }

        [Test]
        public void ScriptedEventsFireAtTurnStart()
        {
            var def = TestBattles.Cannae();
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 1);
            s.BeginBattle();
            Assert.IsTrue(s.TurnStartEvents.Any(e => e.Text.Contains("Volturnus")));
            Assert.AreEqual(70, s.State.Find("r_cav").Morale, "the wind costs Rome 5 morale");
        }
    }
}
