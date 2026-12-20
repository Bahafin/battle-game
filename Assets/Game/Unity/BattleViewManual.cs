using BattleGame.Core.Rules;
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
            GUILayout.Label(S.F("manual.header", _manualPage + 1, n, ManualContent.Title(_manualPage)), w < h ? SmallTitle() : _title);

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
                bool galleryDone = false;
                foreach (var block in ManualContent.Blocks(_manualPage))
                {
                    if (!galleryDone && block.CompactHeader != null) { galleryDone = true; DrawUnitGallery(inner); }
                    if (block.Rows == null) { GUILayout.Label(block.Text, _small); GUILayout.Space(6f * _ui); continue; }
                    int cols = block.Rows[0].Length;
                    float first = cols > 3 ? inner * 0.22f : inner * 0.34f;
                    float other = (inner - first) / Mathf.Max(1, cols - 1);
                    // A wide rating table on a narrow screen: 3-letter column heads and one letter per rating, with a key underneath.
                    bool compact = false;
                    if (block.CompactHeader != null)
                    {
                        // Compact when any heading or rating word is wider than its column (measured, so it holds at any text size and screen).
                        for (int c = 1; c < cols && !compact; c++)
                        {
                            if (_small.CalcSize(new GUIContent("<b>" + block.Rows[0][c] + "</b>")).x > other - 4f * _ui) compact = true;
                            for (int r = 1; r < block.Rows.Count && !compact; r++)
                                if (c < block.Rows[r].Length && _small.CalcSize(new GUIContent(block.Rows[r][c])).x > other - 4f * _ui) compact = true;
                        }
                    }
                    int fitSize = _small.fontSize;
                    if (compact) { first = inner * (cols > 8 ? 0.27f : 0.28f); other = (inner - first - 24f * _ui) / (cols - 1); }
                    for (int r = 0; r < block.Rows.Count; r++)
                    {
                        GUILayout.BeginHorizontal();
                        for (int c = 0; c < cols; c++)
                        {
                            if (compact && r == 0 && c == 0) fitSize = FitFont(block, first, other);
                            string cell = c < block.Rows[r].Length ? block.Rows[r][c] : "";
                            if (compact) cell = r == 0 ? block.CompactHeader[c] : c == 0 ? cell : (cell.Length > 0 ? cell.Substring(0, 1) : cell);
                            if (r == 0 || c == 0) cell = "<b>" + cell + "</b>";
                            GUILayout.Label(cell, compact ? NoWrapCell(fitSize) : _small, Opt.W(c == 0 ? first : other));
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

        /// <summary>A grid of the painted unit pictures with their names, above the first what-beats-what table (docs/design/unit-art-plan.md).</summary>
        void DrawUnitGallery(float inner)
        {
            var units = RulesReference.Units();
            int maxCols = Mathf.Clamp(Mathf.FloorToInt(inner / (100f * _ui)), 2, units.Count);
            int rowsN = Mathf.CeilToInt(units.Count / (float)maxCols);
            int cols = Mathf.CeilToInt(units.Count / (float)rowsN);
            float cell = (inner - 16f * _ui) / cols;
            float pic = Mathf.Min(cell - 8f * _ui, 84f * _ui);
            var cap = new GUIStyle(_small) { alignment = TextAnchor.UpperCenter, wordWrap = true, margin = new RectOffset(0, 0, 0, 0) };
            for (int i = 0; i < units.Count; i += cols)
            {
                GUILayout.BeginHorizontal();
                for (int c = 0; c < cols; c++)
                {
                    GUILayout.BeginVertical(Opt.W(cell));
                    if (i + c < units.Count)
                    {
                        var u = units[i + c];
                        var tex = UnitArt(u.Id, UnitType.Infantry);
                        var r = GUILayoutUtility.GetRect(cell, pic);
                        if (tex != null && Event.current.type == EventType.Repaint)
                        {
                            var pr = new Rect(r.x + (cell - pic) / 2f, r.y, pic, pic);
                            GUI.DrawTexture(pr, tex, ScaleMode.ScaleAndCrop);
                            var old = GUI.color; GUI.color = new Color(0.17f, 0.11f, 0.07f);
                            float bw = 2f * _ui;
                            GUI.DrawTexture(new Rect(pr.x - bw, pr.y - bw, pr.width + 2 * bw, bw), Texture2D.whiteTexture);
                            GUI.DrawTexture(new Rect(pr.x - bw, pr.yMax, pr.width + 2 * bw, bw), Texture2D.whiteTexture);
                            GUI.DrawTexture(new Rect(pr.x - bw, pr.y, bw, pr.height), Texture2D.whiteTexture);
                            GUI.DrawTexture(new Rect(pr.xMax, pr.y, bw, pr.height), Texture2D.whiteTexture);
                            GUI.color = old;
                        }
                        GUILayout.Label("<b>" + u.Name + "</b>", cap, Opt.W(cell));
                    }
                    GUILayout.EndVertical();
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4f * _ui);
            }
            GUILayout.Space(6f * _ui);
        }

        GUIStyle _noWrapCell;
        GUIStyle NoWrapCell(int size)
        {
            if (_noWrapCell == null || _noWrapCell.fontSize != size)
                _noWrapCell = new GUIStyle(_small) { fontSize = size, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, _small.padding.top, _small.padding.bottom) };
            return _noWrapCell;
        }

        /// <summary>The largest font (down to 9) at which every compact heading and the longest row label fit their columns.</summary>
        int FitFont(ManualBlock block, float first, float other)
        {
            var probe = new GUIStyle(_small) { wordWrap = false };
            for (int size = _small.fontSize; size > 9; size--)
            {
                probe.fontSize = size;
                bool ok = true;
                for (int c = 1; c < block.CompactHeader.Length && ok; c++)
                    if (probe.CalcSize(new GUIContent("<b>" + block.CompactHeader[c] + "</b>")).x > other) ok = false;
                for (int r = 1; r < block.Rows.Count && ok; r++)
                    if (probe.CalcSize(new GUIContent("<b>" + block.Rows[r][0] + "</b>")).x > first) ok = false;
                if (ok) return size;
            }
            return 9;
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
