using System;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The Settings page and the accessibility options: larger text, colour-blind friendly side colours, reduced motion.
    /// Choices are kept in PlayerPrefs. The page scrolls, so it works on a short phone screen.
    /// </summary>
    public sealed partial class BattleView
    {
        float _textScale = 1f;
        bool _colourBlind, _reduceMotion;
        Vector2 _settingsScroll;

        void LoadAccessibilityPrefs()
        {
            try
            {
                _textScale = PlayerPrefs.GetInt("largeText", 0) == 1 ? 1.25f : 1f;
                _colourBlind = PlayerPrefs.GetInt("colourBlind", 0) == 1;
                _reduceMotion = PlayerPrefs.GetInt("reduceMotion", 0) == 1;
            }
            catch (Exception) { }
            // Test switches for checking layouts without clicking through Settings: -text-scale=1.25 and -colour-blind.
            foreach (var arg in Environment.GetCommandLineArgs())
            {
                if (arg == "-colour-blind") _colourBlind = true;
                else if (arg.StartsWith("-text-scale=") && float.TryParse(arg.Substring("-text-scale=".Length), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ts)) _textScale = Mathf.Clamp(ts, 1f, 1.5f);
            }
            UnitToken.SetColourBlindPalette(_colourBlind);
        }

        static void SavePref(string key, int value)
        {
            try { PlayerPrefs.SetInt(key, value); } catch (Exception) { }
        }

        bool SettingToggle(string label, bool value, float btnH)
        {
            return GUILayout.Button(label + ": " + (value ? "on" : "off"), _button, GUILayout.Height(btnH));
        }

        void DrawSettingsPage(float pad, float btnH)
        {
            GUILayout.Label("Settings", _title);
            _settingsScroll = GUILayout.BeginScrollView(_settingsScroll, GUILayout.ExpandHeight(true));

            GUILayout.Label("<b>Playing</b>", _label);
            _cadet = GUILayout.Toggle(_cadet, _cadet ? "  Cadet difficulty (easier enemy)" : "  Normal difficulty", _button, GUILayout.Height(btnH));
            GUILayout.Space(pad / 2);
            if (GUILayout.Button("Replay speed: " + Speeds[_speedIdx] + "x (tap to change)", _button, GUILayout.Height(btnH))) ReplaySpeed();
            GUILayout.Space(pad / 2);
            if (SettingToggle("Confirm each order", _confirmOrders, btnH)) { _confirmOrders = !_confirmOrders; SavePref("confirmOrders", _confirmOrders ? 1 : 0); }
            GUILayout.Space(pad / 2);
            if (SettingToggle("Warn about idle formations", _warnNoOrders, btnH)) { _warnNoOrders = !_warnNoOrders; SavePref("warnNoOrders", _warnNoOrders ? 1 : 0); }
            GUILayout.Space(pad / 2);
            if (SettingToggle("Tips in the first battle", _tutorialOn, btnH)) SetTutorial(!_tutorialOn);

            GUILayout.Space(pad);
            GUILayout.Label("<b>Accessibility</b>", _label);
            if (SettingToggle("Large text", _textScale > 1f, btnH))
            {
                _textScale = _textScale > 1f ? 1f : 1.25f;
                SavePref("largeText", _textScale > 1f ? 1 : 0);
            }
            GUILayout.Space(pad / 2);
            if (SettingToggle("Colour-blind friendly colours (blue and orange)", _colourBlind, btnH))
            {
                _colourBlind = !_colourBlind;
                SavePref("colourBlind", _colourBlind ? 1 : 0);
                UnitToken.SetColourBlindPalette(_colourBlind);
            }
            GUILayout.Space(pad / 2);
            if (SettingToggle("Reduce motion (no shaking or lunging)", _reduceMotion, btnH)) { _reduceMotion = !_reduceMotion; SavePref("reduceMotion", _reduceMotion ? 1 : 0); }
            GUILayout.EndScrollView();
            GUILayout.Space(pad / 2);
            if (GUILayout.Button("Back", _button, GUILayout.Height(btnH))) _page = MenuPage.Main;
        }
    }
}
