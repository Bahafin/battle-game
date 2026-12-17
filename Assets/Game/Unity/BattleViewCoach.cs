using System;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// First-battle guidance: a one-line tip strip above the info bar for the first three turns, chosen from what the player
    /// is doing (nothing selected, a unit selected, a preview open, an order given, the replay, the summary). It finishes
    /// by itself after turn 3, can be skipped from the strip, and can be switched on again in Settings.
    /// </summary>
    public sealed partial class BattleView
    {
        bool _tutorialOn = true;

        float CoachHeight => 52f * CameraRig.PixelsPerPoint;

        void LoadTutorialPref()
        {
            try { _tutorialOn = PlayerPrefs.GetInt("tutorialDone", 0) != 1; } catch (Exception) { _tutorialOn = true; }
        }

        void SetTutorial(bool on)
        {
            _tutorialOn = on;
            try { PlayerPrefs.SetInt("tutorialDone", on ? 0 : 1); } catch (Exception) { }
        }

        bool AnyPendingOrder()
        {
            foreach (var u in _session.State.Units)
                if (u.Side == _session.PlayerSide && _session.PendingOrder(u.Id) != null) return true;
            return false;
        }

        /// <summary>The tip for what is happening now, or null when there is none (tips off, recording, or past turn 3).</summary>
        string CoachTip()
        {
            if (!_tutorialOn || RecordingOptions.Active || _session == null || UnitTurn) return null; // the first-battle tips teach Classic planning
            if (_mode == Mode.Deploy)
                return S.T("coach.your_formations_start_at_the");
            if (_mode == Mode.Replay)
                return _lastTurnNum <= 2 ? "The turn plays out one action at a time. Pause, Next, Speed and Skip set the pace." : null;
            if (_mode != Mode.Command) return null;

            int turn = _session.State.Turn;
            if (turn == 1)
            {
                if (_preview != null) return S.T("coach.tap_confirm_or_the_same");
                if (_selected != null) return S.T("coach.tap_a_highlighted_hex_to");
                if (!AnyPendingOrder()) return S.T("coach.tap_one_of_your_formations");
                return S.T("coach.good_orders_show_as_arrows");
            }
            if (turn == 2)
                return _summaryOpen ? "This card says what happened. Show jumps to each moment; Hide closes it."
                                    : "Flank and rear attacks hurt most: aim for the sides and back of enemy units. Tap an enemy to see what it did last turn.";
            if (turn == 3)
                return S.T("coach.watch_the_broken_percentages_at");
            return null;
        }

        /// <summary>Called every frame: tips end themselves once the player is past turn 3.</summary>
        void UpdateTutorial()
        {
            if (_tutorialOn && _session != null && !UnitTurn && _mode == Mode.Command && _session.State.Turn >= 4) SetTutorial(false);
        }

        void DrawCoachStrip(Rect strip, float pad, float btnH, string tip)
        {
            var oldCol = GUI.color;
            GUI.color = new Color(1f, 0.90f, 0.55f, 1f);
            GUI.Box(strip, GUIContent.none, _box);
            GUI.color = oldCol;
            float skipW = btnH * 2.2f;
            GUI.Label(new Rect(strip.x + pad, strip.y, strip.width - skipW - pad * 3, strip.height), "<b>Tip:</b> " + tip, _info);
            if (Button(new Rect(strip.xMax - skipW - pad, strip.y + (strip.height - btnH) / 2f, skipW, btnH), S.T("coach.skip_tips"), _btnSmall)) SetTutorial(false);
        }
    }
}
