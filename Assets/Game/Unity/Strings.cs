using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Every player-facing sentence of the interface lives in one table, Resources/Strings/en.txt (key = text, one per line,
    /// "\n" for a line break, "#" starts a comment). The view asks S.T("key") for plain text and S.F("key", args) for text with
    /// {0}, {1}... holes. A translation is another file with the same keys (Strings/fr.txt, ...) chosen by S.Load("fr").
    /// A missing key shows as [key] and is logged once; the edit-mode tests fail if any key used in code is missing.
    /// Battle texts (briefings, objectives, history) are not here: they live in each battle's JSON file.
    /// </summary>
    public static class S
    {
        static Dictionary<string, string> _table;
        static readonly HashSet<string> _reported = new HashSet<string>();
        public static string Language { get; private set; } = "en";

        /// <summary>Loads a language file from Resources/Strings. Falls back to English for any key it lacks.</summary>
        public static void Load(string language)
        {
            var english = ParseText(Resources.Load<TextAsset>("Strings/en")?.text);
            var table = new Dictionary<string, string>(english);
            if (language != "en")
            {
                var other = ParseText(Resources.Load<TextAsset>("Strings/" + language)?.text);
                foreach (var kv in other) table[kv.Key] = kv.Value;
            }
            _table = table;
            Language = language;
        }

        /// <summary>Plain text for a key.</summary>
        public static string T(string key)
        {
            if (_table == null) Load("en");
            if (_table.TryGetValue(key, out var text)) return text;
            if (_reported.Add(key)) Debug.LogWarning("Missing string key: " + key);
            return "[" + key + "]";
        }

        /// <summary>Text with {0}, {1}... filled in. Numbers use the invariant culture so a table never changes with the device.</summary>
        public static string F(string key, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, T(key), args);
        }

        public static bool Has(string key)
        {
            if (_table == null) Load("en");
            return _table.ContainsKey(key);
        }

        /// <summary>Parses the table format. Pure, so the tests can use it on any text.</summary>
        public static Dictionary<string, string> ParseText(string text)
        {
            var d = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(text)) return d;
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;
                int eq = line.IndexOf(" = ", StringComparison.Ordinal);
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 3).Replace("\\n", "\n");
                d[key] = value;
            }
            return d;
        }
    }
}
