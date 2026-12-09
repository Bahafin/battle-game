using System.Collections.Generic;
using System.Linq;
using BattleGame.Core.AI;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>
    /// Engine Phase C (walls, gates, breaches by gun fire, unit-scoped events, holdsPosition) and the Constantinople battle
    /// (docs/battles/ledgers/constantinople-1453.md).
    /// </summary>
    public class ConstantinopleTests
    {
        static BattleDefinition Constantinople() => BattleLoader.FromJson(TestBattles.ReadBattleJson("constantinople"));

        // ---------- wall terrain ----------

        [Test]
        public void WallGateAndBreachTables()
        {
            var inf = UnitRules.InfantryProfile;
            Assert.AreEqual(TerrainRules.Escalade, TerrainRules.MoveCost(Terrain.Wall, inf));
            Assert.AreEqual(TerrainRules.Escalade, TerrainRules.MoveCost(Terrain.Gate, inf));
            foreach (var p in new[] { UnitRules.CavalryProfile, UnitRules.HorseArchers, UnitRules.Artillery })
            {
                Assert.IsFalse(TerrainRules.IsPassable(Terrain.Wall, p), p.Id);
                Assert.IsFalse(TerrainRules.IsPassable(Terrain.Gate, p), p.Id);
                Assert.IsTrue(TerrainRules.IsPassable(Terrain.Breach, p), p.Id);
            }
            Assert.AreEqual(new[] { 4, 8, 6 }, new[] { TerrainRules.MoveCost(Terrain.Breach, inf), TerrainRules.MoveCost(Terrain.Breach, UnitRules.CavalryProfile), TerrainRules.MoveCost(Terrain.Breach, UnitRules.Artillery) });
            Assert.AreEqual(new[] { 200, 150, 125 }, new[] { TerrainRules.DefensePercent(Terrain.Wall), TerrainRules.DefensePercent(Terrain.Gate), TerrainRules.DefensePercent(Terrain.Breach) });
            Assert.AreEqual(175, TerrainRules.FireDefensePercent(Terrain.Wall));
            foreach (var (c, t) in new[] { ('#', Terrain.Wall), ('G', Terrain.Gate), ('X', Terrain.Breach) })
            {
                Assert.IsTrue(TerrainRules.TryFromChar(c, out var got)); Assert.AreEqual(t, got);
                Assert.AreEqual(c, TerrainRules.ToChar(t));
            }
            Assert.Greater(TerrainRules.Escalade, UnitRules.AllProfiles.Max(p => p.Stats.MovePoints), "no unit can pay for a wall as part of a walk");
        }

        [Test]
        public void FootCanOnlyEscaladeAsItsFirstStep_HorseAndGunsNever()
        {
            var def = TestBattles.Field();
            for (int c = 0; c < 9; c++) TestBattles.SetTerrain(def, c, 4, Terrain.Wall);
            TestBattles.Unit(def, "near", 0, UnitRules.InfantryProfile, 4, 5, HexDir.N);
            TestBattles.Unit(def, "far", 0, UnitRules.InfantryProfile, 1, 7, HexDir.N);
            TestBattles.Unit(def, "horse", 0, UnitRules.CavalryProfile, 6, 5, HexDir.N);
            TestBattles.Unit(def, "gun", 0, UnitRules.Artillery, 7, 6, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitRules.InfantryProfile, 8, 0, HexDir.S);
            var s = TestBattles.State(def);
            bool OnWall(string id) => Pathfinder.Reachable(s, s.Find(id)).Any(r => s.Map.TerrainAt(r.Hex) == Terrain.Wall);
            Assert.IsTrue(OnWall("near"), "a unit beside the wall can climb it as its one free step");
            Assert.IsFalse(OnWall("far"), "a unit two hexes off cannot reach the wall hex");
            Assert.IsFalse(OnWall("horse"));
            Assert.IsFalse(OnWall("gun"));
            // Nobody walks through a full wall row.
            Assert.IsFalse(Pathfinder.Reachable(s, s.Find("near")).Any(r => r.Hex.Row < 4));
        }

        // ---------- breaches ----------

        static BattleState GunsVsWall(Terrain wall, out Formation gun, out Formation target)
        {
            var def = TestBattles.Field();
            TestBattles.SetTerrain(def, 4, 4, wall);
            TestBattles.Unit(def, "gun", 1, UnitRules.Artillery, 4, 1, HexDir.S, 3000);
            TestBattles.Unit(def, "defender", 0, UnitRules.InfantryProfile, 4, 4, HexDir.N, 60000, 100);
            var s = TestBattles.State(def, 1, 0);
            gun = s.Find("gun"); target = s.Find("defender");
            return s;
        }

        [Test]
        public void GunHitsOnAWallOpenABreach_GatesGoFaster_AndTheDefinitionIsNeverEdited()
        {
            var s = GunsVsWall(Terrain.Wall, out var gun, out var target);
            var def = s.Def;
            string before = s.Fingerprint();
            Assert.IsFalse(before.Contains("|M"), "no map changes yet");
            var log = TestBattles.Log();
            for (int i = 1; i < BattleMap.WallBreachHits; i++)
            {
                Combat.Resolve(s, gun, target, false, 100, log);
                Assert.AreEqual(Terrain.Wall, s.Map.TerrainAt(target.Position), "hit " + i);
                Assert.AreEqual(i, s.Map.WallHits(target.Position));
            }
            Combat.Resolve(s, gun, target, false, 100, log);
            Assert.AreEqual(Terrain.Breach, s.Map.TerrainAt(target.Position));
            Assert.IsTrue(log.Any(e => e.Text != null && e.Text.Contains("opens a breach")));
            Assert.AreEqual(Terrain.Wall, def.Terrain[4 * def.Width + 4], "the battle definition is not edited, so the next run starts with the wall standing");
            StringAssert.Contains("|M", s.Fingerprint());
            // A fresh state from the same definition starts clean and fingerprints like the first one did.
            var again = TestBattles.State(def, 1, 0);
            Assert.AreEqual(Terrain.Wall, again.Map.TerrainAt(Hex.FromOffset(4, 4)));
            Assert.AreEqual(before, again.Fingerprint());

            var g = GunsVsWall(Terrain.Gate, out var gun2, out var t2);
            for (int i = 0; i < BattleMap.GateBreachHits; i++) Combat.Resolve(g, gun2, t2, false, 100, TestBattles.Log());
            Assert.AreEqual(Terrain.Breach, g.Map.TerrainAt(t2.Position));
            Assert.Less(BattleMap.GateBreachHits, BattleMap.WallBreachHits);
        }

        [Test]
        public void OnlyGunsAndOnlyWallsCountAsBreachHits()
        {
            var s = GunsVsWall(Terrain.Works, out var gun, out var target);
            for (int i = 0; i < 10; i++) Combat.Resolve(s, gun, target, false, 100, TestBattles.Log());
            Assert.AreEqual(Terrain.Works, s.Map.TerrainAt(target.Position), "a stockade is not worn down by guns");
            Assert.AreEqual(0, s.Map.WallHits(target.Position));
            Assert.IsFalse(s.Fingerprint().Contains("|M"));

            // Musket or arrow fire at a unit on a wall does not breach it either.
            var def = TestBattles.Field();
            TestBattles.SetTerrain(def, 4, 4, Terrain.Wall);
            TestBattles.Unit(def, "archers", 1, UnitRules.RangedProfile, 4, 2, HexDir.S, 3000);
            TestBattles.Unit(def, "defender", 0, UnitRules.InfantryProfile, 4, 4, HexDir.N, 60000);
            var s2 = TestBattles.State(def, 1, 0);
            for (int i = 0; i < 10; i++) Combat.Resolve(s2, s2.Find("archers"), s2.Find("defender"), false, 100, TestBattles.Log());
            Assert.AreEqual(Terrain.Wall, s2.Map.TerrainAt(Hex.FromOffset(4, 4)));
        }

        [Test]
        public void TheMapIsACopy()
        {
            var def = TestBattles.Field();
            TestBattles.SetTerrain(def, 2, 2, Terrain.Wall);
            var a = TestBattles.State(def); var b = TestBattles.State(def);
            a.Map.SetTerrain(Hex.FromOffset(2, 2), Terrain.Breach);
            Assert.AreEqual(Terrain.Wall, b.Map.TerrainAt(Hex.FromOffset(2, 2)));
            Assert.AreEqual(Terrain.Wall, def.Terrain[2 * def.Width + 2]);
        }

        // ---------- reserves never land on a wall ----------

        [Test]
        public void ReinforcementIsNeverPlacedOnAWall()
        {
            var def = TestBattles.Field(7, 7);
            var centre = Hex.FromOffset(3, 3);
            TestBattles.SetTerrain(def, 3, 1, Terrain.Wall);
            TestBattles.Unit(def, "foe", 1, UnitRules.InfantryProfile, 6, 6, HexDir.S);
            // Every hex within 2 of the entry hex is taken by a friend except one wall hex.
            int n = 0;
            foreach (var h in def.Terrain.Select((t, i) => Hex.FromOffset(i % 7, i / 7)).Where(h => h.DistanceTo(centre) <= 2 && !(h.Col == 3 && h.Row == 1)))
                TestBattles.Unit(def, "f" + n++, 0, UnitRules.InfantryProfile, h.Col, h.Row, HexDir.N, 500);
            TestBattles.Unit(def, "late", 0, UnitRules.InfantryProfile, 3, 3, HexDir.N, 4000).Arrives = 2;
            var s = TestBattles.State(def);
            s.Turn = 2;
            TurnResolver.BeginTurn(s, TestBattles.Log());
            Assert.AreEqual(FormationState.Reserve, s.Find("late").State, "the only free hex is a wall: it waits");
        }

        // ---------- unit-scoped events and holdsPosition ----------

        [Test]
        public void EventMoraleOnlyHitsTheListedUnits()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 1, 8, HexDir.N);
            TestBattles.Unit(def, "b", 0, UnitType.Infantry, 3, 8, HexDir.N);
            TestBattles.Unit(def, "x", 1, UnitType.Infantry, 2, 0, HexDir.S);
            def.Events.Add(new ScriptedEvent { Turn = 1, Text = "wound", Side = 0, MoraleChange = -20, Units = new List<string> { "a" } });
            var s = TestBattles.State(def);
            TurnResolver.BeginTurn(s, TestBattles.Log());
            Assert.AreEqual(60, s.Find("a").Morale);
            Assert.AreEqual(80, s.Find("b").Morale);
            Assert.AreEqual(80, s.Find("x").Morale);
        }

        [Test]
        public void LoaderReadsEventUnitsAndHoldsPosition()
        {
            var def = Constantinople();
            var wound = def.Events.Single(e => e.Units.Count > 0);
            Assert.AreEqual(6, wound.Turn);
            CollectionAssert.AreEquivalent(new[] { "d_gen1", "d_gen2" }, wound.Units);
            Assert.IsTrue(def.Units.Any(u => u.HoldsPosition));
            Assert.IsTrue(def.Units.Any(u => u.Side == 0 && !u.HoldsPosition), "the defenders keep a mobile reserve");
        }

        [Test]
        public void HoldsPositionUnitStaysPutAndStillFights_OthersAdvance()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "wall", 0, UnitRules.InfantryProfile, 4, 7, HexDir.N).HoldsPosition = true;
            TestBattles.Unit(def, "free", 0, UnitRules.InfantryProfile, 2, 7, HexDir.N);
            TestBattles.Unit(def, "foe", 1, UnitRules.InfantryProfile, 4, 0, HexDir.S);
            var s = TestBattles.State(def);
            Assert.AreEqual(OrderType.Hold, EnemyAI.DecideOne(s, s.Find("wall"), false).Type);
            Assert.AreEqual(OrderType.Move, EnemyAI.DecideOne(s, s.Find("free"), false).Type);
            // Next to an enemy it still fights from where it stands.
            var def2 = TestBattles.Field();
            TestBattles.Unit(def2, "wall", 0, UnitRules.InfantryProfile, 4, 4, HexDir.N).HoldsPosition = true;
            TestBattles.Unit(def2, "foe", 1, UnitRules.InfantryProfile, 4, 3, HexDir.S);
            var s2 = TestBattles.State(def2);
            var o = EnemyAI.DecideOne(s2, s2.Find("wall"), false);
            Assert.AreNotEqual(OrderType.Move, o.Type, "it holds, and a holder strikes the enemy next to it");
        }

        [Test]
        public void ValidatorChecksEventUnitsAndReserveEntryNearWalls()
        {
            var def = Constantinople();
            def.Events.Add(new ScriptedEvent { Turn = 3, Text = "x", MoraleChange = -5, Units = new List<string> { "ghost" } });
            var errors = BattleValidator.Validate(def);
            Assert.IsTrue(errors.Any(e => e.Contains("unknown unit 'ghost'")), string.Join("\n", errors));

            def = Constantinople();
            var late = def.Units.First(u => u.Arrives != 0);
            late.Position = Hex.FromOffset(late.Position.Col, 4);
            errors = BattleValidator.Validate(def);
            Assert.IsTrue(errors.Any(e => e.Contains("within 2 of a wall")), string.Join("\n", errors));

            def = Constantinople();
            Assert.IsEmpty(BattleValidator.Validate(def));
        }

        // ---------- the battle ----------

        static BattleSession PlayOut(int side, ulong seed)
        {
            var s = BattleSession.Start(Constantinople(), side, Difficulty.Normal, seed);
            s.BeginBattle();
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            return s;
        }

        [Test]
        public void ConstantinopleIsValidAndUsesTheWallFeatures()
        {
            var def = Constantinople();
            var errors = BattleValidator.Validate(def);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual("medieval", def.Era);
            var entry = BattleCatalog.FromJson(TestBattles.ReadBattleJson("index")).Single(e => e.Id == "constantinople");
            Assert.AreEqual("medieval", entry.Pack, "same pack as Mohacs and Vienna: the pack is only the sold item");
            Assert.AreEqual("medieval", entry.Era);
            foreach (var t in new[] { Terrain.Wall, Terrain.Gate, Terrain.Works }) Assert.IsTrue(def.Terrain.Contains(t), t.ToString());
            Assert.IsTrue(def.Units.Any(u => u.Arrives != 0), "the later Ottoman waves are reinforcements");
            Assert.AreEqual(1, def.HistoricalWinner, "the Ottoman army took the city");
            Assert.AreEqual("Hard", def.Sides[0].DifficultyTag);
            Assert.IsNull(def.Sides[0].General); Assert.IsNull(def.Sides[1].General);
            Assert.LessOrEqual(def.Units.Count(u => u.Side == 1 && u.ProfileOrClass.Guns), BattleValidator.MaxGunsPerSide);
        }

        [Test]
        public void BothSidesHaveTheLedgerObjectives()
        {
            var def = Constantinople();
            Assert.IsTrue(def.Sides[0].Objectives.Any(o => o.Type == ObjectiveType.Hold), "defenders: hold the stockade");
            Assert.IsTrue(def.Sides[0].Objectives.Any(o => o.Type == ObjectiveType.BreakEnemy), "defenders: break the assault");
            Assert.IsTrue(def.Sides[1].Objectives.Any(o => o.Type == ObjectiveType.Capture), "Ottoman: take the stockade and the gate");
            Assert.IsTrue(def.Sides[1].Objectives.Any(o => o.Type == ObjectiveType.BreakEnemy), "Ottoman: break the defenders");
        }

        [TestCase(0, 41UL)]
        [TestCase(1, 42UL)]
        public void PlaysToAnEndAndReplaysExactly(int side, ulong seed)
        {
            var s = PlayOut(side, seed);
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            var save = SaveData.FromJson(s.ToSave().ToJson());
            var resumed = BattleSession.FromSave(Constantinople(), save);
            Assert.AreEqual(s.State.Fingerprint(), resumed.State.Fingerprint());
            StringAssert.Contains("|M", s.State.Fingerprint(), "walls were hit in this run, so the save and replay really carry map changes");
            var r = s.GetResult();
            var claim = new ScoreSubmission { Board = new BoardKey("constantinople", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
            Assert.IsTrue(ReplayVerifier.Matches(Constantinople(), save, claim, out var why), why);
        }

        [Test]
        public void ABreachOpensInPlay_AndSurvivesSaveResumeAndReplay()
        {
            // Terrain 12 is Breach in the fingerprint's map part ("col,row:terrain/hits").
            BattleSession found = null;
            for (ulong seed = 1; seed <= 40 && found == null; seed++)
            {
                var s = PlayOut(1, seed);
                if (s.State.Fingerprint().Contains(":" + (int)Terrain.Breach + "/")) found = s;
            }
            Assert.IsNotNull(found, "some run in seeds 1-40 opens a breach with the guns");
            var save = SaveData.FromJson(found.ToSave().ToJson());
            var resumed = BattleSession.FromSave(Constantinople(), save);
            Assert.AreEqual(found.State.Fingerprint(), resumed.State.Fingerprint(), "the breach is rebuilt by replaying the orders");
            var r = found.GetResult();
            var claim = new ScoreSubmission { Board = new BoardKey("constantinople", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = found.Seed };
            Assert.IsTrue(ReplayVerifier.Matches(Constantinople(), save, claim, out var why), why);
        }

        [Test]
        public void SameSeedSameBattle_AndTheDefinitionSurvivesARun()
        {
            var def = Constantinople();
            string map = string.Concat(def.Terrain.Select(t => TerrainRules.ToChar(t)));
            Assert.AreEqual(PlayOut(0, 5).State.Fingerprint(), PlayOut(0, 5).State.Fingerprint());
            Assert.AreEqual(PlayOut(1, 5).State.Fingerprint(), PlayOut(1, 5).State.Fingerprint());
            Assert.AreEqual(map, string.Concat(Constantinople().Terrain.Select(t => TerrainRules.ToChar(t))));
        }

        [Test]
        public void NobodyMountedOrGunnedEverStandsOnAWall_AndWavesEnterAwayFromTheWall()
        {
            for (ulong seed = 1; seed <= 3; seed++)
                for (int side = 0; side < 2; side++)
                {
                    var s = BattleSession.Start(Constantinople(), side, Difficulty.Normal, seed);
                    s.BeginBattle();
                    while (s.Phase == BattlePhase.Command)
                    {
                        s.AutoOrderPlayer(); s.EndTurn();
                        foreach (var u in s.State.Units.Where(u => u.OnField))
                            if (TerrainRules.IsWallLine(s.State.Map.TerrainAt(u.Position)))
                                Assert.IsFalse(u.Profile.Mounted || u.Profile.Guns, u.Id + " seed " + seed);
                    }
                }
            var def = Constantinople();
            foreach (var late in def.Units.Where(u => u.Arrives != 0))
                foreach (var h in def.Terrain.Select((t, i) => (t, h: Hex.FromOffset(i % def.Width, i / def.Width))).Where(x => TerrainRules.IsWallLine(x.t)))
                    Assert.Greater(h.h.DistanceTo(late.Position), 2, late.Id);
        }

        [Test]
        public void TheDefendersAiKeepsTheFrontLineOnItsHexes()
        {
            // With the computer in command of the defenders and nobody attacking yet, holdsPosition units do not march out.
            var def = Constantinople();
            var s = BattleSession.Start(def, 1, Difficulty.Normal, 7);
            s.BeginBattle();
            var held = def.Units.Where(u => u.Side == 0 && u.HoldsPosition).ToList();
            Assert.IsNotEmpty(held);
            foreach (var u in held)
            {
                var order = EnemyAI.DecideOne(s.State, s.State.Find(u.Id), false);
                Assert.AreNotEqual(OrderType.Move, order.Type, u.Id);
            }
        }

        [Test]
        public void TextKeepsToTheLedgersWording()
        {
            var def = Constantinople();
            var all = def.Briefing + " " + def.HistorySummary + " " + string.Join(" ", def.Events.Select(e => e.Text)) + " " + def.Sides[0].Name + def.Sides[1].Name;
            foreach (var bad in new[] { "Turks", "infidel", "crusade", "holy war", "barbar", "Christian army", "Muslim army", "coward fled", "heroic" })
                StringAssert.DoesNotContain(bad, all);
            StringAssert.Contains("scaled for play", string.Join(" ", def.Sources));
            StringAssert.Contains("unknown", def.HistorySummary, "Ottoman losses and Constantine's death are stated as unknown");
            StringAssert.Contains("Kerkoporta", def.HistorySummary);
            StringAssert.Contains("disputed", def.HistorySummary, "the cowardice charge is reported as disputed");
            Assert.AreEqual("Ottoman army", def.Sides[1].Name);
            Assert.AreEqual("Defenders of the city", def.Sides[0].Name);
        }
    }
}
