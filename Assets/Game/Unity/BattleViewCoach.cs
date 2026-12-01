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

        float CoachHeight => 40f * CameraRig.PixelsPerPoint;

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
            if (!_tutorialOn || RecordingOptions.Active || _session == null) return null;
            if (_mode == Mode.Deploy)
                return "Your formations start at the bottom. Tap one, then a highlighted hex, to place it. Tap Begin battle when you are ready.";
            if (_mode == Mode.Replay)
                return _lastTurnNum <= 2 ? "The turn plays out one action at a time. Pause, Next, Speed and Skip set the pace." : null;
            if (_mode != Mode.Command) return null;

            int turn = _session.State.Turn;
            if (turn == 1)
            {
                if (_preview != null) return "Tap Confirm (or the same spot again) to give the order. Cancel if you changed your mind.";
                if (_selected != null) return "Tap a highlighted hex to move there, or an enemy with a red ring to attack it.";
                if (!AnyPendingOrder()) return "Tap one of your formations to give it an order. Yours are at the bottom; the enemy is at the top.";
                return "Good. Orders show as arrows and badges. Give more orders, or tap End turn. Formations without orders hold their ground.";
            }
            if (turn == 2)
                return _summaryOpen ? "This card says what happened. Show jumps to each moment; Hide closes it."
                                    : "Flank and rear attacks hurt most: aim for the sides and back of enemy units. Tap an enemy to see what it did last turn.";
            if (turn == 3)
                return "Watch the broken percentages at the top. An army breaks at 70% lost, routed or fled. Break theirs before yours breaks.";
            return null;
        }

        /// <summary>Called every frame: tips end themselves once the player is past turn 3.</summary>
        void UpdateTutorial()
        {
            if (_tutorialOn && _session != null && _mode == Mode.Command && _session.State.Turn >= 4) SetTutorial(false);
        }

        void DrawCoachStrip(Rect strip, float pad, float btnH, string tip)
        {
            var oldCol = GUI.color;
            GUI.color = new Color(1f, 0.90f, 0.55f, 1f);
            GUI.Box(strip, GUIContent.none, _box);
            GUI.color = oldCol;
            float skipW = btnH * 2.2f;
            GUI.Label(new Rect(strip.x + pad, strip.y, strip.width - skipW - pad * 3, strip.height), "<b>Tip:</b> " + tip, _info);
            if (Button(new Rect(strip.xMax - skipW - pad, strip.y + (strip.height - btnH * 0.8f) / 2f, skipW, btnH * 0.8f), "Skip tips", _btnSmall)) SetTutorial(false);
        }
    }
}
