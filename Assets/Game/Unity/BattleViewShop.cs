using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// MOCK ONLY generals shop (see <see cref="ShopMock"/>): one free trial battle per paid general, the general of the week, era bundles, an all-generals
    /// bundle and Restore purchases, all on fake data with a red banner saying so. Opened from the general picker and from Settings, and only when
    /// <see cref="ShopMock.Enabled"/>. No store code: pressing Buy only sets a fake flag on this device.
    /// </summary>
    public sealed partial class BattleView
    {
        bool _shopOpen;
        Vector2 _shopScroll;
        string _shopNote = "";

        void OpenShop() { _shopOpen = true; _shopNote = ""; _shopScroll = Vector2.zero; _scrollPos.Remove("shop"); }

        bool EraHasBattle(string era)
        {
            foreach (var d in _defs.Values) if (d.Era == era) return true;
            return false;
        }

        void DrawShop(float w, float h, float pad, float btnH)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;
            var panel = new Rect(w * 0.05f, h * 0.03f, w * 0.9f, h * 0.94f);
            Panel(panel);
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { _shopOpen = false; e.Use(); return; }

            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 1.5f, panel.width - pad * 4, panel.height - pad * 3));
            GUILayout.Label(S.T("shop.title"), _title);
            GUILayout.Label("<b><color=#b02010>" + S.T("shop.mock_banner") + "</color></b>", _small);
            _shopScroll = TouchScroll(_shopScroll, "shop", Opt.ExpandH);

            // General of the week
            string weeklyId = ShopMock.Weekly(out var ends);
            ShopMock.Item weekly = null;
            foreach (var g in ShopMock.Roster) if (g.Id == weeklyId) weekly = g;
            if (weekly != null)
                GUILayout.Label("<b>" + S.F("shop.weekly", weekly.Name, ends.ToString("d MMM")) + "</b>", _label);
            GUILayout.Space(pad / 2);

            // Bundles
            GUILayout.Label("<b>" + S.T("shop.bundles") + "</b>", _label);
            var sellable = new List<string>();
            foreach (var era in BattleGame.Core.Generals.Eras.All) if (EraHasBattle(era)) sellable.Add(era);
            foreach (var era in sellable)
            {
                int paid = 0, own = 0;
                foreach (var g in ShopMock.OfEra(era)) if (!g.Free) { paid++; if (ShopMock.IsOwned(g.Id)) own++; }
                if (paid == 0) continue;
                string label = S.F("shop.bundle_era", GeneralText.EraName(era), paid == 1 ? "$1.99" : "$3.99", own, paid);
                if (own < paid)
                {
                    if (GUILayout.Button(label, _button, Opt.H(btnH))) { foreach (var g in ShopMock.OfEra(era)) if (!g.Free) ShopMock.Own(g.Id); _shopNote = S.T("shop.bought_mock"); }
                }
                else GUILayout.Label(label + "   " + S.T("shop.owned"), _small);
                GUILayout.Space(pad / 3);
            }
            if (GUILayout.Button(S.F("shop.bundle_all", "$9.99"), _button, Opt.H(btnH)))
            {
                foreach (var g in ShopMock.Roster) if (!g.Free && EraHasBattle(g.Era)) ShopMock.Own(g.Id);
                _shopNote = S.T("shop.bought_mock");
            }
            GUILayout.Space(pad);

            // Generals by era
            foreach (var era in BattleGame.Core.Generals.Eras.All)
            {
                GUILayout.Label("<b>" + GeneralText.EraName(era) + "</b>", _label);
                bool sellableEra = EraHasBattle(era);
                foreach (var g in ShopMock.OfEra(era))
                {
                    bool owned = ShopMock.IsOwned(g.Id), isWeekly = g.Id == weeklyId && !g.Free;
                    string state = g.Free ? S.T("gen.free")
                                 : owned ? S.T("shop.owned")
                                 : isWeekly ? S.T("shop.free_this_week")
                                 : !sellableEra ? S.F("shop.coming_with", GeneralText.EraName(era))
                                 : g.Price;
                    var shopPortrait = Portrait(g.Id);
                    float shopPs = 48f * _ui;
                    var shopStyle = shopPortrait != null ? PortraitCard(shopPs + 8f * _ui) : _card;
                    GUILayout.Label("<b>" + g.Name + "</b>   [" + state + "]", shopStyle, Opt.H(Mathf.Max(btnH, shopPortrait != null ? shopPs + 8f * _ui : 0f)));
                    if (shopPortrait != null && Event.current.type == EventType.Repaint)
                    {
                        var lr = GUILayoutUtility.GetLastRect();
                        var pr = new Rect(lr.x + 8f * _ui, lr.y + (lr.height - shopPs) / 2f, shopPs, shopPs);
                        var oc = GUI.color; GUI.color = ArtKit.Ink;
                        GUI.DrawTexture(new Rect(pr.x - 2f, pr.y - 2f, pr.width + 4f, pr.height + 4f), Texture2D.whiteTexture);
                        GUI.color = oc;
                        GUI.DrawTexture(pr, shopPortrait, ScaleMode.ScaleAndCrop);
                    }
                    if (!g.Free && !owned && sellableEra && !isWeekly)
                    {
                        GUILayout.BeginHorizontal();
                        bool used = ShopMock.TrialUsed(g.Id);
                        bool old = GUI.enabled;
                        GUI.enabled = old && !used;
                        if (GUILayout.Button(used ? S.T("shop.trial_used") : S.T("shop.try_free"), _btnSmall, Opt.H(btnH * 0.9f)))
                        { ShopMock.UseTrial(g.Id); _shopNote = S.F("shop.trial_armed", g.Name); }
                        GUI.enabled = old;
                        if (GUILayout.Button(S.F("shop.buy", g.Price), _btnSmall, Opt.H(btnH * 0.9f))) { ShopMock.Own(g.Id); _shopNote = S.T("shop.bought_mock"); }
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.Space(pad / 3);
                }
                GUILayout.Space(pad / 2);
            }
            EndTouchScroll("shop");

            if (!string.IsNullOrEmpty(_shopNote)) GUILayout.Label("<i>" + _shopNote + "</i>", _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(S.T("shop.restore"), _btnSmall, Opt.H(btnH))) _shopNote = S.F("shop.restored", ShopMock.Restore());
            if (GUILayout.Button(S.T("shop.reset"), _btnSmall, Opt.H(btnH))) { ShopMock.Reset(); _shopNote = S.T("shop.reset_done"); }
            if (GUILayout.Button(S.T("manual.close"), _btnSmall, Opt.H(btnH))) _shopOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
