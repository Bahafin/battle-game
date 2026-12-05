using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BattleGame.Core.AI;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>
    /// E1 golden: the four ancient battles must stay bit-identical while the engine grows (era work), so live
    /// leaderboard scores such as cannae_s0 stay valid. GoldenData.Lines was recorded on the engine before the
    /// era changes; every line is one seeded run: battle|mode|side|seed|winner|score|turns|fingerprint hash.
    /// To re-record (only when an ancient rule change is intended), run RecordGolden explicitly.
    /// </summary>
    public class GoldenTests
    {
        public static readonly string[] Battles = { "cannae", "thermopylae", "marathon", "leuctra" };
        public static readonly string[] Modes = { "ai", "turtle", "counter", "greedy", "scripted", "cadet" };
        public const int Seeds = 12;

        [Test]
        public void AncientBattlesAreBitIdentical()
        {
            var expected = GoldenData.Lines;
            var actual = Record();
            Assert.AreEqual(expected.Length, actual.Count, "number of golden runs");
            var diffs = new List<string>();
            for (int i = 0; i < expected.Length; i++)
                if (expected[i] != actual[i]) diffs.Add("expected " + expected[i] + "\n     got " + actual[i]);
            Assert.IsEmpty(diffs, diffs.Count + " golden runs changed:\n" + string.Join("\n", diffs.Take(10)));
        }

        [Test, Explicit("Rewrites GoldenData.cs; run only when an ancient rule change is intended")]
        public void RecordGolden()
        {
            var lines = Record();
            var sb = new StringBuilder();
            sb.AppendLine("namespace BattleGame.Core.Tests");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>Recorded by GoldenTests.RecordGolden. Do not edit by hand.</summary>");
            sb.AppendLine("    public static class GoldenData");
            sb.AppendLine("    {");
            sb.AppendLine("        public static readonly string[] Lines =");
            sb.AppendLine("        {");
            foreach (var l in lines) sb.AppendLine("            \"" + l + "\",");
            sb.AppendLine("        };");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            string dir = TestContext.CurrentContext.TestDirectory;
            string path = null;
            for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "Assets", "Game", "Tests", "EditMode", "GoldenData.cs");
                if (Directory.Exists(Path.GetDirectoryName(p))) { path = p; break; }
            }
            Assert.IsNotNull(path, "could not find Assets/Game/Tests/EditMode");
            File.WriteAllText(path, sb.ToString().Replace("\r\n", "\n"));
            TestContext.WriteLine("Wrote " + lines.Count + " lines to " + path);
        }

        public static List<string> Record()
        {
            var lines = new List<string>();
            foreach (var id in Battles)
            {
                var json = TestBattles.ReadBattleJson(id);
                foreach (var mode in Modes)
                    for (int side = 0; side < 2; side++)
                        for (int seed = 1; seed <= Seeds; seed++)
                        {
                            var def = Data.BattleLoader.FromJson(json);
                            var s = Run(def, mode, side, (ulong)seed);
                            var r = s.GetResult();
                            lines.Add(id + "|" + mode + "|" + side + "|" + seed + "|" + r.Winner + "|" + r.Score.Total + "|" + r.TurnsPlayed + "|" + Fnv(s.State.Fingerprint()));
                        }
            }
            return lines;
        }

        static BattleSession Run(Data.BattleDefinition def, string mode, int side, ulong seed)
        {
            var s = BattleSession.Start(def, side, mode == "cadet" ? Difficulty.Cadet : Difficulty.Normal, seed);
            s.BeginBattle();
            for (int guard = 0; guard < 50 && s.Phase == BattlePhase.Command; guard++)
            {
                switch (mode)
                {
                    case "ai":
                    case "cadet": s.AutoOrderPlayer(); break;
                    case "turtle": break;
                    case "scripted": foreach (var o in EnemyAI.Decide(s.State, side)) s.TryIssueOrder(o, out _); break;
                    case "counter":
                        foreach (var o in EnemyAI.Decide(s.State, side, false))
                            if (o.Type != OrderType.Move) s.TryIssueOrder(o, out _);
                        break;
                    default: foreach (var o in EnemyAI.Decide(s.State, side, false)) s.TryIssueOrder(o, out _); break;
                }
                s.EndTurn();
            }
            return s;
        }

        /// <summary>FNV-1a 64-bit: stable across runtimes (string.GetHashCode is not).</summary>
        public static string Fnv(string text)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in text) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16");
        }
    }
}
