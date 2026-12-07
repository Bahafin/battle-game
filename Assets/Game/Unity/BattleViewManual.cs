using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The in-game Manual: a paged overlay for new players, reachable from the title ("How to play"), from Settings and from the "?" button in
    /// a battle. Phone first: one page at a time, Previous / Contents / Next / Close at the bottom, native-feel scrolling inside a page,
    /// Escape (Android back) to leave. Page text comes from <see cref="ManualContent"/>.
    /// </summary>
    public sealed partial class BattleView
    {
        bool _manualOpen, _manualContents;
        int _manualPage;
        Vector2 _manualScroll;

        void OpenManual(int page = 0)
        {
            _manualOpen = true;
            ManualGoto(page);
        }

        void ManualGoto(int page)
        {
            _manualPage = Mathf.Clamp(page, 0, ManualContent.Count - 1);
            _manualContents = false;
            _manualScroll = Vector2.zero;
            _scrollPos.Remove("manual");
        }

        void DrawManual(float w, float h, float pad, float btnH)
        {
            var dim = new Rect(0, 0, w, h);
            _uiRectsNext.Add(new Rect(dim.x + _safe.x, dim.y + _safe.y, dim.width, dim.height));
            var oldCol = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(dim, Texture2D.whiteTexture);
            GUI.color = oldCol;

            var panel = new Rect(w * 0.05f, h * 0.04f, w * 0.9f, h * 0.92f);
            Panel(panel);
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { _manualOpen = false; e.Use(); return; }

            GUILayout.BeginArea(new Rect(panel.x + pad * 2, panel.y + pad * 1.5f, panel.width - pad * 4, panel.height - pad * 3));
            int n = ManualContent.Count;
            GUILayout.Label(S.F("manual.header", _manualPage + 1, n, ManualContent.Title(_manualPage)), _title);

            _manualScroll = TouchScroll(_manualScroll, "manual", Opt.ExpandH);
            if (_manualContents)
            {
                for (int i = 0; i < n; i++)
                {
                    if (GUILayout.Button((i + 1) + ".  " + ManualContent.Title(i), _button, Opt.H(btnH))) ManualGoto(i);
                    GUILayout.Space(pad / 2);
                }
                DrawLegalLinks(btnH);
            }
            else
            {
                float inner = panel.width - pad * 4 - 22f * _ui;
                foreach (var block in ManualContent.Blocks(_manualPage))
                {
                    if (block.Rows == null) { GUILayout.Label(block.Text, _small); GUILayout.Space(6f * _ui); continue; }
                    int cols = block.Rows[0].Length;
                    float first = cols > 3 ? inner * 0.22f : inner * 0.34f;
                    float other = (inner - first) / Mathf.Max(1, cols - 1);
                    // A wide rating table on a narrow screen: 3-letter column heads and one letter per rating, with a key underneath.
                    bool compact = block.CompactHeader != null && other < 60f * _ui;
                    if (compact) { first = inner * (cols > 8 ? 0.27f : 0.28f); other = (inner - first - 24f * _ui) / (cols - 1); }
                    for (int r = 0; r < block.Rows.Count; r++)
                    {
                        GUILayout.BeginHorizontal();
                        for (int c = 0; c < cols; c++)
                        {
                            string cell = c < block.Rows[r].Length ? block.Rows[r][c] : "";
                            if (compact) cell = r == 0 ? block.CompactHeader[c] : c == 0 ? cell : (cell.Length > 0 ? cell.Substring(0, 1) : cell);
                            if (r == 0 || c == 0) cell = "<b>" + cell + "</b>";
                            GUILayout.Label(cell, compact ? NoWrapCell() : _small, Opt.W(c == 0 ? first : other));
                        }
                        GUILayout.EndHorizontal();
                    }
                    if (compact) GUILayout.Label("<i>" + S.T("manual.rating.key") + "</i>", _small);
                    GUILayout.Space(8f * _ui);
                }
                GUILayout.Space(pad);
            }
            EndTouchScroll("manual");

            GUILayout.Space(pad / 2);
            int pick = ButtonRowEnabled(btnH,
                new[] { S.T("manual.previous"), _manualContents ? S.T("manual.page") : S.T("manual.contents"), S.T("manual.next"), S.T("manual.close") },
                new[] { _manualPage > 0 && !_manualContents, true, _manualPage < n - 1 && !_manualContents, true });
            if (pick == 0) ManualGoto(_manualPage - 1);
            else if (pick == 1) { bool open = !_manualContents; ManualGoto(_manualPage); _manualContents = open; }
            else if (pick == 2) ManualGoto(_manualPage + 1);
            else if (pick == 3) _manualOpen = false;
            GUILayout.EndArea();
        }

        GUIStyle _noWrapCell;
        GUIStyle NoWrapCell()
        {
            if (_noWrapCell == null || _noWrapCell.fontSize != _small.fontSize)
                _noWrapCell = new GUIStyle(_small) { wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, _small.padding.top, _small.padding.bottom) };
            return _noWrapCell;
        }

        /// <summary>A row of equal buttons where some can be greyed out; returns the index pressed, or -1.</summary>
        int ButtonRowEnabled(float height, string[] labels, bool[] enabled)
        {
            var row = GUILayoutUtility.GetRect(1f, height, GUILayout.ExpandWidth(true));
            float gap = 4f * _ui;
            float bw = (row.width - gap * (labels.Length - 1)) / labels.Length;
            int pressed = -1;
            bool old = GUI.enabled;
            for (int i = 0; i < labels.Length; i++)
            {
                GUI.enabled = old && enabled[i];
                if (GUI.Button(new Rect(row.x + i * (bw + gap), row.y, bw, row.height), labels[i], _btnSmall)) pressed = i;
            }
            GUI.enabled = old;
            return pressed;
        }
    }
}
