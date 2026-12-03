using System.Collections.Generic;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Native-feeling scrolling for IMGUI scroll views. Use
    ///     pos = TouchScroll(pos, "id", options);  ...content...  EndTouchScroll("id");
    /// What it does:
    /// - the content follows the finger 1:1; the drag can start anywhere in the view, including on a button or card;
    /// - a press that moves less than <see cref="DragStartPoints"/> is still a tap and presses the button; once it moves further
    ///   it is a scroll and the button under the finger is released without firing;
    /// - a flick keeps going and slows down (kinetic scrolling), and a touch while it moves stops it;
    /// - the mouse wheel scrolls (Windows, macOS), a few lines per notch;
    /// - Unity's thin scroll bar is hidden; a wider indicator shows while the view moves and fades out afterwards, so nobody has to aim for a bar;
    /// - the scroll position is kept inside the content, and a view registers its rectangle as UI so the map under it never pans.
    /// Events are read before the scroll view begins, because inside it Unity moves the mouse position into scrolled content
    /// coordinates; the view's rectangle and content height are taken after it ends, from the layout. See <c>docs/design/ux-revamp.md</c>.
    /// </summary>
    public sealed partial class BattleView
    {
        readonly Dictionary<string, Rect> _scrollRects = new Dictionary<string, Rect>();
        readonly Dictionary<string, Vector2> _scrollPos = new Dictionary<string, Vector2>();
        readonly Dictionary<string, float> _scrollMax = new Dictionary<string, float>();
        readonly Dictionary<string, float> _scrollShown = new Dictionary<string, float>();
        Texture2D _fadeTex;
        string _dragId;
        Vector2 _dragLast, _dragStart;
        bool _dragMoved;
        float _dragVelocity;      // points per second, positive = content moving down the screen
        float _dragTime;
        string _flingId;
        float _flingVelocity;
        int _flingFrame = -1;

        const float DragStartPoints = 8f;     // under this a press is a tap
        const float WheelPoints = 54f;        // per wheel notch
        const float FlingStopSpeed = 30f;     // points per second
        const float FlingDecay = 3.2f;        // exponential: speed halves in about 0.22 s
        const float MinFlingSpeed = 220f;     // a slower release just stops

        /// <summary>True when a scroll view is being dragged or still gliding, so the page behind should not react.</summary>
        bool ScrollBusy => _dragMoved || _flingId != null;

        Vector2 TouchScroll(Vector2 position, string id, params GUILayoutOption[] options)
        {
            var e = Event.current;
            _scrollMax.TryGetValue(id, out float max);
            if (e.type != EventType.Layout && e.type != EventType.Repaint && _scrollRects.TryGetValue(id, out var rect))
            {
                switch (e.type)
                {
                    case EventType.MouseDown:
                        if (rect.Contains(e.mousePosition))
                        {
                            _dragId = id;
                            _dragStart = _dragLast = e.mousePosition;
                            _dragMoved = false;
                            _dragVelocity = 0f;
                            _dragTime = Time.unscaledTime;
                            if (_flingId == id) _flingId = null;   // touching stops a glide
                        }
                        break;

                    case EventType.MouseDrag:
                        if (_dragId != id) break;
                        if (!_dragMoved && (e.mousePosition - _dragStart).magnitude > DragStartPoints * _ui)
                        {
                            _dragMoved = true;
                            GUIUtility.hotControl = 0;  // let go of any button the press landed on
                            _dragLast = _dragStart;     // so the content catches up by the whole distance, no jump left behind
                        }
                        if (_dragMoved)
                        {
                            float dy = e.mousePosition.y - _dragLast.y;
                            position.y = Mathf.Clamp(position.y - dy, 0f, max);
                            float now = Time.unscaledTime, dt = Mathf.Max(0.001f, now - _dragTime);
                            _dragVelocity = Mathf.Lerp(_dragVelocity, dy / dt, 0.4f);
                            _dragTime = now;
                            _scrollShown[id] = now;
                            e.Use();
                        }
                        _dragLast = e.mousePosition;
                        break;

                    case EventType.MouseUp:
                        if (_dragId == id)
                        {
                            if (_dragMoved)
                            {
                                e.Use();  // no click on whatever is under the finger
                                // A pause before release means the finger stopped, so there is no glide.
                                bool stale = Time.unscaledTime - _dragTime > 0.08f;
                                if (!stale && Mathf.Abs(_dragVelocity) > MinFlingSpeed * _ui) { _flingId = id; _flingVelocity = _dragVelocity; }
                            }
                            _dragId = null;
                            _dragMoved = false;
                        }
                        break;

                    case EventType.ScrollWheel:
                        if (rect.Contains(e.mousePosition))
                        {
                            position.y = Mathf.Clamp(position.y + e.delta.y * WheelPoints * _ui / 3f, 0f, max);
                            _scrollShown[id] = Time.unscaledTime;
                            e.Use();
                        }
                        break;
                }
            }

            // Glide: advance once per frame (this method runs for Layout and Repaint both).
            if (_flingId == id && _flingFrame != Time.frameCount && e.type == EventType.Layout)
            {
                _flingFrame = Time.frameCount;
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float next = position.y - _flingVelocity * dt;
                position.y = Mathf.Clamp(next, 0f, max);
                _scrollShown[id] = Time.unscaledTime;
                _flingVelocity *= Mathf.Exp(-FlingDecay * dt);
                if (Mathf.Abs(_flingVelocity) < FlingStopSpeed * _ui || next < 0f || next > max) _flingId = null;
            }

            if (_scrollMax.ContainsKey(id)) position.y = Mathf.Clamp(position.y, 0f, max);
            _scrollPos[id] = position;
            // No Unity scroll bars: the content is dragged, and the indicator is drawn by EndTouchScroll.
            return GUILayout.BeginScrollView(position, false, false, GUIStyle.none, GUIStyle.none, options);
        }

        /// <summary>Ends the scroll view, remembers where it was drawn and how tall its content is, and draws the indicator and the fade.</summary>
        void EndTouchScroll(string id)
        {
            // The last element inside the view tells how tall the content is, so we know whether more lies below.
            float contentBottom = Event.current.type == EventType.Repaint ? GUILayoutUtility.GetLastRect().yMax : 0f;
            GUILayout.EndScrollView();
            if (_scrollRects.TryGetValue(id, out var known)) _uiRectsNext.Add(new Rect(known.x + _safe.x, known.y + _safe.y, known.width, known.height));
            if (Event.current.type != EventType.Repaint) return;
            var view = GUILayoutUtility.GetLastRect();
            _scrollRects[id] = view;
            _scrollMax[id] = Mathf.Max(0f, contentBottom + 4f - view.height);
            _scrollPos.TryGetValue(id, out var pos);
            if (_scrollMax[id] <= 1f) return;
            if (pos.y < _scrollMax[id] - 6f) DrawMoreBelow(view);
            DrawScrollIndicator(id, view, pos.y, contentBottom + 4f);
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
            GUI.DrawTexture(new Rect(view.x, view.yMax - h, view.width, h), _fadeTex);
        }

        /// <summary>A wide rounded thumb on the right edge that shows while the view moves and fades out about a second later.</summary>
        void DrawScrollIndicator(string id, Rect view, float posY, float contentHeight)
        {
            if (!_scrollShown.TryGetValue(id, out float last)) return;
            float age = Time.unscaledTime - last;
            bool active = _dragId == id && _dragMoved || _flingId == id;
            float alpha = active ? 1f : Mathf.Clamp01(1f - (age - 0.7f) / 0.5f);
            if (alpha <= 0.01f) return;
            float w = 7f * _ui;
            float thumbH = Mathf.Max(36f * _ui, view.height * view.height / contentHeight);
            float t = Mathf.Clamp01(posY / Mathf.Max(1f, contentHeight - view.height));
            float y = view.y + 3f * _ui + (view.height - 6f * _ui - thumbH) * t;
            var r = new Rect(view.xMax - w - 3f * _ui, y, w, thumbH);
            var old = GUI.color;
            var ink = ArtKit.Ink;
            GUI.color = new Color(ink.r, ink.g, ink.b, 0.55f * alpha);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color, Vector4.zero, new Vector4(w / 2f, w / 2f, w / 2f, w / 2f));
            GUI.color = old;
        }
    }
}
