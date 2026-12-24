using System.Collections.Generic;
using System.Linq;
using BattleGame.Core.Data;
using BattleGame.Core.Json;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Unit-turn Stage 3: the AI's use of Wait and Defend, the two unit-turn battle variants, and keeping their results off the Classic boards.</summary>
    public class UnitTurnAiTests
    {
        static readonly string[] Variants = { "vienna_unit", "waterloo_unit", "carrhae_unit" };

        static BattleDefinition Load(string id) => BattleLoader.FromJson(TestBattles.ReadBattleJson(id));

        static List<CatalogEntry> FullCatalog() => BattleCatalog.FromJson(TestBattles.ReadBattleJson("index"), true);

        // ---------------- catalog and files ----------------

        [Test]
        public void Catalog_HidesUnitTurnVariantsUnlessAsked_AndLinksThemToTheirClassicBattle()
        {
            var plain = BattleCatalog.FromJson(TestBattles.ReadBattleJson("index"));
            Assert.IsFalse(plain.Any(e => e.IsUnitTurn), "a screen that cannot play unit turns never sees them");
            var full = FullCatalog();
            foreach (var id in Variants)
            {
                var e = full.Single(x => x.Id == id);
                Assert.IsTrue(e.IsUnitTurn, id);
                var baseEntry = full.Single(x => x.Id == e.BaseId);
                Assert.IsFalse(baseEntry.IsUnitTurn, "the base is a Classic battle");
                Assert.AreEqual(baseEntry.Pack, e.Pack, id);
                Assert.AreEqual(baseEntry.Era, e.Era, id);
                Assert.AreEqual(TurnModes.UnitTurn, Load(id).TurnMode, id);
                Assert.AreEqual(id, Load(id).Id);
                Assert.IsEmpty(BattleValidator.Validate(Load(id)), id);
            }
            Assert.Throws<BattleDataException>(() => BattleCatalog.FromJson("{\"battles\":[{\"id\":\"a\",\"mode\":\"turns\"}]}"));
            Assert.Throws<BattleDataException>(() => BattleCatalog.FromJson("{\"battles\":[{\"id\":\"a\",\"base\":\"b\"}]}"));
        }

        /// <summary>Only scenario levers differ: no army size, position, map, objective or text.</summary>
        [Test]
        public void Variants_DifferFromTheirBattleOnlyInScenarioLevers()
        {
            var allowed = new HashSet<string> { "id", "turnMode", "aiDamagePercent", "difficultyTag", "quality", "aiScript" };
            foreach (var v in Variants.Concat(new[] { "zama_unit" }))
            {
                string baseId = v.Substring(0, v.Length - "_unit".Length);
                var diffs = new List<string>();
                Compare(MiniJson.Parse(TestBattles.ReadBattleJson(baseId)), MiniJson.Parse(TestBattles.ReadBattleJson(v)), "", diffs);
                foreach (var d in diffs)
                {
                    string key = d.Split('/').Last();
                    Assert.IsTrue(allowed.Contains(key), v + ": " + d + " is not a scenario lever");
                }
                Assert.IsTrue(diffs.Contains("/turnMode"), v);
            }
        }

        static void Compare(object a, object b, string path, List<string> diffs)
        {
            if (a is Dictionary<string, object> da && b is Dictionary<string, object> db)
            {
                foreach (var k in da.Keys.Union(db.Keys))
                {
                    da.TryGetValue(k, out var x); db.TryGetValue(k, out var y);
                    if (k == "aiScript") { if (!Same(x, y)) diffs.Add(path + "/aiScript"); continue; }
                    Compare(x, y, path + "/" + k, diffs);
                }
            }
            else if (a is List<object> la && b is List<object> lb)
            {
                if (la.Count != lb.Count) { diffs.Add(path + "[count]"); return; }
                for (int i = 0; i < la.Count; i++) Compare(la[i], lb[i], path, diffs);
            }
            else if (!Same(a, b)) diffs.Add(path);
        }

        static bool Same(object a, object b) => MiniJson.Write(new Dictionary<string, object> { { "v", a } }) == MiniJson.Write(new Dictionary<string, object> { { "v", b } });

        // ---------------- AI behaviour ----------------

        [Test]
        public void Ai_PlaysTheVariantsToTheEnd_AndUsesBothStances()
        {
            int waits = 0, defends = 0;
            foreach (var id in Variants)
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    var s = BattleSession.Start(Load(id), 0, Difficulty.Normal, seed);
                    s.BeginBattle();
                    while (s.Phase == BattlePhase.Command)
                    {
                        s.AutoPlayRound();
                        waits += s.RoundReports.Count(r => r.Order.Stance == OrderStance.Wait);
                        defends += s.RoundReports.Count(r => r.Order.Stance == OrderStance.Defend);
                    }
                    Assert.AreEqual(BattlePhase.Ended, s.Phase, id);
                }
            Assert.Greater(waits, 0, "the AI uses Wait now and then");
            Assert.Greater(defends, 0, "the AI uses Defend now and then");
        }

        [Test]
        public void Ai_UsesStancesModestly_AndNeverWaitsTwiceInARound()
        {
            foreach (var id in Variants)
            {
                var s = BattleSession.Start(Load(id), 0, Difficulty.Normal, 2);
                s.BeginBattle();
                int activations = 0, waits = 0;
                while (s.Phase == BattlePhase.Command)
                {
                    s.AutoPlayRound();
                    activations += s.RoundReports.Count;
                    foreach (var side in new[] { 0, 1 })
                    {
                        int w = s.RoundReports.Count(r => r.Order.Stance == OrderStance.Wait && s.State.Find(r.UnitId).Side == side);
                        Assert.LessOrEqual(w, 1, id + ": at most one waiting formation per side per round");
                        waits += w;
                    }
                }
                Assert.Less(waits * 20, activations, id + ": Wait is rare");
            }
        }

        [Test]
        public void Ai_AClassicBattleNeverGetsAStance()
        {
            foreach (var id in new[] { "vienna", "waterloo" })
            {
                var s = BattleSession.Start(Load(id), 0, Difficulty.Normal, 1);
                s.BeginBattle();
                for (int guard = 0; guard < 12 && s.Phase == BattlePhase.Command; guard++)
                {
                    foreach (var u in s.State.Units)
                        if (u.OnField) Assert.AreEqual(OrderStance.None, BattleGame.Core.AI.EnemyAI.DecideOne(s.State, u).Stance, id);
                    s.AutoOrderPlayer();
                    s.EndTurn();
                }
            }
        }

        // ---------------- boards ----------------

        [Test]
        public void Variant_SavesAndReplays_ButHasNoOnlineBoard()
        {
            var s = BattleSession.Start(Load("vienna_unit"), 0, Difficulty.Normal, 4);
            s.BeginBattle();
            while (s.Phase == BattlePhase.Command) s.AutoPlayRound();
            var save = s.ToSave();
            Assert.AreEqual(TurnModes.UnitTurn, save.TurnMode);
            var v = ReplayVerifier.Verify(Load("vienna_unit"), save);
            Assert.IsTrue(v.Valid, v.Reason);
            var r = s.GetResult();
            Assert.AreEqual(r.Score.Total, v.Score);
            var claim = new ScoreSubmission { Board = new BoardKey("vienna_unit", 0), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed, TurnMode = TurnModes.UnitTurn };
            Assert.IsFalse(ReplayVerifier.Matches(Load("vienna_unit"), save, claim, out var reason));
            StringAssert.Contains("no online board", reason);
            // Claimed for the Classic battle's board it is refused too: the save belongs to another battle.
            var classicClaim = new ScoreSubmission { Board = new BoardKey("vienna", 0), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
            Assert.IsFalse(ReplayVerifier.Matches(Load("vienna"), save, classicClaim, out _), "a unit-turn save never verifies on the Classic battle");
        }

        [Test]
        public void ScoreSubmission_UnitTurnResultsStayOnTheDevice()
        {
            var local = new LocalScoreBoard();
            var service = new OnlineService(local);
            var remote = new CountingRemote();
            service.SetRemote(remote);

            // A Classic result is delivered as before.
            var classic = new ScoreSubmission { Board = new BoardKey("vienna", 0), Score = 60, Turns = 8, Seed = 1 };
            Assert.IsTrue(classic.CanPostOnline(out _));
            service.Report(classic);
            Assert.AreEqual(1, remote.Submitted.Count);

            // A unit-turn result is kept locally, never queued and never sent, whichever board the caller names (a mapping of the variant to its base card included).
            foreach (var board in new[] { new BoardKey("vienna_unit", 0), new BoardKey("vienna", 0) })
            {
                var unit = new ScoreSubmission { Board = board, Score = 99, Turns = 5, Seed = 2, TurnMode = TurnModes.UnitTurn };
                Assert.IsFalse(unit.CanPostOnline(out var why));
                StringAssert.Contains("no online board", why);
                service.Report(unit);
            }
            Assert.AreEqual(1, remote.Submitted.Count, "nothing unit-turn reached the shared boards");
            Assert.AreEqual(0, local.Pending.Count);
            // The Classic personal best is still the Classic result: a unit-turn 99 named on the Classic board was dropped, not recorded.
            Assert.IsTrue(local.TryBest(new BoardKey("vienna", 0), out var best));
            Assert.AreEqual(ScoreSubmission.ToRankValue(60, 8), best);
            // On its own board the variant keeps a personal best (device only).
            Assert.IsTrue(local.TryBest(new BoardKey("vienna_unit", 0), out var unitBest));
            Assert.AreEqual(ScoreSubmission.ToRankValue(99, 5), unitBest);
        }

        sealed class CountingRemote : IScoreService
        {
            public readonly List<ScoreSubmission> Submitted = new List<ScoreSubmission>();
            public bool IsOnline => true;
            public void Submit(ScoreSubmission s, System.Action<bool> done) { Submitted.Add(s); done?.Invoke(true); }
            public void Fetch(BoardKey board, int limit, System.Action<List<BoardRow>, string> done) { done?.Invoke(new List<BoardRow>(), null); }
        }
    }
}
