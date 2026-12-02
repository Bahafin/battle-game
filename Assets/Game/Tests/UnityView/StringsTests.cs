using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace BattleGame.UnityView.Tests
{
    /// <summary>The string table (Resources/Strings/en.txt) and the code that uses it must agree.</summary>
    public class StringsTests
    {
        static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        static string TablePath => Path.Combine(ProjectRoot, "Assets/Game/Resources/Strings/en.txt");

        static Dictionary<string, string> Table() => S.ParseText(File.ReadAllText(TablePath));

        /// <summary>Every S.T("key") and S.F("key", ...) in the view code, with the file it is in.</summary>
        static List<(string key, bool format, string file)> KeysInCode()
        {
            var result = new List<(string, bool, string)>();
            var rx = new Regex(@"\bS\.(T|F)\(\s*""([^""]+)""");
            foreach (var path in Directory.GetFiles(Path.Combine(ProjectRoot, "Assets/Game/Unity"), "*.cs", SearchOption.AllDirectories))
            {
                if (path.EndsWith("Strings.cs")) continue;
                foreach (Match m in rx.Matches(File.ReadAllText(path)))
                    result.Add((m.Groups[2].Value, m.Groups[1].Value == "F", Path.GetFileName(path)));
            }
            return result;
        }

        [Test]
        public void TableFile_Exists_AndIsNotEmpty()
        {
            Assert.IsTrue(File.Exists(TablePath), TablePath);
            Assert.Greater(Table().Count, 100);
        }

        [Test]
        public void EveryKeyUsedInCode_IsInTheTable()
        {
            var table = Table();
            var missing = new List<string>();
            foreach (var (key, _, file) in KeysInCode())
                if (!table.ContainsKey(key)) missing.Add(key + " (" + file + ")");
            Assert.IsEmpty(missing, "keys used in code but missing from en.txt:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EveryKeyInTheTable_IsUsedInCode()
        {
            var used = new HashSet<string>();
            foreach (var (key, _, _) in KeysInCode()) used.Add(key);
            // a key can also be passed around as a plain string literal (for example OrderAdvice.ReasonKey)
            var all = new System.Text.StringBuilder();
            foreach (var path in Directory.GetFiles(Path.Combine(ProjectRoot, "Assets/Game/Unity"), "*.cs", SearchOption.AllDirectories)) all.Append(File.ReadAllText(path));
            string allText = all.ToString();
            var unused = new List<string>();
            foreach (var key in Table().Keys) if (!used.Contains(key) && !allText.Contains("\"" + key + "\"")) unused.Add(key);
            Assert.IsEmpty(unused, "keys in en.txt that no code uses (delete them or use them):\n" + string.Join("\n", unused));
        }

        [Test]
        public void NoDuplicateKeys_InTheFile()
        {
            var seen = new HashSet<string>();
            var dupes = new List<string>();
            foreach (var line in File.ReadAllLines(TablePath))
            {
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf(" = ");
                if (eq <= 0) { Assert.Fail("not a 'key = text' line: " + line); }
                string key = line.Substring(0, eq);
                if (!seen.Add(key)) dupes.Add(key);
            }
            Assert.IsEmpty(dupes);
        }

        [Test]
        public void FormatKeys_HaveHoles_AndPlainKeysDoNot()
        {
            var table = Table();
            var formatKeys = new HashSet<string>();
            var plainKeys = new HashSet<string>();
            foreach (var (key, format, _) in KeysInCode()) (format ? formatKeys : plainKeys).Add(key);
            foreach (var key in formatKeys)
                if (table.TryGetValue(key, out var v)) Assert.IsTrue(v.Contains("{0}"), key + " is used with S.F but has no {0}");
            foreach (var key in plainKeys)
                if (table.TryGetValue(key, out var v)) Assert.IsFalse(Regex.IsMatch(v, @"\{\d\}"), key + " is used with S.T but has a {0}-style hole");
        }

        [Test]
        public void Parse_HandlesCommentsEscapesAndBlankLines()
        {
            var d = S.ParseText("# comment\n\na.b = Hello" + (char)92 + "nWorld\r\nc = x = y\n");
            Assert.AreEqual("Hello\nWorld", d["a.b"]);
            Assert.AreEqual("x = y", d["c"]);
            Assert.AreEqual(2, d.Count);
        }

        [Test]
        public void F_FillsHoles_WithTheInvariantCulture()
        {
            S.Load("en");
            Assert.AreEqual("Turn 3 of 12: your orders", S.F("status.your_orders", 3, 12));
            Assert.AreEqual("[no.such.key]", S.T("no.such.key"));
        }
    }
}
