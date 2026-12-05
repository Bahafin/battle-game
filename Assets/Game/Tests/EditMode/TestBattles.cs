using System.Collections.Generic;
using System.IO;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Helpers: load the real battle files, or build tiny battles in code to test one rule at a time.</summary>
    public static class TestBattles
    {
        public static string ReadBattleJson(string id)
        {
            var candidates = new[]
            {
                Path.Combine(TestContext.CurrentContext.TestDirectory, "Battles", id + ".json"), // dotnet test
                Path.Combine("Assets", "Game", "Resources", "Battles", id + ".json"),            // Unity editor (cwd = project root)
            };
            foreach (var p in candidates) if (File.Exists(p)) return File.ReadAllText(p);
            Assert.Fail("Battle file not found: " + id);
            return null;
        }

        public static BattleDefinition Cannae() => BattleLoader.FromJson(ReadBattleJson("cannae"));

        /// <summary>An open 9x9 field with no units. Side 0 home is south, side 1 north.</summary>
        public static BattleDefinition Field(int width = 9, int height = 9)
        {
            var def = new BattleDefinition
            {
                Id = "test",
                Name = "Test field",
                MaxTurns = 10,
                Width = width,
                Height = height,
                Terrain = new Terrain[width * height],
                HistoricalWinner = 0,
                HistorySummary = "Test",
            };
            def.Sources.Add("Test");
            for (int i = 0; i < 2; i++)
            {
                def.Sides[i] = new SideDefinition
                {
                    Index = i,
                    Name = i == 0 ? "South" : "North",
                    Commander = "Test",
                    HistoricallyWon = i == 0,
                    HomeEdge = i == 0 ? "south" : "north",
                    Weights = new ScoreWeights { Objective = 35, Casualties = 20, Tempo = 15, Survival = 10, Flair = 20 },
                    Deployment = new DeploymentZone { MinCol = 0, MaxCol = width - 1, MinRow = 0, MaxRow = height - 1 },
                    Historical = new HistoricalOutcome { LossPermille = 300, ObjectivePermille = 1000, SavedPermille = 700, TurnsSurvived = 10 },
                };
                def.Sides[i].Objectives.Add(new ObjectiveDefinition { Type = ObjectiveType.BreakEnemy, Target = 700 });
            }
            return def;
        }

        public static UnitDefinition Unit(BattleDefinition def, string id, int side, UnitType type, int col, int row, int facing, int strength = 5000, int morale = 80)
        {
            var u = new UnitDefinition { Id = id, Name = id, Side = side, Type = type, Position = Hex.FromOffset(col, row), Facing = facing, Strength = strength, Morale = morale };
            def.Units.Add(u);
            return u;
        }

        public static UnitDefinition Unit(BattleDefinition def, string id, int side, UnitProfile profile, int col, int row, int facing, int strength = 5000, int morale = 80, int quality = 100)
        {
            var u = Unit(def, id, side, profile.Class, col, row, facing, strength, morale);
            u.Profile = profile;
            u.Quality = quality;
            return u;
        }

        public static void SetTerrain(BattleDefinition def, int col, int row, Terrain t) => def.Terrain[row * def.Width + col] = t;

        public static BattleState State(BattleDefinition def, ulong seed = 1, int playerSide = 0, Difficulty difficulty = Difficulty.Normal) =>
            new BattleState(def, playerSide, difficulty, seed);

        public static List<BattleEvent> Log() => new List<BattleEvent>();
    }
}
