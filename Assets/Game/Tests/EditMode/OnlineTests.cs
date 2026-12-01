using System;
using System.Collections.Generic;
using BattleGame.Core.Online;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    public class OnlineTests
    {
        static ScoreSubmission Sub(string battle, int side, int score, int turns) =>
            new ScoreSubmission { Board = new BoardKey(battle, side), Score = score, Turns = turns, Seed = 18446744073709551615UL };

        sealed class FakeRemote : IScoreService
        {
            public bool Up = true;
            public readonly List<ScoreSubmission> Got = new List<ScoreSubmission>();
            public bool IsOnline => true;
            public void Submit(ScoreSubmission s, Action<bool> done) { if (Up) Got.Add(s); done(Up); }
            public void Fetch(BoardKey b, int limit, Action<List<BoardRow>, string> done)
            {
                if (!Up) done(null, "down");
                else done(new List<BoardRow> { new BoardRow { Rank = 1, PlayerName = "Remote", RankValue = 9000 } }, null);
            }
        }

        [Test]
        public void RankValue_SortsByScoreThenFewerTurns()
        {
            Assert.Greater(Sub("c", 0, 74, 6).RankValue, Sub("c", 0, 74, 9).RankValue);
            Assert.Greater(Sub("c", 0, 75, 12).RankValue, Sub("c", 0, 74, 1).RankValue);
            long v = Sub("c", 0, 74, 6).RankValue;
            Assert.AreEqual(74, ScoreSubmission.ScoreOf(v));
            Assert.AreEqual(6, ScoreSubmission.TurnsOf(v));
        }

        [Test]
        public void RankValue_ClampsOutOfRangeInput()
        {
            Assert.AreEqual(ScoreSubmission.ToRankValue(100, 0), ScoreSubmission.ToRankValue(500, -3));
            Assert.AreEqual(ScoreSubmission.ToRankValue(0, 99), ScoreSubmission.ToRankValue(-5, 400));
        }

        [Test]
        public void BoardKey_IdIsSafeForServices()
        {
            Assert.AreEqual("cannae_s1", new BoardKey("cannae", 1).Id);
            Assert.AreEqual(new BoardKey("a", 0), new BoardKey("a", 0));
            Assert.AreNotEqual(new BoardKey("a", 0), new BoardKey("a", 1));
        }

        [TestCase("Hannibal", true)]
        [TestCase("Ab", false)]
        [TestCase("ThisNameIsFarTooLongToUse", false)]
        [TestCase("Bad<script>", false)]
        [TestCase("two  spaces", false)]
        [TestCase("fu_ck you", false)]
        [TestCase("Sh1t head", false)]
        [TestCase("Refought Admin", false)]
        [TestCase("Scipio-2", true)]
        public void NameRules_Check(string name, bool ok)
        {
            Assert.AreEqual(ok, NameRules.Check(name) == null, name);
        }

        [Test]
        public void NameRules_GuestNamesAreStableAndValid()
        {
            string a = NameRules.GuestName("player-1");
            Assert.AreEqual(a, NameRules.GuestName("player-1"));
            Assert.IsNull(NameRules.Check(a), a);
            Assert.IsNull(NameRules.Check(NameRules.GuestName(null)));
        }

        [Test]
        public void LocalBoard_KeepsBestFirstAndReportsPersonalBest()
        {
            var b = new LocalScoreBoard();
            Assert.IsTrue(b.Record(Sub("c", 0, 50, 8)));
            Assert.IsFalse(b.Record(Sub("c", 0, 40, 8)));
            Assert.IsTrue(b.Record(Sub("c", 0, 60, 8)));
            b.Fetch(new BoardKey("c", 0), 10, (rows, e) =>
            {
                Assert.IsNull(e);
                Assert.AreEqual(3, rows.Count);
                Assert.AreEqual(60, rows[0].Score);
                Assert.AreEqual(1, rows[0].Rank);
                Assert.IsTrue(rows[0].IsYou);
            });
            Assert.IsFalse(b.TryBest(new BoardKey("c", 1), out _));
        }

        [Test]
        public void LocalBoard_TrimsToTwentyPerBoard()
        {
            var b = new LocalScoreBoard();
            for (int i = 0; i < 30; i++) b.Record(Sub("c", 0, i, 5));
            b.Fetch(new BoardKey("c", 0), 100, (rows, e) => Assert.AreEqual(LocalScoreBoard.KeepPerBoard, rows.Count));
        }

        [Test]
        public void LocalBoard_RoundTripsBoardsAndPendingQueue()
        {
            var b = new LocalScoreBoard();
            b.Record(Sub("c", 0, 71, 7));
            b.Enqueue(Sub("c", 0, 71, 7));
            var again = LocalScoreBoard.FromJson(b.ToJson());
            Assert.IsTrue(again.TryBest(new BoardKey("c", 0), out long v));
            Assert.AreEqual(Sub("c", 0, 71, 7).RankValue, v);
            Assert.AreEqual(1, again.Pending.Count);
            Assert.AreEqual(18446744073709551615UL, again.Pending[0].Seed);
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("[1,2]")]
        [TestCase("{\"best\":{\"c_s0\":\"oops\"},\"pending\":[{\"battle\":3}]}")]
        public void LocalBoard_DamagedFileGivesEmptyBoard(string json)
        {
            var b = LocalScoreBoard.FromJson(json);
            Assert.IsFalse(b.TryBest(new BoardKey("c", 0), out _));
            Assert.AreEqual(0, b.Pending.Count);
        }

        [Test]
        public void Service_OfflineKeepsResultQueuedThenDeliversOnConnect()
        {
            var svc = new OnlineService(new LocalScoreBoard());
            svc.Report(Sub("c", 0, 55, 6));
            svc.Report(Sub("c", 1, 45, 6));
            Assert.AreEqual(2, svc.Local.Pending.Count);
            var remote = new FakeRemote();
            svc.SetRemote(remote);
            Assert.AreEqual(2, remote.Got.Count);
            Assert.AreEqual(0, svc.Local.Pending.Count);
        }

        [Test]
        public void Service_FailedDeliveryStaysQueuedAndRetries()
        {
            var remote = new FakeRemote { Up = false };
            var svc = new OnlineService(new LocalScoreBoard(), remote);
            svc.Report(Sub("c", 0, 55, 6));
            Assert.AreEqual(1, svc.Local.Pending.Count);
            remote.Up = true;
            svc.Flush();
            Assert.AreEqual(0, svc.Local.Pending.Count);
            Assert.AreEqual(1, remote.Got.Count);
        }

        [Test]
        public void Service_FetchFallsBackToDeviceBoardWithMessage()
        {
            var remote = new FakeRemote { Up = false };
            var svc = new OnlineService(new LocalScoreBoard(), remote);
            svc.Report(Sub("c", 0, 55, 6));
            string msg = null; int count = -1;
            svc.Fetch(new BoardKey("c", 0), 10, (rows, m) => { msg = m; count = rows.Count; });
            Assert.IsNotNull(msg);
            Assert.AreEqual(1, count);
            remote.Up = true;
            svc.Fetch(new BoardKey("c", 0), 10, (rows, m) => { msg = m; count = rows.Count; Assert.AreEqual("Remote", rows[0].PlayerName); });
            Assert.IsNull(msg);
        }

        [Test]
        public void Service_DoesNotDeliverTwiceWhenReportedDuringFlush()
        {
            var remote = new FakeRemote();
            var svc = new OnlineService(new LocalScoreBoard(), remote);
            svc.Report(Sub("c", 0, 10, 1));
            svc.Report(Sub("c", 0, 20, 1));
            Assert.AreEqual(2, remote.Got.Count);
        }

        sealed class PickyRemote : IScoreService
        {
            public readonly List<ScoreSubmission> Got = new List<ScoreSubmission>();
            public bool IsOnline => true;
            public void Submit(ScoreSubmission s, Action<bool> done) { bool ok = s.Board.Id != "missing_s0"; if (ok) Got.Add(s); done(ok); }
            public void Fetch(BoardKey b, int l, Action<List<BoardRow>, string> d) { d(null, "x"); }
        }

        [Test]
        public void Service_FailingBoardDoesNotBlockOtherBoards()
        {
            var remote = new PickyRemote();
            var svc = new OnlineService(new LocalScoreBoard(), remote);
            svc.Report(Sub("missing", 0, 50, 5));
            svc.Report(Sub("c", 0, 60, 5));
            Assert.AreEqual(1, remote.Got.Count);
            Assert.AreEqual(1, svc.Local.Pending.Count);
            Assert.AreEqual("missing_s0", svc.Local.Pending[0].Board.Id);
        }
    }
}
