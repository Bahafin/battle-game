using System;
using System.IO;
using BattleGame.Core.Generals;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Generals online (docs/design/generals.md section 8): G7 verifier rejections and board ids, G14 pending queue.</summary>
    public class OnlineGeneralsTests
    {
        static GeneralCatalog Shipped()
        {
            foreach (var p in new[]
            {
                Path.Combine(TestContext.CurrentContext.TestDirectory, "Generals", "generals.json"),
                Path.Combine("Assets", "Game", "Resources", "Generals", "generals.json"),
            })
                if (File.Exists(p)) return GeneralLoader.FromJson(File.ReadAllText(p));
            Assert.Fail("generals.json not found");
            return null;
        }

        /// <summary>Plays a Cannae game as Hannibal with the ability fired on the given turn (0 = never).</summary>
        static BattleSession PlayAs(GeneralCatalog cat, string id, int abilityTurn, ulong seed = 31)
        {
            var s = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, seed, cat.Find(id), cat);
            s.BeginBattle();
            for (int i = 0; i < 50 && s.Phase == BattlePhase.Command; i++)
            {
                s.AutoOrderPlayer();
                if (s.State.Turn == abilityTurn) Assert.IsTrue(s.TryUseAbility(null, out var err), err);
                s.EndTurn();
            }
            return s;
        }

        static ScoreSubmission ClaimOf(BattleSession s)
        {
            var r = s.GetResult();
            return new ScoreSubmission
            {
                Board = new BoardKey("cannae", r.PlayerSide, s.PlayerGeneral != null ? BoardClass.Commanders : BoardClass.Classic),
                Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed,
                GeneralId = s.PlayerGeneral?.Id, AiGeneralId = s.AiGeneral?.Id,
            };
        }

        static SaveData Through(BattleSession s) => SaveData.FromJson(s.ToSave().ToJson());

        [Test]
        public void G7_BoardIds()
        {
            Assert.AreEqual("cannae_s0", new BoardKey("cannae", 0).Id);
            Assert.AreEqual("cannae_s1_cmd", new BoardKey("cannae", 1, BoardClass.Commanders).Id);
            Assert.AreNotEqual(new BoardKey("cannae", 0), new BoardKey("cannae", 0, BoardClass.Commanders));
            Assert.AreEqual(BoardClass.Classic, OnlineService.BoardFor("cannae", 0, null).Class);
            Assert.AreEqual("cannae_s0_cmd", OnlineService.BoardFor("cannae", 0, "hannibal").Id);
        }

        [Test]
        public void G7_HonestCommandersGame_Verifies()
        {
            var cat = Shipped();
            var s = PlayAs(cat, "hannibal", 3);
            Assert.IsTrue(s.AbilityUsed);
            Assert.IsTrue(ReplayVerifier.Matches(TestBattles.Cannae(), Through(s), ClaimOf(s), out var why, cat), why);
        }

        [Test]
        public void G7_Rejections()
        {
            var cat = Shipped();
            var def = TestBattles.Cannae();
            var s = PlayAs(cat, "hannibal", 3);
            var claim = ClaimOf(s);

            Assert.IsFalse(ReplayVerifier.Verify(def, Through(s)).Valid, "a general save without the roster");

            var save = Through(s); save.General = "nobody";
            StringAssert.Contains("Unknown general", ReplayVerifier.Verify(def, save, cat).Reason);

            save = Through(s); save.GeneralsRev = 99;
            StringAssert.Contains("revision", ReplayVerifier.Verify(def, save, cat).Reason);

            save = Through(s); save.AiGeneral = "hannibal";
            StringAssert.Contains("AI general", ReplayVerifier.Verify(def, save, cat).Reason);

            save = Through(s); save.Ability.Turn = 99;
            StringAssert.Contains("not a turn", ReplayVerifier.Verify(def, save, cat).Reason);

            save = Through(s); save.Ability.UnitId = "c_hcav";
            StringAssert.Contains("Illegal ability", ReplayVerifier.Verify(def, save, cat).Reason);

            // The ability fired on a turn after the battle had already ended.
            save = Through(s); save.Ability.Turn = s.GetResult().TurnsPlayed + 1;
            Assert.IsFalse(ReplayVerifier.Verify(def, save, cat).Valid);

            // A Commanders claim must match the replay's board class and generals.
            var c = ClaimOf(s); c.Board = new BoardKey("cannae", 0);
            StringAssert.Contains("Classic", Why(def, Through(s), c, cat));
            c = ClaimOf(s); c.GeneralId = "suleiman";
            StringAssert.Contains("general", Why(def, Through(s), c, cat));
            c = ClaimOf(s); c.AiGeneralId = null;
            StringAssert.Contains("AI general", Why(def, Through(s), c, cat));

            // The week must match the one the verifier expects.
            c = ClaimOf(s); c.WeekId = 5;
            StringAssert.Contains("week", Why(def, Through(s), c, cat));
            Assert.IsTrue(ReplayVerifier.Matches(def, Through(s), c, out var wk, cat, 5), wk);

            // A Classic game cannot be filed on the Commanders board, nor a Classic save carry general fields.
            var classic = BattleSession.Start(def, 0, Difficulty.Normal, 5); classic.BeginBattle();
            for (int i = 0; i < 50 && classic.Phase == BattlePhase.Command; i++) { classic.AutoOrderPlayer(); classic.EndTurn(); }
            var cc = ClaimOf(classic);
            Assert.IsTrue(ReplayVerifier.Matches(def, Through(classic), cc, out var why), why);
            cc.Board = new BoardKey("cannae", 0, BoardClass.Commanders);
            StringAssert.Contains("needs a general", Why(def, Through(classic), cc, cat));
            var cs = Through(classic); cs.AiGeneral = "suleiman";
            Assert.IsFalse(ReplayVerifier.Verify(def, cs, cat).Valid);
        }

        static string Why(BattleGame.Core.Data.BattleDefinition def, SaveData save, ScoreSubmission claim, GeneralCatalog cat)
        {
            Assert.IsFalse(ReplayVerifier.Matches(def, save, claim, out var why, cat));
            return why;
        }

        [Test]
        public void G14_PendingQueueKeepsTheGeneral()
        {
            var b = new LocalScoreBoard();
            var cmd = new ScoreSubmission
            {
                Board = new BoardKey("cannae", 1, BoardClass.Commanders), Score = 64, Turns = 8, Seed = 18446744073709551615UL,
                GeneralId = "hannibal", AiGeneralId = "suleiman", WeekId = 12,
            };
            var classic = new ScoreSubmission { Board = new BoardKey("cannae", 1), Score = 64, Turns = 8, Seed = 3 };
            b.Record(cmd); b.Record(classic);
            b.Enqueue(cmd); b.Enqueue(classic);

            var again = LocalScoreBoard.FromJson(b.ToJson());
            Assert.AreEqual(2, again.Pending.Count);
            var p = again.Pending[0];
            Assert.AreEqual(new BoardKey("cannae", 1, BoardClass.Commanders), p.Board);
            Assert.AreEqual("hannibal", p.GeneralId);
            Assert.AreEqual("suleiman", p.AiGeneralId);
            Assert.AreEqual(12, p.WeekId);
            Assert.AreEqual(2, p.GameVersion);
            Assert.AreEqual(18446744073709551615UL, p.Seed);
            var q = again.Pending[1];
            Assert.AreEqual(BoardClass.Classic, q.Board.Class);
            Assert.IsNull(q.GeneralId);
            Assert.AreEqual(1, q.GameVersion, "a Classic submission keeps its original version");

            // Personal bests are kept per board class.
            Assert.IsTrue(again.TryBest(new BoardKey("cannae", 1), out _));
            Assert.IsTrue(again.TryBest(new BoardKey("cannae", 1, BoardClass.Commanders), out _));
            Assert.IsFalse(again.TryBest(new BoardKey("cannae", 0, BoardClass.Commanders), out _));

            // An old queue file (no general fields) still loads as Classic.
            var old = LocalScoreBoard.FromJson("{\"pending\":[{\"battle\":\"c\",\"side\":0,\"score\":5,\"turns\":4,\"seed\":\"9\",\"v\":1}]}");
            Assert.AreEqual(BoardClass.Classic, old.Pending[0].Board.Class);
        }
    }
}
