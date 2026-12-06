using System;
using System.Collections.Generic;
using System.Globalization;
using BattleGame.Core.Json;

namespace BattleGame.Core.Online
{
    /// <summary>
    /// The on-device board: the player's best results per battle and side, plus a queue of results
    /// not yet delivered to the shared board. Works with no network and no account.
    /// The platform layer saves ToJson() after every change and loads it with FromJson().
    /// </summary>
    public sealed class LocalScoreBoard : IScoreService
    {
        public const int KeepPerBoard = 20;
        public const int KeepPending = 50;

        readonly Dictionary<string, List<long>> _best = new Dictionary<string, List<long>>();
        readonly List<ScoreSubmission> _pending = new List<ScoreSubmission>();

        public string PlayerName = "You";
        public bool IsOnline => false;
        public IReadOnlyList<ScoreSubmission> Pending => _pending;
        public event Action Changed;

        public void Submit(ScoreSubmission s, Action<bool> done)
        {
            Record(s);
            done?.Invoke(true);
        }

        /// <summary>Stores the result; returns true if it is a new personal best for the board.</summary>
        public bool Record(ScoreSubmission s)
        {
            if (!_best.TryGetValue(s.Board.Id, out var list)) _best[s.Board.Id] = list = new List<long>();
            long v = s.RankValue;
            bool best = list.Count == 0 || v > list[0];
            list.Add(v);
            list.Sort((a, b) => b.CompareTo(a));
            if (list.Count > KeepPerBoard) list.RemoveRange(KeepPerBoard, list.Count - KeepPerBoard);
            Changed?.Invoke();
            return best;
        }

        public bool TryBest(BoardKey board, out long rankValue)
        {
            rankValue = 0;
            if (!_best.TryGetValue(board.Id, out var l) || l.Count == 0) return false;
            rankValue = l[0];
            return true;
        }

        public void Fetch(BoardKey board, int limit, Action<List<BoardRow>, string> done)
        {
            var rows = new List<BoardRow>();
            if (_best.TryGetValue(board.Id, out var l))
                for (int i = 0; i < l.Count && i < limit; i++)
                    rows.Add(new BoardRow { Rank = i + 1, PlayerId = "local", PlayerName = PlayerName, RankValue = l[i], IsYou = true });
            done?.Invoke(rows, null);
        }

        // ---- queue of results to deliver to the shared board ----

        public void Enqueue(ScoreSubmission s)
        {
            _pending.Add(s);
            if (_pending.Count > KeepPending) _pending.RemoveAt(0);
            Changed?.Invoke();
        }

        public void Dequeue(ScoreSubmission s)
        {
            if (_pending.Remove(s)) Changed?.Invoke();
        }

        public void Clear()
        {
            _best.Clear();
            _pending.Clear();
            Changed?.Invoke();
        }

        // ---- persistence ----

        public string ToJson()
        {
            var best = new Dictionary<string, object>();
            foreach (var kv in _best)
            {
                var vals = new List<object>();
                foreach (var v in kv.Value) vals.Add(v);
                best[kv.Key] = vals;
            }
            var pending = new List<object>();
            foreach (var p in _pending)
            {
                var item = new Dictionary<string, object>
                {
                    { "battle", p.Board.BattleId }, { "side", p.Board.Side }, { "score", p.Score }, { "turns", p.Turns },
                    { "seed", p.Seed.ToString(CultureInfo.InvariantCulture) }, { "v", p.GameVersion },
                };
                // Only written when set, so a Classic entry keeps its old shape.
                if (p.Board.Class == BoardClass.Commanders) item["class"] = "cmd";
                if (p.GeneralId != null) item["general"] = p.GeneralId;
                if (p.AiGeneralId != null) item["aiGeneral"] = p.AiGeneralId;
                if (p.WeekId != 0) item["week"] = p.WeekId;
                pending.Add(item);
            }
            return MiniJson.Write(new Dictionary<string, object> { { "version", 1 }, { "best", best }, { "pending", pending } });
        }

        public static LocalScoreBoard FromJson(string json)
        {
            var b = new LocalScoreBoard();
            if (string.IsNullOrEmpty(json)) return b;
            try
            {
                if (!(MiniJson.Parse(json) is Dictionary<string, object> root)) return b;
                if (root.TryGetValue("best", out var bo) && bo is Dictionary<string, object> bd)
                    foreach (var kv in bd)
                        if (kv.Value is List<object> vals)
                        {
                            var list = new List<long>();
                            foreach (var v in vals) if (v is long l) list.Add(l);
                            list.Sort((x, y) => y.CompareTo(x));
                            if (list.Count > KeepPerBoard) list.RemoveRange(KeepPerBoard, list.Count - KeepPerBoard);
                            b._best[kv.Key] = list;
                        }
                if (root.TryGetValue("pending", out var po) && po is List<object> pl)
                    foreach (var item in pl)
                        if (item is Dictionary<string, object> d && d.TryGetValue("battle", out var bt) && bt is string bid
                            && d.TryGetValue("side", out var sd) && sd is long side
                            && d.TryGetValue("score", out var sc) && sc is long score
                            && d.TryGetValue("turns", out var tu) && tu is long turns)
                        {
                            ulong seed = 0;
                            if (d.TryGetValue("seed", out var sdv) && sdv is string ss) ulong.TryParse(ss, NumberStyles.None, CultureInfo.InvariantCulture, out seed);
                            var cls = d.TryGetValue("class", out var cv) && cv is string cs && cs == "cmd" ? BoardClass.Commanders : BoardClass.Classic;
                            var sub = new ScoreSubmission { Board = new BoardKey(bid, (int)side, cls), Score = (int)score, Turns = (int)turns, Seed = seed };
                            if (d.TryGetValue("general", out var gv) && gv is string gs) sub.GeneralId = gs;
                            if (d.TryGetValue("aiGeneral", out var av) && av is string ags) sub.AiGeneralId = ags;
                            if (d.TryGetValue("week", out var wv) && wv is long wl) sub.WeekId = (int)wl;
                            if (d.TryGetValue("v", out var vv) && vv is long vl && vl > 0) sub.GameVersion = (int)vl;
                            b._pending.Add(sub);
                        }
            }
            catch (JsonException) { /* a damaged file starts a fresh board rather than crashing the game */ }
            return b;
        }
    }
}
