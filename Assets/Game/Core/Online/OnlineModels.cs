using System;
using System.Collections.Generic;

namespace BattleGame.Core.Online
{
    /// <summary>Which board a result belongs to: one board per battle and side.</summary>
    public readonly struct BoardKey : IEquatable<BoardKey>
    {
        public readonly string BattleId;
        public readonly int Side;

        public BoardKey(string battleId, int side) { BattleId = battleId; Side = side; }

        /// <summary>Leaderboard id used by the services: letters, digits, underscore only, e.g. "cannae_s0".</summary>
        public string Id => BattleId + "_s" + Side;

        public bool Equals(BoardKey o) => BattleId == o.BattleId && Side == o.Side;
        public override bool Equals(object obj) => obj is BoardKey k && Equals(k);
        public override int GetHashCode() => (BattleId ?? "").GetHashCode() * 31 + Side;
        public override string ToString() => Id;
    }

    /// <summary>One finished battle, as submitted to a board.</summary>
    public sealed class ScoreSubmission
    {
        public BoardKey Board;
        /// <summary>Score out of 100 from the Scorer.</summary>
        public int Score;
        public int Turns;
        public ulong Seed;
        public int GameVersion = 1;

        /// <summary>
        /// The single number boards sort by, higher is better: the score, then fewer turns as the tiebreak.
        /// Score 74 in 6 turns gives 7493; in 9 turns, 7490.
        /// </summary>
        public long RankValue => ToRankValue(Score, Turns);

        public static long ToRankValue(int score, int turns)
        {
            if (score < 0) score = 0;
            if (score > 100) score = 100;
            int t = turns < 0 ? 0 : turns > 99 ? 99 : turns;
            return score * 100L + (99 - t);
        }

        public static int ScoreOf(long rankValue) => (int)(rankValue / 100);
        public static int TurnsOf(long rankValue) => 99 - (int)(rankValue % 100);
    }

    public sealed class BoardRow
    {
        public int Rank;          // 1 = best
        public string PlayerId;
        public string PlayerName;
        public long RankValue;
        public bool IsYou;
        public int Score => ScoreSubmission.ScoreOf(RankValue);
        public int Turns => ScoreSubmission.TurnsOf(RankValue);
    }

    public enum AccountKind { None, Guest, Apple }

    public sealed class AccountInfo
    {
        public AccountKind Kind;
        public string PlayerId;
        public string DisplayName;
        public bool SignedIn => Kind != AccountKind.None;
    }

    public enum LinkOutcome
    {
        Linked,
        /// <summary>The Apple account already belongs to another player here. Offer to switch to it (the guest progress stays on this device).</summary>
        AlreadyLinkedElsewhere,
        Cancelled,
        Unavailable,
        Failed,
    }

    /// <summary>Who the player is. Guest first; Sign in with Apple is linked on top so scores survive a new phone.</summary>
    public interface IAccountService
    {
        AccountInfo Current { get; }
        bool AppleAvailable { get; }
        /// <summary>Creates or restores the guest account. Never throws; offline gives a local-only account.</summary>
        void SignInAsGuest(Action<AccountInfo> done);
        void LinkApple(Action<LinkOutcome> done);
        /// <summary>Switch to the Apple account that was already linked elsewhere (after AlreadyLinkedElsewhere).</summary>
        void SwitchToApple(Action<LinkOutcome> done);
        /// <summary>Checks the name with NameRules first, then stores it. The callback gets an error message or null.</summary>
        void SetDisplayName(string name, Action<string> done);
        /// <summary>Required by App Store guideline 5.1.1(v): deletes the account and its scores. The callback gets an error message or null.</summary>
        void DeleteAccount(Action<string> done);
        void SignOut();
    }

    public interface IScoreService
    {
        /// <summary>True when the board is shared with other players, false for the on-device board.</summary>
        bool IsOnline { get; }
        void Submit(ScoreSubmission s, Action<bool> done);
        /// <summary>Top rows plus the player's own row if they are outside the top.</summary>
        void Fetch(BoardKey board, int limit, Action<List<BoardRow>, string> done);
    }
}
