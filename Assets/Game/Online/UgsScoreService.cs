using System;
using System.Collections.Generic;
using BattleGame.Core.Online;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;

namespace BattleGame.Online
{
    /// <summary>
    /// Unity Leaderboards behind IScoreService. One board per battle and side (ids like "cannae_s0", defined in
    /// ugs/leaderboards). Boards keep each player's best value and sort descending, so ScoreSubmission.RankValue
    /// (score, then fewer turns) is submitted as is.
    /// </summary>
    public sealed class UgsScoreService : IScoreService
    {
        readonly UgsAccountService _account;

        public UgsScoreService(UgsAccountService account) { _account = account; }

        public bool IsOnline => true;

        public async void Submit(ScoreSubmission s, Action<bool> done)
        {
            if (!_account.Ready) { done?.Invoke(false); return; }
            try
            {
                await LeaderboardsService.Instance.AddPlayerScoreAsync(s.Board.Id, (double)s.RankValue);
                done?.Invoke(true);
            }
            catch (Exception) { done?.Invoke(false); }
        }

        public async void Fetch(BoardKey board, int limit, Action<List<BoardRow>, string> done)
        {
            if (!_account.Ready) { done?.Invoke(null, "offline"); return; }
            try
            {
                var rows = new List<BoardRow>();
                string me = AuthenticationService.Instance.PlayerId;
                var page = await LeaderboardsService.Instance.GetScoresAsync(board.Id, new GetScoresOptions { Offset = 0, Limit = limit });
                bool haveMe = false;
                foreach (var e in page.Results)
                {
                    bool you = e.PlayerId == me;
                    haveMe |= you;
                    rows.Add(ToRow(e.Rank, e.PlayerId, e.PlayerName, e.Score, you));
                }
                if (!haveMe)
                {
                    try
                    {
                        var mine = await LeaderboardsService.Instance.GetPlayerScoreAsync(board.Id);
                        rows.Add(ToRow(mine.Rank, mine.PlayerId, mine.PlayerName, mine.Score, true));
                    }
                    catch (Exception) { /* the player has no score on this board yet */ }
                }
                done?.Invoke(rows, null);
            }
            catch (Exception) { done?.Invoke(null, "unreachable"); }
        }

        static BoardRow ToRow(int zeroBasedRank, string id, string name, double score, bool you) => new BoardRow
        {
            Rank = zeroBasedRank + 1,
            PlayerId = id,
            PlayerName = UgsAccountService.Clean(name),
            RankValue = (long)score,
            IsYou = you,
        };
    }
}
