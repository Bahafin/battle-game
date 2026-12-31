using System.Collections.Generic;
using BattleGame.Core.Generals;
using BattleGame.Core.Hexes;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Generals in the UI (docs/design/generals.md section 7, mockups in generals-ui.md): the pick-a-general overlay before a battle, the Classic
    /// (ranked) versus With-a-general (unranked) wording, the enemy general line in the briefing, and the ability button and panel during planning.
    /// The shop, trials and prices are not built: a general that is not free shows as locked, "coming soon".
    /// </summary>
    public sealed partial class BattleView
    {
        GeneralCatalog _genCat;
        bool _genTried;
        General _general;                 // the player's choice for the next battle; null = Classic
        bool _pickerOpen, _abilityOpen, _abilityTargeting;
        Vector2 _pickerScroll;
        readonly Dictionary<string, float> _genCardH = new Dictionary<string, float>();
        string _aiLineKey, _aiLine = "";

        GeneralCatalog Generals
        {
            get
            {
                if (_genTried) return _genCat;
                _genTried = true;
                try
                {
                    var asset = Resources.Load<TextAsset>("Generals/generals");
                    if (asset != null) _genCat = GeneralLoader.FromJson(asset.text);
                    string saved = ShotOptions.Active ? "" : PlayerPrefs.GetString("general", "");   // store screenshots never show this PC's saved general
                    if (_genCat != null && saved.Length > 0) { var g = _genCat.Find(saved); if (g != null && Unlocked(g)) _general = g; }
                }
                catch (System.Exception e) { Debug.LogWarning("Generals not available: " + e.Message); _genCat = null; }
                return _genCat;
            }
        }

        /// <summary>Free today (offers.json: the permanent set and this week's general), or, in the mock shop, bought.</summary>
        static bool Unlocked(General g)
        {
            var offers = ShopMock.Offers;
            if (offers != null && offers.IsFreeOn(g.Id, GeneralOffers.DayOf(System.DateTime.UtcNow))) return true;
            return ShopMock.Enabled && ShopMock.IsOwned(g.Id);
        }

        void SetGeneral(General g)
        {
            _general = g;
            _aiLineKey = null;
            try { PlayerPrefs.SetString("general", g != null ? g.Id : ""); } catch (System.Exception) { }
        }

        static string HomeText(General g, System.Collections.Generic.IDictionary<string, BattleGame.Core.Data.BattleDefinition> defs)
        {
            var parts = new List<string>();
            foreach (var h in g.Home)
                if (defs.TryGetValue(h.Battle, out var d)) parts.Add(d.Name + " (" + d.Sides[h.Side].Name + ")");
            return parts.Count > 0 ? S.F("gen.home", string.Join(", ", parts)) : "";
        }

        // ---------------------------------------------------------------- pre-battle row (side select)

        void DrawGeneralRow(float btnH, float pad)
        {
            var cat = Generals;
            if (cat == null || cat.Generals.Count == 0) return;
            string note = _general == null ? S.T("gen.ranked_note") : S.T("gen.unranked_short");
            if (_general != null)
            {
                string key = _def.Id + "/" + _general.Id;
                if (_aiLineKey != key)
                {
                    _aiLineKey = key;
                    var sb = new System.Text.StringBuilder();
                    for (int s = 0; s < 2; s++)
                    {
                        var ai = GeneralPicker.PickAi(_def, 1 - s, _general, cat);
                        if (sb.Length > 0) sb.Append("   ");
                        sb.Append(S.F("gen.ai_line", _def.Sides[s].Name, ai != null ? ai.Name : S.T("gen.none")));
                    }
                    _aiLine = sb.ToString();
                }
                note += " " + _aiLine;
            }
            GUILayout.Label(note, _small);
        }

        /// <summary>The general button for the row of three at the bottom of the side-select screen.</summary>
        bool GeneralButton(float btnH)
        {
            if (Generals == null || Generals.Generals.Count == 0) return false;
            string label = _general == null ? S.T("gen.row_classic") : S.F("gen.row_with", _general.Name);
            if (GUILayout.Button(label, _btnSmall, Opt.H(btnH))) { _pickerOpen = true; _pickerScroll = Vector2.zero; _scrollPos.Remove("generals"); return true; }
            return false;
        }

        // ---------------------------------------------------------------- picker overlay

        void DrawGeneralPicker(float w, float h, float pad, float btnH)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;
            var panel = new Rect(w * 0.06f, h * 0.04f, w * 0.88f, h * 0.92f);
            Panel(panel);
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { _pickerOpen = false; e.Use(); return; }

            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 1.5f, panel.width - pad * 4, panel.height - pad * 3));
            GUILayout.Label(S.T("gen.choose"), _title);
            _pickerScroll = TouchScroll(_pickerScroll, "generals", Opt.ExpandH);
            float cardW = panel.width - pad * 4 - 24f * _ui;

            // Classic first: the default, ranked.
            string classic = "<b>" + S.T("gen.none_title") + "</b>   [" + S.T("gen.ranked") + "]" + (_general == null ? "   " + S.T("gen.selected") : "") + "\n" + S.T("gen.none_body");
            if (GUILayout.Button(classic, _card, Opt.H(CardHeight("classic", classic, cardW, btnH)))) { SetGeneral(null); _pickerOpen = false; }
            GUILayout.Space(pad);

            foreach (var g in Generals.Generals)
            {
                string home = HomeText(g, _defs);
                bool sel = _general != null && _general.Id == g.Id;
                bool unlocked = Unlocked(g);
                string badge = unlocked ? S.T("gen.free") : S.T("gen.locked_soon");
                string text = "<b>" + g.Name + "</b>  " + GeneralText.EraName(g.Era) + "   [" + badge + "]" + (sel ? "   " + S.T("gen.selected") : "") +
                              (home.Length > 0 ? "\n<i>" + home + "</i>" : "") +
                              "\n" + S.F("gen.always", GeneralText.Passive(g)) +
                              "\n" + S.F("gen.once", g.Ability != null ? g.Ability.Name : "", GeneralText.Ability(g));
                bool old = GUI.enabled;
                GUI.enabled = old && unlocked;
                var portrait = Portrait(g.Id);
                float psz = 72f * _ui;
                var style = portrait != null ? PortraitCard(psz + pad) : _card;
                float ch = Mathf.Max(portrait != null ? psz + pad * 2 : 0f, CardHeight(g.Id, text, cardW - (portrait != null ? psz + pad : 0f), btnH, style));
                bool pressed = GUILayout.Button(text, style, Opt.H(ch));
                if (portrait != null && Event.current.type == EventType.Repaint)
                {
                    var lr = GUILayoutUtility.GetLastRect();
                    var pr = new Rect(lr.x + pad, lr.y + (lr.height - psz) / 2f, psz, psz);
                    GUI.DrawTexture(pr, portrait, ScaleMode.ScaleAndCrop);
                    var oldC = GUI.color; GUI.color = new Color(0.17f, 0.11f, 0.07f);
                    float b = 2f * _ui;
                    GUI.DrawTexture(new Rect(pr.x - b, pr.y - b, pr.width + 2 * b, b), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(pr.x - b, pr.yMax, pr.width + 2 * b, b), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(pr.x - b, pr.y, b, pr.height), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(pr.xMax, pr.y, b, pr.height), Texture2D.whiteTexture);
                    GUI.color = oldC;
                }
                if (pressed) { SetGeneral(g); _pickerOpen = false; }
                GUI.enabled = old;
                GUILayout.Space(pad);
            }
            GUILayout.Label("<i>" + S.T("gen.unranked_note") + "</i>", _small);
            EndTouchScroll("generals");
            GUILayout.Space(pad / 2);
            if (ShopMock.Enabled && GUILayout.Button(S.T("shop.open_mock"), _btnSmall, Opt.H(btnH))) OpenShop();
            if (GUILayout.Button(S.T("manual.close"), _button, Opt.H(btnH))) _pickerOpen = false;
            GUILayout.EndArea();
        }

        float CardHeight(string key, string text, float width, float btnH, GUIStyle style = null)
        {
            string k = key + "|" + Mathf.RoundToInt(width) + "|" + _textScale;
            if (!_genCardH.TryGetValue(k, out float hgt))
                _genCardH[k] = hgt = Mathf.Max(btnH * 1.6f, (style ?? _card).CalcHeight(new GUIContent(text), width));
            return hgt;
        }

        // Portraits (AI-painted busts, docs/design/ai-art-log.md) in Resources/Generals/Portraits/<id>.jpg; a general without one just has no picture.
        readonly Dictionary<string, Texture2D> _portraits = new Dictionary<string, Texture2D>();
        Texture2D Portrait(string id)
        {
            if (!_portraits.TryGetValue(id, out var t)) _portraits[id] = t = Resources.Load<Texture2D>("Generals/Portraits/" + id);
            return t;
        }

        GUIStyle _cardPortrait;
        float _cardPortraitKey;
        GUIStyle PortraitCard(float leftPad)
        {
            float key = leftPad + _textScale * 1000f;
            if (_cardPortrait == null || _cardPortraitKey != key)
            {
                _cardPortrait = new GUIStyle(_card);
                _cardPortrait.padding = new RectOffset(_card.padding.left + Mathf.RoundToInt(leftPad), _card.padding.right, _card.padding.top, _card.padding.bottom);
                _cardPortraitKey = key;
            }
            return _cardPortrait;
        }

        // ---------------------------------------------------------------- ability (during planning)

        bool HasAbility => _session != null && _session.PlayerGeneral != null && _session.PlayerGeneral.Ability != null;

        void DrawAbilityPanel(float w, float h, float pad, float btnH)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;
            var g = _session.PlayerGeneral;
            var panel = new Rect(w * 0.08f, h * 0.06f, w * 0.84f, h * 0.88f);
            Panel(panel);
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { _abilityOpen = false; e.Use(); return; }
            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 1.5f, panel.width - pad * 4, panel.height - pad * 3));
            var abilityPortrait = Portrait(g.Id);
            if (abilityPortrait != null)
            {
                GUILayout.BeginHorizontal();
                var pr = GUILayoutUtility.GetRect(72f * _ui, 72f * _ui, GUILayout.ExpandWidth(false));
                if (Event.current.type == EventType.Repaint)
                {
                    var oc = GUI.color; GUI.color = ArtKit.Ink;
                    GUI.DrawTexture(new Rect(pr.x - 2f, pr.y - 2f, pr.width + 4f, pr.height + 4f), Texture2D.whiteTexture);
                    GUI.color = oc;
                    GUI.DrawTexture(pr, abilityPortrait, ScaleMode.ScaleAndCrop);
                }
                GUILayout.Label(g.Name, _title);
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label(g.Name, _title);
            _scroll = TouchScroll(_scroll, "ability", Opt.ExpandH);
            GUILayout.Label("<b>" + S.T("gen.passive_title") + "</b>", _label);
            GUILayout.Label(GeneralText.Passive(g), _small);
            GUILayout.Space(pad / 2);
            GUILayout.Label("<b>" + g.Ability.Name + "</b>  (" + S.T("gen.once_per_battle") + ")", _label);
            GUILayout.Label(GeneralText.Ability(g), _small);
            GUILayout.Space(pad / 2);
            bool used = _session.AbilityUsed, queued = _session.PendingAbility != null;
            GUILayout.Label("<b>" + (used ? S.T("gen.state_used") : queued ? S.T("gen.state_queued") : S.T("gen.state_ready")) + "</b>", _label);
            EndTouchScroll("ability");
            GUILayout.Space(pad / 2);
            GUILayout.BeginHorizontal();
            if (!used && !queued)
            {
                bool targeted = g.Ability.Target != AbilityTarget.None;
                if (GUILayout.Button(targeted ? S.T("gen.choose_target") : S.T("gen.use_now"), _button, Opt.H(btnH)))
                {
                    if (targeted) { _abilityTargeting = true; _abilityOpen = false; ClearPreview(); _message = g.Ability.Target == AbilityTarget.Enemy ? S.T("gen.tap_enemy") : S.T("gen.tap_own"); RefreshHighlights(); }
                    else if (_session.TryUseAbility(null, out var err)) { _abilityOpen = false; _message = S.F("gen.queued_msg", g.Ability.Name); }
                    else _message = err;
                }
            }
            else if (queued && GUILayout.Button(S.T("gen.take_back"), _button, Opt.H(btnH))) { _session.ClearAbility(); _message = ""; }
            if (GUILayout.Button(S.T("manual.close"), _button, Opt.H(btnH))) _abilityOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>A tap while choosing the ability's target. Returns true when the tap was used.</summary>
        bool TapAbilityTarget(Hex h)
        {
            if (!_abilityTargeting) return false;
            _abilityTargeting = false;
            var target = _session.State.UnitAt(h);
            if (target == null) { _message = ""; return true; }
            if (_session.TryUseAbility(target.Id, out var err)) _message = S.F("gen.queued_msg", _session.PlayerGeneral.Ability.Name);
            else _message = err;
            return true;
        }
    }
}
