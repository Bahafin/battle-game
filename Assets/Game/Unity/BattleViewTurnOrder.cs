using System.Collections.Generic;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The turn-order strip (docs/design/turn-order.md, phase 1): who acts in which order this turn, shown as a row of chips across the top of the
    /// battle screen and as a number on every token. View only: the order is TurnOrder.Nominal, nothing here touches the rules. During the replay
    /// the formation that is acting is highlighted (chip enlarged, number pulsing) and finished ones fade.
    /// </summary>
    public sealed partial class BattleView
    {
        // Literal keys, so the string-table test sees them as used (TurnOrder.ClassLabelKey gives the same names).
        static readonly string[] ClassKeys = { "turnorder.class.0", "turnorder.class.1", "turnorder.class.2", "turnorder.class.3" };
        List<TurnSlot> _orderSlots = new List<TurnSlot>();
        int _orderKey = -1;
        float _stripScroll;
        string _actingId;
        readonly HashSet<string> _acted = new HashSet<string>();
        bool _stripDragging, _stripMoved;
        Vector2 _stripDown;
        float _stripLastX;
        float _topRowH, _stripH;

        /// <summary>Recompute the nominal order at the start of each planning turn; replay keeps the order of the turn being played.</summary>
        void UpdateTurnOrder()
        {
            if (UnitTurn && _mode != Mode.Deploy) { if (_mode == Mode.Command || _mode == Mode.Replay) UtUpdateQueue(); return; } // the live queue
            if (_mode != Mode.Command && _mode != Mode.Deploy) return;
            var state = _session.State;
            int key = state.Turn * 8 + (int)_mode;
            foreach (var u in state.Units) if (u.OnField) key = key * 31 + u.Id.GetHashCode();
            if (key == _orderKey) return;
            _orderKey = key;
            _orderSlots = TurnOrder.Nominal(state);
            _acted.Clear();
            _actingId = null;
            ApplyOrderNumbers();
        }

        void ApplyOrderNumbers()
        {
            foreach (var kv in _tokens) kv.Value.SetOrderNumber(0, false);
            for (int i = 0; i < _orderSlots.Count; i++)
            {
                if (!_tokens.TryGetValue(_orderSlots[i].UnitId, out var tok)) continue;
                var f = _session.State.Find(_orderSlots[i].UnitId);
                tok.SetOrderNumber(i + 1, f != null && f.State == FormationState.Routing);
            }
        }

        void NoteActing(BattleEvent ev)
        {
            if (ev.UnitId == null) return;
            if (ev.Kind != BattleEventKind.Moved && ev.Kind != BattleEventKind.Attacked && ev.Kind != BattleEventKind.Rallied) return;
            if (ev.UnitId == _actingId) return;
            if (_actingId != null) { _acted.Add(_actingId); if (_tokens.TryGetValue(_actingId, out var prev)) prev.SetActing(false, 0f); }
            _actingId = ev.UnitId;
        }

        void ClearActing()
        {
            if (_actingId != null && _tokens.TryGetValue(_actingId, out var t)) t.SetActing(false, 0f);
            _actingId = null;
            _acted.Clear();
        }

        /// <summary>Pulse the acting token's number once a frame.</summary>
        void TickActingPulse()
        {
            if (_actingId != null && _tokens.TryGetValue(_actingId, out var t)) t.SetActing(true, _reduceMotion ? 0f : Time.unscaledTime);
        }

        void DrawTurnStrip(Rect strip, float pad)
        {
            if (_orderSlots.Count == 0) return;
            _uiRectsNext.Add(new Rect(strip.x + _safe.x, strip.y + _safe.y, strip.width, strip.height));
            var e = Event.current;
            float chip = strip.height - pad * 0.5f;
            bool live = UnitTurn && _mode != Mode.Deploy && _chips != null && _chips.Count == _orderSlots.Count;   // unit turn: one plain queue, no class groups
            float gap = 4f * _ui, classGap = live ? 0f : 54f * _ui * Mathf.Max(1f, _textScale);
            float labelW = 70f * _ui * Mathf.Max(1f, _textScale);

            // Total length, for clamping the scroll.
            float total = labelW;
            int lastClass = -1;
            foreach (var s in _orderSlots) { if (s.InitiativeClass != lastClass) total += classGap; total += chip + gap; lastClass = s.InitiativeClass; }
            float maxScroll = Mathf.Max(0f, total - strip.width + pad);
            _stripScroll = Mathf.Clamp(_stripScroll, 0f, maxScroll);

            // Touch: drag along the strip to scroll it; a press that barely moves selects the chip under it.
            if (e.type == EventType.MouseDown && strip.Contains(e.mousePosition)) { _stripDragging = true; _stripMoved = false; _stripDown = e.mousePosition; _stripLastX = e.mousePosition.x; e.Use(); }
            else if (_stripDragging && e.type == EventType.MouseDrag)
            {
                if (!_stripMoved && Mathf.Abs(e.mousePosition.x - _stripDown.x) > 8f * _ui) _stripMoved = true;
                if (_stripMoved) { _stripScroll = Mathf.Clamp(_stripScroll - (e.mousePosition.x - _stripLastX), 0f, maxScroll); }
                _stripLastX = e.mousePosition.x;
                e.Use();
            }
            else if (_stripDragging && e.type == EventType.MouseUp)
            {
                _stripDragging = false;
                if (!_stripMoved) TapStrip(e.mousePosition.x - strip.x + _stripScroll, chip, gap, classGap, labelW);
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && strip.Contains(e.mousePosition)) { _stripScroll = Mathf.Clamp(_stripScroll + e.delta.y * 30f * _ui, 0f, maxScroll); e.Use(); }

            if (e.type != EventType.Repaint) return;
            GUI.BeginGroup(strip);
            var old = GUI.color;
            int player = _session.PlayerSide;
            // Who leads: the first slot's side.
            bool youLead = _orderSlots[0].Side == player;
            var chips = UnitTurn && _mode != Mode.Deploy && _chips != null && _chips.Count == _orderSlots.Count ? _chips : null;
            GUI.Label(new Rect(-_stripScroll, 0, labelW, strip.height), chips != null ? S.F("ut.queue_label", Mathf.Min(_mode == Mode.Replay ? _utRound : _session.State.Turn, _def.MaxTurns))
                                                                                          : youLead ? S.T("turnorder.you_lead") : S.T("turnorder.foe_leads"), _small);
            float x = labelW - _stripScroll;
            lastClass = -1;
            for (int i = 0; i < _orderSlots.Count; i++)
            {
                var s = _orderSlots[i];
                if (classGap > 0f && s.InitiativeClass != lastClass) { GUI.color = new Color(1f, 1f, 1f, 0.85f); GUI.Label(new Rect(x, 0, classGap, strip.height), S.T(ClassKeys[Mathf.Clamp(s.InitiativeClass, 0, 3)]), _small); x += classGap; }
                lastClass = s.InitiativeClass;
                var f = _session.State.Find(s.UnitId);
                bool routing = f != null && f.State == FormationState.Routing;
                var qc = chips != null ? chips[i] : null;
                bool acting = qc != null ? qc.Current : s.UnitId == _actingId, done = qc != null ? qc.Done : _acted.Contains(s.UnitId);
                float size = acting ? chip : chip * 0.9f;
                var r = new Rect(x, (strip.height - size) / 2f, size, size);
                if (r.xMax >= 0 && r.x <= strip.width)
                {
                    float a = routing ? 0.45f : done ? 0.5f : 1f;
                    var side = UnitToken.SideColors[s.Side];
                    GUI.color = new Color(side.r, side.g, side.b, a);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    bool mine = s.Side == player;
                    float bw = (mine ? 3f : 1.5f) * _ui;
                    GUI.color = new Color(0.1f, 0.07f, 0.04f, a);
                    if (mine) DrawSolidBorder(r, bw);
                    else DrawDashedBorder(r, bw);
                    bool picked = (_selected ?? _inspected) != null && (_selected ?? _inspected).Id == s.UnitId;
                    if (picked) { GUI.color = new Color(1f, 1f, 1f, 1f); DrawSolidBorder(new Rect(r.x - 3f * _ui, r.y - 3f * _ui, r.width + 6f * _ui, r.height + 6f * _ui), 2f * _ui); }
                    if (acting)
                    {
                        float pulse = _reduceMotion ? 1f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                        GUI.color = new Color(1f, 0.95f, 0.4f, 0.5f + 0.5f * pulse);
                        float w2 = 4f * _ui;
                        GUI.DrawTexture(new Rect(r.x - w2, r.y - w2, r.width + w2 * 2, w2), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(r.x - w2, r.yMax, r.width + w2 * 2, w2), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(r.x - w2, r.y, w2, r.height), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(r.xMax, r.y, w2, r.height), Texture2D.whiteTexture);
                    }
                    // The unit's icon, white, with its number in the corner.
                    if (f != null)
                    {
                        var tex = ArtKit.IconMaterial(f.Profile).mainTexture;
                        GUI.color = new Color(1f, 1f, 1f, a);
                        if (tex != null) GUI.DrawTexture(new Rect(r.x + r.width * 0.3f, r.y + r.height * 0.32f, r.width * 0.64f, r.height * 0.64f), tex, ScaleMode.ScaleToFit, true);
                    }
                    GUI.color = new Color(1f, 1f, 1f, a);
                    if (chips == null) GUI.Label(new Rect(r.x + bw + 1f * _ui, r.y + bw * 0.5f, r.width, r.height * 0.6f), "<b>" + (i + 1) + "</b>", NumStyle(chip));
                    // Live queue marks, drawn in code and never colour alone: a tick for finished, two bars for "waited", a wider frame for the one to act.
                    if (qc != null && qc.Done) DrawTick(r, new Color(1f, 1f, 1f, 1f));
                    else if (qc != null && qc.Waited) DrawWaitMark(r, 1f);
                    if (qc != null && qc.Current)
                    {
                        GUI.color = new Color(1f, 1f, 1f, 1f);
                        float cw = 2f * _ui;
                        GUI.DrawTexture(new Rect(r.x - cw - 4f * _ui, r.y - cw - 4f * _ui, r.width + 2 * (cw + 4f * _ui), cw), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(r.x - cw - 4f * _ui, r.yMax + 4f * _ui, r.width + 2 * (cw + 4f * _ui), cw), Texture2D.whiteTexture);
                    }
                }
                x += chip + gap;
            }
            GUI.color = old;
            GUI.EndGroup();
        }

        static void DrawSolidBorder(Rect r, float bw)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, bw), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - bw, r.width, bw), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, bw, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - bw, r.y, bw, r.height), Texture2D.whiteTexture);
        }

        /// <summary>Enemy side: a dashed border, so side reads by pattern as well as colour.</summary>
        static void DrawDashedBorder(Rect r, float bw)
        {
            float dash = Mathf.Max(3f, r.width / 7f);
            for (float x = r.x; x < r.xMax; x += dash * 2f)
            {
                float w = Mathf.Min(dash, r.xMax - x);
                GUI.DrawTexture(new Rect(x, r.y, w, bw), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x, r.yMax - bw, w, bw), Texture2D.whiteTexture);
            }
            for (float y = r.y; y < r.yMax; y += dash * 2f)
            {
                float h = Mathf.Min(dash, r.yMax - y);
                GUI.DrawTexture(new Rect(r.x, y, bw, h), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.xMax - bw, y, bw, h), Texture2D.whiteTexture);
            }
        }

        GUIStyle _stripNum;
        GUIStyle NumStyle(float chip)
        {
            int size = Mathf.Max(10, Mathf.RoundToInt(chip * 0.42f));
            if (_stripNum == null || _stripNum.fontSize != size)
            {
                _stripNum = new GUIStyle(_small) { fontSize = size, alignment = TextAnchor.UpperLeft, wordWrap = false, clipping = TextClipping.Overflow, richText = true };
                _stripNum.normal.textColor = Color.white;
            }
            return _stripNum;
        }

        void TapStrip(float xInContent, float chip, float gap, float classGap, float labelW)
        {
            float x = labelW;
            int lastClass = -1;
            bool live = UnitTurn && _mode != Mode.Deploy && _chips != null && _chips.Count == _orderSlots.Count;
            if (live) classGap = 0f;
            for (int i = 0; i < _orderSlots.Count; i++)
            {
                if (_orderSlots[i].InitiativeClass != lastClass) x += classGap;
                lastClass = _orderSlots[i].InitiativeClass;
                if (xInContent >= x && xInContent < x + chip + gap)
                {
                    var f = _session.State.Find(_orderSlots[i].UnitId);
                    if (f == null || !f.OnField) return;
                    if (UnitTurn) { _rig.Focus(HexLayout.ToWorld(f.Position), 0.25f); return; } // unit-turn: only the formation to act is selected; a chip just shows where a formation is
                    if (_mode == Mode.Command && f.Side == _session.PlayerSide) Select(f);
                    else { _rig.Focus(HexLayout.ToWorld(f.Position), 0.25f); if (_mode == Mode.Command) { _inspected = f; _selected = null; RefreshHighlights(); } }
                    return;
                }
                x += chip + gap;
            }
        }
    }
}
