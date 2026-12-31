using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BattleGame.Core.Rules;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>One piece of a manual page: a paragraph of rich text, or a table of cells.</summary>
    public sealed class ManualBlock
    {
        public string Text;               // paragraph (null for a table)
        public List<string[]> Rows;       // table rows, first row is the header (null for a paragraph)
        public string[] CompactHeader;    // for a rating table: 2-3 letter column heads used on a narrow screen (null otherwise)
    }

    /// <summary>
    /// The pages of the in-game Manual. The text is docs/design/manual-content.md (copied to Resources/Manual/manual-pages.txt; a test keeps the copy
    /// in step). Every {{ path }} token is replaced at runtime with RulesReference.Lookup(path), so the numbers are the live rules. The what-beats-what
    /// tables and the movement-points sentence are generated from RulesReference.Units(), so new unit profiles appear without editing the text.
    /// </summary>
    public static class ManualContent
    {
        sealed class Page { public string Title; public List<ManualBlock> Blocks = new List<ManualBlock>(); }

        static List<Page> _pages;
        static readonly Regex Token = new Regex(@"\{\{\s*([^}]+?)\s*\}\}", RegexOptions.Compiled);
        static readonly Regex Bold = new Regex(@"\*\*(.+?)\*\*", RegexOptions.Compiled);

        public static int Count { get { Load(); return _pages.Count; } }
        public static string Title(int page) { Load(); return _pages[page].Title; }
        public static List<ManualBlock> Blocks(int page) { Load(); return _pages[page].Blocks; }

        /// <summary>Test hook: parse the given source instead of the Resources copy.</summary>
        public static void Reset(string source = null) { _pages = null; _source = source; }
        static string _source;

        static void Load()
        {
            if (_pages != null) return;
            string text = _source;
            if (text == null)
            {
                var asset = Resources.Load<TextAsset>("Manual/manual-pages");
                text = asset != null ? asset.text : "## 1. Manual\n\nThe manual text is missing from this build.";
            }
            _pages = Parse(text);
        }

        public static List<string> Problems = new List<string>();

        static List<Page> Parse(string text)
        {
            var pages = new List<Page>();
            Page cur = null;
            var para = new StringBuilder();
            List<string[]> table = null;
            var lines = text.Replace("\r\n", "\n").Split('\n');

            void FlushPara()
            {
                if (para.Length > 0 && cur != null) cur.Blocks.Add(new ManualBlock { Text = Render(para.ToString().TrimEnd('\n')) });
                para.Length = 0;
            }
            void FlushTable()
            {
                if (table != null && cur != null)
                {
                    var generated = Generated(table);
                    cur.Blocks.Add(generated ?? new ManualBlock { Rows = table.ConvertAll(r => Array.ConvertAll(r, Render)) });
                }
                table = null;
            }

            foreach (var raw in lines)
            {
                string line = raw.TrimEnd();
                if (line.StartsWith("> Live")) continue;               // notes for the UI, not for players
                var h = Regex.Match(line, @"^##\s+(?:\d+\.\s*)?(.+)$");
                if (h.Success) { FlushPara(); FlushTable(); cur = new Page { Title = h.Groups[1].Value.Trim() }; pages.Add(cur); continue; }
                if (cur == null) continue;
                if (line.StartsWith("|"))
                {
                    FlushPara();
                    if (Regex.IsMatch(line, @"^\|[\s\-:|]+\|?$")) continue;     // the --- separator row
                    if (table == null) table = new List<string[]>();
                    var cells = line.Trim('|').Split('|');
                    for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
                    table.Add(cells);
                    continue;
                }
                FlushTable();
                if (line.Length == 0) { FlushPara(); continue; }
                string bullet = Regex.Replace(line, @"^-\s+", "• ");
                if (para.Length > 0) para.Append('\n');
                para.Append(bullet);
                // a bullet or numbered line is its own block so the page breathes
                if (bullet.StartsWith("• ") || Regex.IsMatch(bullet, @"^\d+\.\s")) FlushPara();
            }
            FlushPara(); FlushTable();
            return pages;
        }

        /// <summary>Tokens, then bold markers to rich text; a paragraph that lists movement points is rebuilt from the unit list.</summary>
        static string Render(string s)
        {
            if (s.StartsWith("Each formation has movement points"))
            {
                var sb = new StringBuilder("Each formation has movement points to spend each turn: ");
                var units = RulesReference.Units();
                for (int i = 0; i < units.Count; i++)
                    sb.Append(i > 0 ? (i == units.Count - 1 ? " and " : ", ") : "").Append(units[i].Name.ToLowerInvariant()).Append(' ').Append(units[i].MovePoints);
                sb.Append(". Every formation can always move at least {{minHexesPerTurn}} hex.");
                s = sb.ToString();
            }
            s = Token.Replace(s, m => Resolve(m.Groups[1].Value));
            return Bold.Replace(s, "<b>$1</b>");
        }

        static string Resolve(string path)
        {
            object v = null;
            try { v = RulesReference.Lookup(path); } catch (Exception) { }
            if (v == null) { Problems.Add(path); return "?"; }
            if (v is string str)
            {
                if (path.EndsWith(".rating")) return Rating(str);
                return str;
            }
            return Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
        }

        static string Rating(string r) => r == "strong" ? S.T("manual.rating.strong") : r == "weak" ? S.T("manual.rating.weak") : S.T("manual.rating.even");

        /// <summary>A what-beats-what table written for four unit types becomes one built from every unit in the rules.</summary>
        static ManualBlock Generated(List<string[]> table)
        {
            string first = null;
            foreach (var row in table) foreach (var c in row) if (first == null && c.Contains("{{matchups.")) first = c;
            if (first == null) return null;
            string kind = first.Contains(".chargeFlank.") ? "chargeFlank" : first.Contains(".chargeRear.") ? "chargeRear" : first.Contains(".rear.") ? "rear" : first.Contains(".flank.") ? "flank" : "front";
            var units = RulesReference.Units();
            var rows = new List<string[]>();
            var head = new string[units.Count + 1];
            head[0] = "";
            for (int j = 0; j < units.Count; j++) head[j + 1] = Short(units[j].Name);
            rows.Add(head);
            foreach (var a in units)
            {
                var row = new string[units.Count + 1];
                row[0] = Short(a.Name);
                for (int j = 0; j < units.Count; j++) row[j + 1] = Resolve("matchups." + a.Id + "." + units[j].Id + "." + kind + ".rating");
                rows.Add(row);
            }
            var compact = new string[units.Count + 1];
            compact[0] = "";
            for (int j = 0; j < units.Count; j++) compact[j + 1] = Abbrev(units[j].Id, units[j].Name);
            return new ManualBlock { Rows = rows, CompactHeader = compact };
        }

        static string Abbrev(string id, string name)
        {
            switch (id)
            {
                case "infantry": return "In";
                case "heavy_infantry": return "Hv";
                case "cavalry": return "Ca";
                case "ranged": return "Rg";
                case "musketeers": return "Mu";
                case "pike_shot": return "PS";
                case "artillery": return "Ar";
                case "horse_archers": return "HA";
                case "line": return "Ln";
                case "elephants": return "El";
                default: return name.Length > 3 ? name.Substring(0, 3) : name;
            }
        }

        static string Short(string name)
        {
            switch (name)
            {
                case "Heavy infantry": return "Heavy inf.";
                case "Pike shot": case "Pike and shot": return "Pike+shot";
                case "Horse archers": return "Horse arch.";
                case "Musketeers": return "Muskets";
                default: return name;
            }
        }
    }
}
