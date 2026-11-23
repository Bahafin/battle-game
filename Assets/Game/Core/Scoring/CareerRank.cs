using System.Collections.Generic;
using BattleGame.Core.Json;

namespace BattleGame.Core.Scoring
{
    /// <summary>
    /// A general's career: the best score for each battle and side, summed into a rank.
    /// Local only in the MVP. Rank names are placeholders until the owner decides them (open item).
    /// </summary>
    public sealed class CareerRecord
    {
        public static readonly string[] RankNames = { "Captain", "Major", "Colonel", "General", "Marshal" };
        /// <summary>Total best score needed for each rank.</summary>
        public static readonly int[] RankThresholds = { 0, 100, 250, 450, 650 };

        readonly Dictionary<string, int> _best = new Dictionary<string, int>();

        static string Key(string battleId, int side) => battleId + ":" + side;

        /// <summary>Records a result. Returns true if it is a new best for that battle and side.</summary>
        public bool Record(string battleId, int side, int score)
        {
            string key = Key(battleId, side);
            if (_best.TryGetValue(key, out int old) && old >= score) return false;
            _best[key] = score;
            return true;
        }

        public int Best(string battleId, int side) => _best.TryGetValue(Key(battleId, side), out int v) ? v : 0;

        public int TotalBest
        {
            get { int t = 0; foreach (var kv in _best) t += kv.Value; return t; }
        }

        public int RankIndex
        {
            get
            {
                int total = TotalBest, rank = 0;
                for (int i = 0; i < RankThresholds.Length; i++) if (total >= RankThresholds[i]) rank = i;
                return rank;
            }
        }

        public string RankName => RankNames[RankIndex];

        public string ToJson()
        {
            var best = new Dictionary<string, object>();
            var keys = new List<string>(_best.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            foreach (var k in keys) best[k] = _best[k];
            return MiniJson.Write(new Dictionary<string, object> { { "version", 1 }, { "best", best } });
        }

        public static CareerRecord FromJson(string json)
        {
            var record = new CareerRecord();
            if (MiniJson.Parse(json) is Dictionary<string, object> root && root.TryGetValue("best", out var b) && b is Dictionary<string, object> best)
                foreach (var kv in best)
                    if (kv.Value is long l) record._best[kv.Key] = (int)l;
            return record;
        }
    }
}
