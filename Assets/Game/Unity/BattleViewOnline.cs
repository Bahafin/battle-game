using System;
using System.Collections.Generic;
using BattleGame.Core.Online;
using BattleGame.Online;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The online screens: leaderboard per battle and side, and the account screen (display name, Sign in with Apple,
    /// delete account). The services are BattleGame.Online.OnlineHost.Service and .Account; the game never waits on them.
    /// </summary>
    public sealed partial class BattleView
    {
        // ---- leaderboard
        string _lbBattle;
        int _lbSide;
        List<BoardRow> _lbRows;
        string _lbMessage = "";
        bool _lbLoading;
        int _lbRequest;
        Vector2 _lbScroll;
        Mode _onlineReturn = Mode.Title;

        // ---- account
        string _nameField = "";
        string _acctMessage = "";
        bool _acctBusy, _confirmDelete, _confirmSwitch;

        // ------------------------------------------------------------------ leaderboard

        void OpenLeaderboard(string battleId, int side, Mode from)
        {
            _onlineReturn = from;
            _lbBattle = _defs.ContainsKey(battleId ?? "") ? battleId : _catalog[0].Id;
            _lbSide = Mathf.Clamp(side, 0, 1);
            _lbScroll = Vector2.zero;
            _mode = Mode.Leaderboard;
            FetchBoard();
        }

        void FetchBoard()
        {
            int request = ++_lbRequest;
            _lbRows = null;
            if (!EraCatalog.HasOnlineBoards(_lbBattle))
            {
                _lbLoading = false;
                _lbMessage = S.T("online.no_board_for_this_battle");
                return;
            }
            var service = OnlineHost.Service;
            if (service == null)
            {
                _lbLoading = false;
                _lbMessage = S.T("online.leaderboards_are_not_available_right");
                return;
            }
            _lbLoading = true;
            _lbMessage = "";
            service.Fetch(new BoardKey(_lbBattle, _lbSide), 25, (rows, message) =>
            {
                if (request != _lbRequest) return; // the player picked another board meanwhile
                _lbLoading = false;
                _lbRows = rows ?? new List<BoardRow>();
                _lbMessage = message ?? "";
            });
        }

        void DrawLeaderboard(float w, float h, float pad, float btnH)
        {
            var panel = new Rect(w * 0.06f, h * 0.03f, w * 0.88f, h * 0.94f);
            Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 2, panel.width - pad * 4, panel.height - pad * 4));
            GUILayout.Label(S.T("online.leaderboard"), _title);

            // Which board: the battle (tap to cycle) and the side.
            GUILayout.BeginHorizontal();
            string battleName = _defs[_lbBattle].Name;
            if (_catalog.Count > 1)
            {
                if (GUILayout.Button(battleName + "  (tap to change)", _button, Opt.H(btnH)))
                {
                    int i = _catalog.FindIndex(c => c.Id == _lbBattle);
                    _lbBattle = _catalog[(i + 1) % _catalog.Count].Id;
                    FetchBoard();
                }
            }
            else GUILayout.Label(battleName, _label);
            for (int s = 0; s < 2; s++)
            {
                var old = GUI.color;
                if (s != _lbSide) GUI.color = new Color(1, 1, 1, 0.6f);
                if (GUILayout.Button(_defs[_lbBattle].Sides[s].Name, _button, Opt.H(btnH)) && s != _lbSide) { _lbSide = s; FetchBoard(); }
                GUI.color = old;
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_lbMessage)) GUILayout.Label("<i>" + _lbMessage + "</i>", _small);
            _lbScroll = TouchScroll(_lbScroll, "leaderboard", Opt.ExpandH);
            if (_lbLoading) GUILayout.Label(S.T("online.loading"), _label);
            else if (_lbRows != null && _lbRows.Count == 0) GUILayout.Label(S.T("online.no_results_on_this_board"), _label);
            else if (_lbRows != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("<b>#</b>", _small, Opt.W(btnH * 1.1f));
                GUILayout.Label(S.T("online.player"), _small);
                GUILayout.Label(S.T("online.score"), _small, Opt.W(btnH * 1.5f));
                GUILayout.Label(S.T("online.turns"), _small, Opt.W(btnH * 1.5f));
                GUILayout.EndHorizontal();
                foreach (var row in _lbRows)
                {
                    string open = row.IsYou ? "<b>" : "", close = row.IsYou ? "</b>" : "";
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(open + row.Rank + close, _label, Opt.W(btnH * 1.1f));
                    GUILayout.Label(open + (string.IsNullOrEmpty(row.PlayerName) ? S.T("online.player_2") : row.PlayerName) + (row.IsYou ? S.T("online.you") : "") + close, _label);
                    GUILayout.Label(open + row.Score + close, _label, Opt.W(btnH * 1.5f));
                    GUILayout.Label(open + row.Turns + close, _label, Opt.W(btnH * 1.5f));
                    GUILayout.EndHorizontal();
                }
            }
            EndTouchScroll("leaderboard");
            if (GUILayout.Button(S.T("online.back"), _button, Opt.H(btnH))) _mode = _onlineReturn;
            GUILayout.EndArea();
        }

        // ------------------------------------------------------------------ account

        void OpenAccount(Mode from)
        {
            _onlineReturn = from;
            _acctMessage = "";
            _confirmDelete = _confirmSwitch = _acctBusy = false;
            var acc = OnlineHost.Account;
            _nameField = acc != null && acc.Current.SignedIn && !string.IsNullOrEmpty(acc.Current.DisplayName) ? acc.Current.DisplayName : "";
            _mode = Mode.Account;
        }

        void DrawAccount(float w, float h, float pad, float btnH)
        {
            var acc = OnlineHost.Account;
            var panel = new Rect(w * 0.1f, h * 0.03f, w * 0.8f, h * 0.94f);
            Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 2, panel.width - pad * 4, panel.height - pad * 4));
            GUILayout.Label(S.T("online.account"), _title);
            _scroll = TouchScroll(_scroll, "account", Opt.ExpandH);

            if (acc == null || !acc.Current.SignedIn)
            {
                GUILayout.Label(S.T("online.you_are_not_signed_in"), _label);
            }
            else
            {
                string kind = acc.Current.Kind == AccountKind.Apple ? "Sign in with Apple" : "a guest account on this device";
                GUILayout.Label("You are playing with " + kind + ".", _label);
                if (acc.Current.Kind == AccountKind.Guest)
                    GUILayout.Label(S.T("online.sign_in_with_apple_to"), _small);
                GUILayout.Space(pad);

                // Display name
                GUILayout.Label(S.T("online.name_on_the_leaderboard"), _label);
                GUILayout.BeginHorizontal();
                var field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(17 * _ui), font = ArtKit.Serif, alignment = TextAnchor.MiddleLeft, border = new RectOffset(8, 8, 8, 8), padding = new RectOffset(Mathf.RoundToInt(12 * _ui), Mathf.RoundToInt(12 * _ui), 4, 4) };
                field.normal.background = field.hover.background = field.focused.background = field.active.background = ArtKit.FieldTexture;
                field.normal.textColor = ArtKit.Ink; field.hover.textColor = ArtKit.Ink; field.focused.textColor = ArtKit.Ink; field.active.textColor = ArtKit.Ink;
                _nameField = GUILayout.TextField(_nameField ?? "", NameRules.MaxLength, field, Opt.H(btnH));
                string problem = NameRules.Check(_nameField);
                bool changed = (_nameField ?? "").Trim() != (acc.Current.DisplayName ?? "");
                GUI.enabled = !_acctBusy && changed && problem == null;
                if (GUILayout.Button(S.T("online.save"), _button, Opt.WH(btnH * 2.2f, btnH)))
                {
                    _acctBusy = true;
                    _acctMessage = S.T("online.saving");
                    acc.SetDisplayName(_nameField, err =>
                    {
                        _acctBusy = false;
                        _acctMessage = err ?? S.T("online.name_saved");
                    });
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                if (changed && problem != null) GUILayout.Label("<color=#8a1c12>" + problem + "</color>", _small);
                GUILayout.Space(pad);

                // Sign in with Apple: only for guests, and only where Apple sign-in exists (iOS).
                if (acc.AppleAvailable && acc.Current.Kind == AccountKind.Guest)
                {
                    GUI.enabled = !_acctBusy;
                    if (GUILayout.Button(S.T("online.sign_in_with_apple"), _button, Opt.H(btnH * 1.2f)))
                    {
                        _acctBusy = true;
                        _acctMessage = S.T("online.waiting_for_apple");
                        acc.LinkApple(outcome =>
                        {
                            _acctBusy = false;
                            switch (outcome)
                            {
                                case LinkOutcome.Linked: _acctMessage = S.T("online.done_your_scores_now_follow"); break;
                                case LinkOutcome.AlreadyLinkedElsewhere: _acctMessage = ""; _confirmSwitch = true; break;
                                case LinkOutcome.Cancelled: _acctMessage = ""; break;
                                case LinkOutcome.Unavailable: _acctMessage = S.T("online.sign_in_with_apple_is"); break;
                                default: _acctMessage = string.IsNullOrEmpty(acc.LastError) ? S.T("online.could_not_sign_in_with") : S.F("online.could_not_sign_in_with_code", acc.LastError); break;
                            }
                        });
                    }
                    GUI.enabled = true;
                    GUILayout.Space(pad);
                }

                // Delete account: required by the App Store, with a confirmation.
                GUI.enabled = !_acctBusy;
                if (GUILayout.Button(S.T("online.delete_account"), _button, Opt.H(btnH))) _confirmDelete = true;
                GUI.enabled = true;
            }

            if (!string.IsNullOrEmpty(_acctMessage)) { GUILayout.Space(pad); GUILayout.Label(_acctMessage, _label); }
            EndTouchScroll("account");
            if (GUILayout.Button(S.T("online.back"), _button, Opt.H(btnH))) _mode = _onlineReturn;
            GUILayout.EndArea();

            if (_confirmSwitch)
                DrawChoiceDialog(w, h, pad, btnH,
                    "This Apple ID already has a Tactia account. Switch to it? Results from this guest account stay on this device.",
                    "Switch", "Stay as guest",
                    () =>
                    {
                        _confirmSwitch = false; _acctBusy = true; _acctMessage = S.T("online.switching");
                        OnlineHost.Account.SwitchToApple(o =>
                        {
                            _acctBusy = false;
                            _acctMessage = o == LinkOutcome.Linked ? S.T("online.switched_to_your_apple_account")
                                : string.IsNullOrEmpty(OnlineHost.Account.LastError) ? S.T("online.could_not_switch_accounts_try") : S.F("online.could_not_switch_accounts_code", OnlineHost.Account.LastError);
                            var a = OnlineHost.Account;
                            if (a != null && a.Current.SignedIn) _nameField = a.Current.DisplayName ?? "";
                        });
                    },
                    () => _confirmSwitch = false);
            else if (_confirmDelete)
                DrawChoiceDialog(w, h, pad, btnH,
                    "Delete your Tactia account? Your name and sign-in are removed and cannot be recovered. Results already saved on this device stay here.",
                    "Delete account", "Keep my account",
                    () =>
                    {
                        _confirmDelete = false; _acctBusy = true; _acctMessage = S.T("online.deleting");
                        OnlineHost.Account.DeleteAccount(err =>
                        {
                            _acctBusy = false;
                            _acctMessage = err ?? S.T("online.your_account_was_deleted_you");
                        });
                    },
                    () => _confirmDelete = false);
        }

        /// <summary>A modal question with two answers, over a dimmed screen.</summary>
        void DrawChoiceDialog(float w, float h, float pad, float btnH, string text, string yes, string no, Action onYes, Action onNo)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;
            float pw = Mathf.Min(w * 0.8f, 620 * _ui), ph = btnH * 4.2f + pad * 4;
            var r = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
            Panel(r);
            GUI.Box(r, GUIContent.none, _box); // twice, so the question is opaque over the dimmed screen
            GUI.Label(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, r.height - btnH - pad * 3), text, _label);
            float bw = (r.width - pad * 3) / 2f;
            if (Button(new Rect(r.x + pad, r.yMax - btnH - pad, bw, btnH), no)) onNo();
            if (Button(new Rect(r.x + pad * 2 + bw, r.yMax - btnH - pad, bw, btnH), yes)) onYes();
        }
    }
}
