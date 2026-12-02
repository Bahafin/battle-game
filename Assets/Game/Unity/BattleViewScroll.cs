using System.Collections.Generic;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Finger-drag scrolling for IMGUI scroll views. Unity's GUILayout.ScrollView scrolls with the mouse wheel and by dragging
    /// its scroll bar, but not by dragging the content with a finger, which is how phones scroll. Use
    ///     pos = TouchScroll(pos, "id", options);  ...content...  EndTouchScroll("id");
    /// A drag that starts inside the view and moves a few points scrolls it, and the release that ends the drag is swallowed so a
    /// card or button under the finger is not pressed by accident. A tap that does not move still presses the button as before.
    /// Events are read before the scroll view begins, because inside it Unity moves the mouse position into scrolled content
    /// coordinates; the view's rectangle is taken after it ends, from the layout. It works with the mouse too.
    /// </summary>
    public sealed partial class BattleView
    {
        readonly Dictionary<string, Rect> _scrollRects = new Dictionary<string, Rect>();
        readonly Dictionary<string, Vector2> _scrollPos = new Dictionary<string, Vector2>();
        Texture2D _fadeTex;
        string _dragId;
        Vector2 _dragLast, _dragStart;
        bool _dragMoved;
        const float DragStartPoints = 10f;

        Vector2 TouchScroll(Vector2 position, string id, params GUILayoutOption[] options)
        {
            var e = Event.current;
            if (e.type != EventType.Repaint && e.type != EventType.Layout && _scrollRects.TryGetValue(id, out var rect))
            {
                switch (e.type)
                {
                    case EventType.MouseDown:
                        if (rect.Contains(e.mousePosition) && !OverScrollBar(rect, e.mousePosition))
                        {
                            _dragId = id;
                            _dragStart = _dragLast = e.mousePosition;
                            _dragMoved = false;
                        }
                        break;

                    case EventType.MouseDrag:
                        if (_dragId != id) break;
                        if (!_dragMoved && (e.mousePosition - _dragStart).magnitude > DragStartPoints * _ui)
                        {
                            _dragMoved = true;
                            GUIUtility.hotControl = 0; // let go of any button the press landed on
                        }
                        if (_dragMoved)
                        {
                            // Content follows the finger: dragging up moves the content up, which scrolls down.
                            position.y = Mathf.Max(0f, position.y - (e.mousePosition.y - _dragLast.y));
                            e.Use();
                        }
                        _dragLast = e.mousePosition;
                        break;

                    case EventType.MouseUp:
                        if (_dragId == id)
                        {
                            if (_dragMoved) e.Use(); // no click on whatever is under the finger
                            _dragId = null;
                            _dragMoved = false;
                        }
                        break;
                }
            }
            _scrollPos[id] = position;
            return GUILayout.BeginScrollView(position, options);
        }

        /// <summary>Ends the scroll view and remembers where it was drawn, for the next frame's events.</summary>
        void EndTouchScroll(string id)
        {
            // The last element inside the view tells how tall the content is, so we know whether more lies below.
            float contentBottom = Event.current.type == EventType.Repaint ? GUILayoutUtility.GetLastRect().yMax : 0f;
            GUILayout.EndScrollView();
            if (Event.current.type != EventType.Repaint) return;
            var view = GUILayoutUtility.GetLastRect();
            _scrollRects[id] = view;
            _scrollPos.TryGetValue(id, out var pos);
            if (contentBottom - pos.y > view.height + 6f) DrawMoreBelow(view);
        }

        /// <summary>A soft fade at the bottom edge of a scroll view that has more below, so a cut-off line reads as "scroll for more".</summary>
        void DrawMoreBelow(Rect view)
        {
            if (_fadeTex == null)
            {
                _fadeTex = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var c = ArtKit.Parchment;
                for (int y = 0; y < 32; y++) _fadeTex.SetPixel(0, y, new Color(c.r, c.g, c.b, Mathf.SmoothStep(0f, 1f, 1f - y / 31f)));
                _fadeTex.Apply();
            }
            float h = Mathf.Min(view.height * 0.4f, 30f * _ui);
            var r = new Rect(view.x, view.yMax - h, view.width - 18f * _ui, h);
            GUI.DrawTexture(r, _fadeTex);
        }

        /// <summary>The scroll bar is on the right edge; dragging it keeps Unity's own behaviour.</summary>
        bool OverScrollBar(Rect rect, Vector2 mouse) => mouse.x > rect.xMax - 18f * _ui;
    }
}
