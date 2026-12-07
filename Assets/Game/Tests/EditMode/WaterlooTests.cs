using System.Linq;
using BattleGame.Core.Data;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Waterloo (Phase B): line infantry, reserves, a locked Guard; it loads, plays out, saves, resumes and verifies.</summary>
    public class WaterlooTests
    {
        static BattleDefinition Waterloo() => BattleLoader.FromJson(TestBattles.ReadBattleJson("waterloo"));

        static BattleSession PlayOut(int side, ulong seed)
        {
            var s = BattleSession.Start(Waterloo(), side, Difficulty.Normal, seed);
            s.BeginBattle();
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            return s;
        }

        [Test]
        public void WaterlooIsValidAndUsesLineInfantryReservesAndALockedGuard()
        {
            var def = Waterloo();
            var errors = BattleValidator.Validate(def);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual("napoleonic", def.Era);
            Assert.AreEqual(1, def.HistoricalWinner);
            var ids = def.Units.Select(u => u.ProfileOrClass.Id).Distinct().ToList();
            foreach (var p in new[] { "line", "cavalry", "artillery" }) Assert.Contains(p, ids);
            Assert.AreEqual(4, def.Units.Count(u => u.Side == 1 && u.Arrives != 0), "four Prussian arrivals");
            Assert.AreEqual(7, def.Units.Where(u => u.Arrives != 0).Min(u => u.Arrives), "Bulow on turn 7");
            Assert.AreEqual(11, def.Units.Single(u => u.Id == "f_guard").LockedUntil);
            Assert.IsTrue(def.Terrain.Contains(Terrain.Town) && def.Terrain.Contains(Terrain.Works));
            var entry = BattleCatalog.FromJson(TestBattles.ReadBattleJson("index")).Single(e => e.Id == "waterloo");
            Assert.AreEqual("napoleonic", entry.Pack);
            Assert.AreEqual("napoleonic", entry.Era);
        }

        [TestCase(0, 11UL)]
        [TestCase(1, 12UL)]
        public void PlaysToAnEndAndReplaysExactly(int side, ulong seed)
        {
            var s = PlayOut(side, seed);
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            var save = SaveData.FromJson(s.ToSave().ToJson());
            var resumed = BattleSession.FromSave(Waterloo(), save);
            Assert.AreEqual(s.State.Fingerprint(), resumed.State.Fingerprint());

            var r = s.GetResult();
            var claim = new ScoreSubmission { Board = new BoardKey("waterloo", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
            Assert.IsTrue(ReplayVerifier.Matches(Waterloo(), save, claim, out var why), why);
        }

        [Test]
        public void SameSeedSameBattle()
        {
            Assert.AreEqual(PlayOut(0, 5).State.Fingerprint(), PlayOut(0, 5).State.Fingerprint());
        }

        [Test]
        public void EveryPrussianArrivesOnItsTurnAndTheGuardHoldsUntilTurn11()
        {
            var def = Waterloo();
            var start = def.Units.Single(u => u.Id == "f_guard").Position;
            var s = BattleSession.Start(def, 1, Difficulty.Normal, 3);
            s.BeginBattle();
            var seen = new System.Collections.Generic.Dictionary<string, int>();
            while (s.Phase == BattlePhase.Command)
            {
                if (s.State.Turn < 11) Assert.AreEqual(start, s.State.Find("f_guard").Position, "the Guard holds its hex until turn 11");
                s.AutoOrderPlayer();
                s.EndTurn();
                // An arrival happens as the next turn begins, so the turn counter has already moved on.
                foreach (var u in s.State.Units.Where(u => u.ArrivesTurn != 0 && u.State != FormationState.Reserve))
                    if (!seen.ContainsKey(u.Id)) seen[u.Id] = s.State.Turn;
            }
            foreach (var u in s.State.Units.Where(u => u.ArrivesTurn != 0))
            {
                Assert.IsTrue(seen.TryGetValue(u.Id, out int t), u.Id + " never arrived");
                Assert.AreEqual(u.ArrivesTurn, t, u.Id);
            }
        }
    }
}
