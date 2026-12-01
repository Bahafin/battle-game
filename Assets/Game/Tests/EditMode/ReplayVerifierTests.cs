using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    public class ReplayVerifierTests
    {
        static BattleSession PlayOut(ulong seed, int side, Difficulty d = Difficulty.Normal)
        {
            var s = BattleSession.Start(TestBattles.Cannae(), side, d, seed);
            s.BeginBattle();
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            return s;
        }

        static ScoreSubmission ClaimOf(BattleSession s)
        {
            var r = s.GetResult();
            return new ScoreSubmission { Board = new BoardKey("cannae", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
        }

        [Test]
        public void HonestGame_Verifies()
        {
            var s = PlayOut(777, 0);
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            var save = SaveData.FromJson(s.ToSave().ToJson()); // through the real file format
            Assert.IsTrue(ReplayVerifier.Matches(TestBattles.Cannae(), save, ClaimOf(s), out var why), why);
        }

        [Test]
        public void InflatedScore_IsRejected()
        {
            var s = PlayOut(778, 1);
            var claim = ClaimOf(s);
            claim.Score = System.Math.Min(100, claim.Score + 10);
            Assert.IsFalse(ReplayVerifier.Matches(TestBattles.Cannae(), s.ToSave(), claim, out var why));
            StringAssert.Contains("replay gives", why);
        }

        [Test]
        public void ChangedSeed_IsRejected()
        {
            var s = PlayOut(779, 0);
            var save = s.ToSave();
            var claim = ClaimOf(s);
            claim.Seed = 1;
            Assert.IsFalse(ReplayVerifier.Matches(TestBattles.Cannae(), save, claim, out _));
        }

        [Test]
        public void CadetGame_DoesNotCount()
        {
            var s = PlayOut(780, 0, Difficulty.Cadet);
            Assert.IsFalse(ReplayVerifier.Verify(TestBattles.Cannae(), s.ToSave()).Valid);
        }

        [Test]
        public void UnfinishedGame_IsRejected()
        {
            var s = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 5);
            s.BeginBattle();
            s.AutoOrderPlayer(); s.EndTurn();
            var v = ReplayVerifier.Verify(TestBattles.Cannae(), s.ToSave());
            Assert.IsFalse(v.Valid);
        }

        [Test]
        public void IllegalOrder_IsRejected()
        {
            var s = PlayOut(781, 0);
            var save = s.ToSave();
            // Order an enemy formation: never legal for the player.
            var enemyId = TestBattles.Cannae().Units.Find(u => u.Side == 1).Id;
            save.Turns[0].Add(new Order { UnitId = enemyId, Type = OrderType.Hold });
            var v = ReplayVerifier.Verify(TestBattles.Cannae(), save);
            Assert.IsFalse(v.Valid);
            StringAssert.Contains("Illegal order", v.Reason);
        }

        [Test]
        public void WrongBattle_IsRejected()
        {
            var s = PlayOut(782, 0);
            var save = s.ToSave();
            save.BattleId = "other";
            Assert.IsFalse(ReplayVerifier.Verify(TestBattles.Cannae(), save).Valid);
        }
    }
}
