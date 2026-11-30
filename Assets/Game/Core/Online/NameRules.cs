using System.Text;

namespace BattleGame.Core.Online
{
    /// <summary>Display-name checks. The same rules run on the device and in any server-side code.</summary>
    public static class NameRules
    {
        public const int MinLength = 3, MaxLength = 16;

        // Short on purpose: a starting list the owner extends. Matched after folding look-alike digits and removing separators.
        static readonly string[] Blocked =
        {
            "fuck", "shit", "cunt", "nigg", "fagg", "bitch", "whore", "rape", "nazi", "hitler", "admin", "moderator", "refought",
        };

        /// <summary>Returns null when the name is acceptable, otherwise a message to show the player.</summary>
        public static string Check(string name)
        {
            if (name == null) return "Choose a name.";
            string n = name.Trim();
            if (n.Length < MinLength) return "Names need at least " + MinLength + " characters.";
            if (n.Length > MaxLength) return "Names can be at most " + MaxLength + " characters.";
            foreach (char c in n)
                if (!(char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-' || c == '.'))
                    return "Use letters, numbers, spaces and - _ . only.";
            if (n.Contains("  ")) return "Use single spaces only.";
            string folded = Fold(n);
            foreach (var b in Blocked)
                if (folded.Contains(b)) return "That name is not allowed.";
            return null;
        }

        /// <summary>Lower-case, look-alike digits mapped to letters, separators removed.</summary>
        public static string Fold(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in s.ToLowerInvariant())
            {
                switch (ch)
                {
                    case '0': sb.Append('o'); break;
                    case '1': sb.Append('i'); break;
                    case '3': sb.Append('e'); break;
                    case '4': sb.Append('a'); break;
                    case '5': sb.Append('s'); break;
                    case '7': sb.Append('t'); break;
                    case ' ': case '_': case '-': case '.': break;
                    default: sb.Append(ch); break;
                }
            }
            return sb.ToString();
        }

        /// <summary>A friendly default for a new guest, stable for a given player id: "Hoplite 4821".</summary>
        public static string GuestName(string playerId)
        {
            string[] ranks = { "Scout", "Hoplite", "Legionary", "Archer", "Centurion", "Strategos", "Marshal", "Captain" };
            int h = 17;
            foreach (char c in playerId ?? "") h = unchecked(h * 31 + c);
            h &= 0x7fffffff;
            return ranks[h % ranks.Length] + " " + (1000 + (h / ranks.Length) % 9000);
        }
    }
}
