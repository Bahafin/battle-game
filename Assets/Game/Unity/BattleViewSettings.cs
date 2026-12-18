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
        bool _colourBlind, _reduceMotion, _sound = true;
        Vector2 _settingsScroll;
        string _settingsNote = "";

        /// <summary>Where the privacy policy lives once it is published (the App Store needs one). While empty, Settings says it is not published yet.</summary>
        const string PrivacyPolicyUrl = "";
        const string SupportUrl = "";   // placeholder until the owner has a support page or address
        string _legalNote = "";

        void OpenLegal(bool support)
        {
            string url = support ? SupportUrl : PrivacyPolicyUrl;
            if (string.IsNullOrEmpty(url)) _legalNote = S.T(support ? "legal.support_not_yet" : "settings.the_privacy_policy_is_not");
            else Application.OpenURL(url);
        }

        /// <summary>Privacy policy and Support, side by side, for screens that have room for one small row (battle select, Manual).</summary>
        void DrawLegalLinks(float btnH)
        {
            int pick = ButtonRow(btnH * 0.8f, S.T("settings.privacy_policy"), S.T("legal.support"));
            if (pick == 0) OpenLegal(false); else if (pick == 1) OpenLegal(true);
            if (!string.IsNullOrEmpty(_legalNote)) GUILayout.Label("<i>" + _legalNote + "</i>", _small);
        }

        void LoadAccessibilityPrefs()
        {
            try
            {
                _textScale = PlayerPrefs.GetInt("largeText", 0) == 1 ? 1.25f : 1f;
                _colourBlind = PlayerPrefs.GetInt("colourBlind", 0) == 1;
                _reduceMotion = PlayerPrefs.GetInt("reduceMotion", 0) == 1;
                _cadet = PlayerPrefs.GetInt("cadetDefault", 0) == 1;
                _sound = PlayerPrefs.GetInt("sound", 1) == 1;
                GameAudio.Enabled = _sound;
            }
            catch (Exception) { }
            // Test switches for checking layouts without clicking through Settings: -text-scale=1.25 and -colour-blind.
            foreach (var arg in Environment.GetCommandLineArgs())
            {
                if (arg == "-colour-blind") _colourBlind = true;
                else if (arg == "-reduce-motion") _reduceMotion = true;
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
            return GUILayout.Button((value ? S.F("settings.toggle_on", label) : S.F("settings.toggle_off", label)), _button, Opt.H(btnH));
        }

        void DrawSettingsPage(float pad, float btnH)
        {
            GUILayout.Label(S.T("settings.settings"), _title);
            _settingsScroll = TouchScroll(_settingsScroll, "settings", Opt.ExpandH);

            if (GUILayout.Button(S.T("settings.manual"), _button, Opt.H(btnH))) OpenManual();
            GUILayout.Space(pad);
            GUILayout.Label(S.T("settings.playing"), _label);
            bool cadetNow = GUILayout.Toggle(_cadet, _cadet ? S.T("settings.starting_difficulty_cadet_easier_enemy") : S.T("settings.starting_difficulty_normal"), _button, Opt.H(btnH));
            if (cadetNow != _cadet) { _cadet = cadetNow; SavePref("cadetDefault", _cadet ? 1 : 0); }
            GUILayout.Space(pad / 2);
            if (GUILayout.Button(S.F("settings.replay_speed", Speeds[_speedIdx]), _button, Opt.H(btnH))) ReplaySpeed();
            GUILayout.Space(pad / 2);
            if (SettingToggle(S.T("settings.confirm_each_order"), _confirmOrders, btnH)) { _confirmOrders = !_confirmOrders; SavePref("confirmOrders", _confirmOrders ? 1 : 0); }
            GUILayout.Space(pad / 2);
            if (SettingToggle(S.T("settings.warn_about_idle_formations"), _warnNoOrders, btnH)) { _warnNoOrders = !_warnNoOrders; SavePref("warnNoOrders", _warnNoOrders ? 1 : 0); }
            GUILayout.Space(pad / 2);
            if (SettingToggle(S.T("settings.tips_in_the_first_battle"), _tutorialOn, btnH)) SetTutorial(!_tutorialOn);

            GUILayout.Space(pad);
            GUILayout.Label(S.T("settings.accessibility"), _label);
            if (SettingToggle(S.T("settings.large_text"), _textScale > 1f, btnH))
            {
                _textScale = _textScale > 1f ? 1f : 1.25f;
                SavePref("largeText", _textScale > 1f ? 1 : 0);
            }
            GUILayout.Space(pad / 2);
            if (SettingToggle(S.T("settings.colour_blind_friendly_colours_blue"), _colourBlind, btnH))
            {
                _colourBlind = !_colourBlind;
                SavePref("colourBlind", _colourBlind ? 1 : 0);
                UnitToken.SetColourBlindPalette(_colourBlind);
            }
            GUILayout.Space(pad / 2);
            if (SettingToggle(S.T("settings.reduce_motion_no_shaking_or"), _reduceMotion, btnH)) { _reduceMotion = !_reduceMotion; SavePref("reduceMotion", _reduceMotion ? 1 : 0); }
            GUILayout.Space(pad);
            GUILayout.Label(S.T("settings.sound"), _label);
            if (SettingToggle(S.T("settings.sound_effects_and_music"), _sound, btnH)) { _sound = !_sound; GameAudio.Enabled = _sound; SavePref("sound", _sound ? 1 : 0); }
            GUILayout.Label(S.T("settings.there_is_no_sound_in"), _small);

            GUILayout.Space(pad);
            GUILayout.Label(S.T("settings.account_and_privacy"), _label);
            if (GUILayout.Button(S.T("settings.account_name_and_delete_account"), _button, Opt.H(btnH))) OpenAccount(Mode.Title);
            GUILayout.Space(pad / 2);
            if (GUILayout.Button(S.T("settings.privacy_policy"), _button, Opt.H(btnH)))
            {
                if (string.IsNullOrEmpty(PrivacyPolicyUrl)) _settingsNote = S.T("settings.the_privacy_policy_is_not");
                else Application.OpenURL(PrivacyPolicyUrl);
            }
            GUILayout.Space(pad / 2);
            if (GUILayout.Button(S.T("legal.support"), _button, Opt.H(btnH))) { OpenLegal(true); _settingsNote = _legalNote; }
            if (ShopMock.Enabled)
            {
                // MOCK ONLY (dev flag): the same Restore purchases row the real settings will have.
                GUILayout.Space(pad / 2);
                if (GUILayout.Button(S.T("shop.restore"), _button, Opt.H(btnH))) _settingsNote = S.F("shop.restored", ShopMock.Restore());
            }
            if (!string.IsNullOrEmpty(_settingsNote)) GUILayout.Label("<i>" + _settingsNote + "</i>", _small);
            EndTouchScroll("settings");
            GUILayout.Space(pad / 2);
            if (GUILayout.Button(S.T("settings.back"), _button, Opt.H(btnH))) { _page = MenuPage.Main; _settingsNote = ""; }
        }
    }
}
