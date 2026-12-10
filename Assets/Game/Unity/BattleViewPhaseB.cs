using System.Collections.Generic;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Phase B map badges (docs/design/era-phase-b-notes.md section 4): reinforcements are hidden until they arrive and marked "Arrives T4" at the hex
    /// they will enter; a locked unit says "Held to T3"; a line unit that is, or would be, in square says "SQUARE"; a unit the computer never moves (holdsPosition) says "HOLDS". View only.
    /// </summary>
    public sealed partial class BattleView
    {
        readonly Dictionary<string, GameObject> _reserveMarks = new Dictionary<string, GameObject>();
        int _badgeFrame = -100;

        /// <summary>Refresh the badges a few times a second; square depends on the current orders, so it is recomputed, not cached by turn.</summary>
        void RefreshTokenBadges()
        {
            if (_session == null || Time.frameCount - _badgeFrame < 10) return;
            _badgeFrame = Time.frameCount;
            var state = _session.State;
            bool planning = _mode == Mode.Command;
            SyncBreaches();
            foreach (var f in state.Units)
            {
                if (!_tokens.TryGetValue(f.Id, out var tok)) continue;

                // Reinforcements: a marker where they will arrive.
                if (f.State == FormationState.Reserve)
                {
                    if (!_reserveMarks.TryGetValue(f.Id, out var mark) || mark == null)
                    {
                        mark = new GameObject("Arrival " + f.Id);
                        mark.transform.SetParent(_lineRoot, false);
                        mark.transform.position = HexLayout.ToWorld(f.Position, -0.5f);
                        MapFx.MakeText(mark.transform, _font, S.F("badge.arrives", f.ArrivesTurn), 0.06f, Color.white, Vector3.zero);
                        _reserveMarks[f.Id] = mark;
                    }
                    mark.transform.rotation = _viewRotation;
                    continue;
                }
                if (_reserveMarks.TryGetValue(f.Id, out var old) && old != null) { Destroy(old); _reserveMarks.Remove(f.Id); }

                string badge = "";
                if (f.LockedUntil > state.Turn) badge = S.F("badge.held", f.LockedUntil);
                else if (f.Profile.Square && f.OnField)
                {
                    bool holding = true;
                    if (planning && f.Side == _session.PlayerSide)
                    {
                        var pending = _session.PendingOrder(f.Id);
                        holding = pending == null || pending.Type == OrderType.Hold;
                    }
                    if (f.InSquare || (holding && Combat.WouldSquare(state, f))) badge = S.T("badge.square");
                }
                if (badge.Length == 0) badge = HoldsBadge(f, planning);
                tok.SetBadge(badge);
            }
        }

        void ClearReserveMarks()
        {
            foreach (var kv in _reserveMarks) if (kv.Value != null) Destroy(kv.Value);
            _reserveMarks.Clear();
        }
    }
}
