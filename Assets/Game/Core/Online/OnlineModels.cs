using System;
using System.Collections.Generic;

namespace BattleGame.Core.Online
{
    /// <summary>Classic: no general on either side (the original boards). Commanders: the player led by a general.</summary>
    public enum BoardClass { Classic = 0, Commanders = 1 }

    /// <summary>Which board a result belongs to: one board per battle, side and class.</summary>
    public readonly struct BoardKey : IEquatable<BoardKey>
    {
        /// <summary>Battle ids of the unit-turn variants end with this (vienna_unit); they have boards of their own, on the device only.</summary>
        public const string UnitTurnSuffix = "_unit";
        public readonly string BattleId;
        public readonly int Side;
        public readonly BoardClass Class;

        public BoardKey(string battleId, int side, BoardClass boardClass = BoardClass.Classic) { BattleId = battleId; Side = side; Class = boardClass; }

        /// <summary>Leaderboard id used by the services: letters, digits, underscore only, e.g. "cannae_s0" (Classic) or "cannae_s0_cmd" (Commanders).</summary>
        public string Id => BattleId + "_s" + Side + (Class == BoardClass.Commanders ? "_cmd" : "");

        public bool Equals(BoardKey o) => BattleId == o.BattleId && Side == o.Side && Class == o.Class;
        public override bool Equals(object obj) => obj is BoardKey k && Equals(k);
        public override int GetHashCode() => ((BattleId ?? "").GetHashCode() * 31 + Side) * 31 + (int)Class;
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
        /// <summary>The player's general (Commanders boards), or null for Classic.</summary>
        public string GeneralId;
        /// <summary>The general the AI side fielded, or null.</summary>
        public string AiGeneralId;
        /// <summary>The "general of the week" this game used, or 0 for none.</summary>
        public int WeekId;
        /// <summary>The battle's turn mode ("simultaneous" for every Classic result, "unit-turn" for a unit-turn variant). Set it from the battle definition.</summary>
        public string TurnMode = Data.TurnModes.Simultaneous;

        /// <summary>
        /// Unit-turn results have no online board yet and must never reach a Classic one (their scores are not comparable). Returns false with the reason
        /// when this result may not be posted to the shared boards; the personal board on the device still keeps it.
        /// </summary>
        public bool CanPostOnline(out string reason)
        {
            reason = TurnMode == Data.TurnModes.UnitTurn ? "Unit-turn results have no online board." : null;
            return reason == null;
        }

        int _gameVersion;
        /// <summary>Format version: 1 for Classic submissions (unchanged), 2 once a general is involved.</summary>
        public int GameVersion
        {
            get => _gameVersion != 0 ? _gameVersion : GeneralId != null ? 2 : 1;
            set => _gameVersion = value;
        }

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
