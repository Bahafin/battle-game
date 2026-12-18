using System;
using System.Collections.Generic;

namespace BattleGame.Core.Online
{
    /// <summary>
    /// What the game talks to. Every finished battle goes to the local board at once, then to the shared board if
    /// one is available; if delivery fails the result waits in a queue and is retried (call Flush on app start,
    /// after sign-in, and when the network comes back). The game never waits on the network.
    /// </summary>
    public sealed class OnlineService
    {
        readonly LocalScoreBoard _local;
        IScoreService _remote;
        bool _flushing;

        public OnlineService(LocalScoreBoard local, IScoreService remote = null)
        {
            _local = local ?? throw new ArgumentNullException(nameof(local));
            _remote = remote;
        }

        /// <summary>The board a game belongs to: Commanders when the player led with a general, otherwise Classic.</summary>
        public static BoardKey BoardFor(string battleId, int side, string generalId) =>
            new BoardKey(battleId, side, generalId != null ? BoardClass.Commanders : BoardClass.Classic);

        public LocalScoreBoard Local => _local;
        public bool HasRemote => _remote != null;

        /// <summary>Attach (or detach with null) the shared board, e.g. once sign-in has finished.</summary>
        public void SetRemote(IScoreService remote)
        {
            _remote = remote;
            Flush();
        }

        /// <summary>Returns true if this is a new personal best.</summary>
        public bool Report(ScoreSubmission s)
        {
            // A unit-turn result stays on this device, on a unit-turn board only: it never enters a Classic personal best and is never queued or sent.
            if (!s.CanPostOnline(out _)) return s.Board.BattleId.EndsWith(BoardKey.UnitTurnSuffix) && _local.Record(s);
            bool best = _local.Record(s);
            _local.Enqueue(s);
            Flush();
            return best;
        }

        public void Flush()
        {
            if (_remote == null || _flushing || _local.Pending.Count == 0) return;
            _flushing = true;
            DeliverFrom(0);
        }

        // A result that fails (e.g. its board does not exist yet) stays queued but must not block the ones behind it.
        void DeliverFrom(int index)
        {
            if (_remote == null || index >= _local.Pending.Count) { _flushing = false; return; }
            var next = _local.Pending[index];
            _remote.Submit(next, ok =>
            {
                if (ok) { _local.Dequeue(next); DeliverFrom(index); }
                else DeliverFrom(index + 1);
            });
        }

        /// <summary>Shared board if available, falling back to the device board with an explanation.</summary>
        public void Fetch(BoardKey board, int limit, Action<List<BoardRow>, string> done)
        {
            if (_remote == null)
            {
                _local.Fetch(board, limit, (rows, e) => done(rows, "Offline: showing your best results on this device."));
                return;
            }
            _remote.Fetch(board, limit, (rows, err) =>
            {
                if (err != null || rows == null)
                    _local.Fetch(board, limit, (lrows, e) => done(lrows, "Could not reach the leaderboard: showing this device only."));
                else done(rows, null);
            });
        }
    }
}
