using System.Linq;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Relief of Vienna, 1683 (docs/battles/ledgers/vienna-1683.md): loads, validates, plays both sides to the end, saves, resumes and verifies; the garrison holds the city.</summary>
    public class ViennaTests
    {
        static BattleDefinition Vienna() => BattleLoader.FromJson(TestBattles.ReadBattleJson("vienna"));

        static BattleSession PlayOut(int side, ulong seed)
        {
            var s = BattleSession.Start(Vienna(), side, Difficulty.Normal, seed);
            s.BeginBattle();
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            return s;
        }

        [Test]
        public void ViennaIsValidAndUsesTheEraFeatures()
        {
            var def = Vienna();
            var errors = BattleValidator.Validate(def);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual("earlymodern", def.Era);
            var entry = BattleCatalog.FromJson(TestBattles.ReadBattleJson("index")).Single(e => e.Id == "vienna");
            Assert.AreEqual("medieval", entry.Pack, "same pack as Mohacs: the pack is only the sold item");
            Assert.AreEqual("earlymodern", entry.Era);
            var ids = def.Units.Select(u => u.ProfileOrClass.Id).Distinct().ToList();
            foreach (var p in new[] { "musketeers", "artillery", "horse_archers", "cavalry" }) Assert.Contains(p, ids);
            foreach (var t in new[] { Terrain.Town, Terrain.Works, Terrain.Water, Terrain.Hill, Terrain.River }) Assert.IsTrue(def.Terrain.Contains(t), t.ToString());
            Assert.IsTrue(def.Units.Any(u => u.Arrives != 0), "the Polish wing and the garrison are reinforcements");
            Assert.IsTrue(def.Units.Any(u => u.LockedUntil != 0), "the garrison and the siege lines are held");
            Assert.IsNull(def.Sides[0].General, "no general in the roster for this battle");
            Assert.IsNull(def.Sides[1].General);
        }

        [Test]
        public void BothSidesHaveTheLedgerObjectives()
        {
            var def = Vienna();
            Assert.IsTrue(def.Sides[0].Objectives.Any(o => o.Type == ObjectiveType.Hold), "relief: keep the city from falling");
            Assert.IsTrue(def.Sides[1].Objectives.Any(o => o.Type == ObjectiveType.Capture), "Ottoman: take a bastion");
            Assert.IsTrue(def.Sides[1].Objectives.Any(o => o.Type == ObjectiveType.Hold), "Ottoman: keep the road toward Gyor open");
        }

        [TestCase(0, 31UL)]
        [TestCase(1, 32UL)]
        public void PlaysToAnEndAndReplaysExactly(int side, ulong seed)
        {
            var s = PlayOut(side, seed);
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            var save = SaveData.FromJson(s.ToSave().ToJson());
            var resumed = BattleSession.FromSave(Vienna(), save);
            Assert.AreEqual(s.State.Fingerprint(), resumed.State.Fingerprint());
            var r = s.GetResult();
            var claim = new ScoreSubmission { Board = new BoardKey("vienna", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
            Assert.IsTrue(ReplayVerifier.Matches(Vienna(), save, claim, out var why), why);
        }

        [Test]
        public void SameSeedSameBattle()
        {
            Assert.AreEqual(PlayOut(0, 5).State.Fingerprint(), PlayOut(0, 5).State.Fingerprint());
            Assert.AreEqual(PlayOut(1, 5).State.Fingerprint(), PlayOut(1, 5).State.Fingerprint());
        }

        [Test]
        public void NobodyEverStandsInTheDanube()
        {
            for (ulong seed = 1; seed <= 4; seed++)
                for (int side = 0; side < 2; side++)
                {
                    var s = BattleSession.Start(Vienna(), side, Difficulty.Normal, seed);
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
        public void TheGarrisonIsOnItsBastionsAtTheStartOfTurnTwo_OnBothSides()
        {
            var def = Vienna();
            var garrison = def.Units.Where(u => u.Side == 0 && u.Arrives == 2).ToList();
            Assert.AreEqual(2, garrison.Count);
            for (int side = 0; side < 2; side++)
                for (ulong seed = 1; seed <= 5; seed++)
                {
                    var s = BattleSession.Start(Vienna(), side, Difficulty.Normal, seed);
                    s.BeginBattle();
                    foreach (var g in garrison) Assert.IsFalse(s.State.Find(g.Id).OnField, g.Id + " is not on the map in turn 1");
                    s.AutoOrderPlayer(); s.EndTurn();
                    Assert.AreEqual(2, s.State.Turn);
                    foreach (var g in garrison)
                    {
                        var f = s.State.Find(g.Id);
                        Assert.IsTrue(f.OnField, g.Id);
                        Assert.AreEqual(g.Position, f.Position, g.Id + " stands on its own hex, side " + side + " seed " + seed);
                    }
                }
        }

        [Test]
        public void OttomanCannotDeployOnTheCityOrItsBastions()
        {
            var def = Vienna();
            var s = BattleSession.Start(def, 1, Difficulty.Normal, 1);
            foreach (var h in new[] { Hex.FromOffset(6, 9), Hex.FromOffset(7, 9), Hex.FromOffset(6, 10) })
            {
                Assert.IsFalse(s.TryDeploy("o_sapper", h, out var err), h.ToString());
                StringAssert.Contains("deployment zone", err);
            }
        }

        [Test]
        public void ThePolishWingArrivesOnTurnThree()
        {
            var s = BattleSession.Start(Vienna(), 0, Difficulty.Normal, 3);
            s.BeginBattle();
            foreach (var id in new[] { "r_hussars", "r_pol_cav", "r_pol_foot", "r_pol_guns" }) Assert.IsFalse(s.State.Find(id).OnField, id);
            s.AutoOrderPlayer(); s.EndTurn();
            Assert.IsFalse(s.State.Find("r_hussars").OnField);
            s.AutoOrderPlayer(); s.EndTurn();
            Assert.AreEqual(3, s.State.Turn);
            foreach (var id in new[] { "r_hussars", "r_pol_cav", "r_pol_foot", "r_pol_guns" }) Assert.IsTrue(s.State.Find(id).OnField, id);
        }

        [Test]
        public void TextKeepsToTheLedgersWording()
        {
            var def = Vienna();
            var all = def.Briefing + " " + def.HistorySummary + " " + string.Join(" ", def.Events.Select(e => e.Text));
            foreach (var bad in new[] { "Holy League", "Turks", "largest cavalry charge", "infidel", "barbar", "Venimus", "Catholic" })
                StringAssert.DoesNotContain(bad, all);
            StringAssert.Contains("Polish and Imperial cavalry", def.HistorySummary, "the charge was combined, not Polish only");
            StringAssert.Contains("scaled for play", string.Join(" ", def.Sources));
        }
    }
}
