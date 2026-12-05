using System.Linq;
using BattleGame.Core.Data;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>E12 and E14 on the first gunpowder battle: it loads, plays to the end, saves, resumes and verifies.</summary>
    public class MohacsTests
    {
        static BattleDefinition Mohacs() => BattleLoader.FromJson(TestBattles.ReadBattleJson("mohacs"));

        static BattleSession PlayOut(int side, ulong seed)
        {
            var s = BattleSession.Start(Mohacs(), side, Difficulty.Normal, seed);
            s.BeginBattle();
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            return s;
        }

        [Test]
        public void MohacsIsValidAndUsesTheGunpowderProfiles()
        {
            var def = Mohacs();
            var errors = BattleValidator.Validate(def);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            var ids = def.Units.Select(u => u.ProfileOrClass.Id).Distinct().ToList();
            foreach (var p in new[] { "musketeers", "pike_shot", "artillery", "horse_archers", "cavalry" }) Assert.Contains(p, ids);
            Assert.IsTrue(def.Terrain.Contains(Terrain.Water));
            Assert.AreEqual("medieval", BattleCatalog.FromJson(TestBattles.ReadBattleJson("index")).Single(e => e.Id == "mohacs").Pack);
        }

        [TestCase(0, 11UL)]
        [TestCase(1, 12UL)]
        public void PlaysToAnEndAndReplaysExactly(int side, ulong seed)
        {
            var s = PlayOut(side, seed);
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            var save = SaveData.FromJson(s.ToSave().ToJson());
            var resumed = BattleSession.FromSave(Mohacs(), save);
            Assert.AreEqual(s.State.Fingerprint(), resumed.State.Fingerprint());

            var r = s.GetResult();
            var claim = new ScoreSubmission { Board = new BoardKey("mohacs", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
            Assert.IsTrue(ReplayVerifier.Matches(Mohacs(), save, claim, out var why), why);
        }

        [Test]
        public void SameSeedSameBattle()
        {
            Assert.AreEqual(PlayOut(0, 5).State.Fingerprint(), PlayOut(0, 5).State.Fingerprint());
        }

        [Test]
        public void NobodyEverStandsInTheDanube()
        {
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var s = BattleSession.Start(Mohacs(), 0, Difficulty.Normal, seed);
                s.BeginBattle();
                while (s.Phase == BattlePhase.Command)
                {
                    s.AutoOrderPlayer(); s.EndTurn();
                    foreach (var u in s.State.Units.Where(u => u.OnField))
                        Assert.AreNotEqual(Terrain.Water, s.State.Map.TerrainAt(u.Position), u.Id + " seed " + seed);
                }
            }
        }

        [Test]
        public void CannotDeployIntoWater()
        {
            var def = Mohacs();
            def.Sides[1].Deployment.MaxCol = def.Width - 1;
            var s = BattleSession.Start(def, 1, Difficulty.Normal, 1);
            Assert.IsFalse(s.TryDeploy("h_hussars", Hexes.Hex.FromOffset(12, 8), out var err));
            StringAssert.Contains("Impassable", err);
        }
    }
}
