using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Orthographic battle camera. The map fills the screen; on phones the default zoom keeps a hex at least 44 points
    /// tall. Supports pan, zoom about a point, smooth focus on the action during the replay, and clamps to the map.
    /// Zoom and pan are helpers only: the default framing and the forgiving hit-test work without them.
    /// </summary>
    public sealed class CameraRig
    {
        public const float MinTapPoints = 44f;
        const float HexHeight = 1.7320508f; // flat-top hex of radius 1

        readonly Camera _cam;
        Vector3 _min, _max;
        Quaternion _rotation = Quaternion.identity;
        Vector2 _center;
        float _size = 10f;
        Vector2? _targetCenter;
        float? _targetSize;
        bool _configured;

        public CameraRig(Camera cam) { _cam = cam; }

        /// <summary>Screen pixels per UI point (1 on desktop, about 2-3 on phones).</summary>
        public static float PixelsPerPoint
        {
            get
            {
                if (ShotOptions.UiScale > 0f) return ShotOptions.UiScale;
                float dpi = Screen.dpi;
                return dpi > 0 ? Mathf.Clamp(dpi / 160f, 1f, 4f) : 1f;
            }
        }

        public float Size => _size;
        public Quaternion Rotation => _rotation;

        public void Configure(Vector3 mapMin, Vector3 mapMax, Quaternion rotation)
        {
            _min = mapMin;
            _max = mapMax;
            _rotation = rotation;
            _configured = true;
            _center = (Vector2)((_min + _max) / 2f);
            _size = FitSize;
            Apply();
        }

        public void SetRotation(Quaternion r) { _rotation = r; Apply(); }

        float ViewH => Mathf.Max(1f, _cam.pixelRect.height);
        float ViewW => Mathf.Max(1f, _cam.pixelRect.width);
        float Aspect => ViewW / ViewH;

        /// <summary>The camera's viewport in screen pixels (bottom-left origin): the only area the map is drawn in.</summary>
        public Rect ViewPixels => _cam.pixelRect;

        /// <summary>
        /// Limits the camera to a part of the screen so UI bands never cover the map. Keeps the on-screen size of hexes
        /// the same when the viewport height changes (a new band appearing does not zoom the map).
        /// </summary>
        public void SetViewport(NormRect r)
        {
            var nr = new Rect(r.X, r.Y, Mathf.Max(0.01f, r.W), Mathf.Max(0.01f, r.H));
            var cur = _cam.rect;
            if (Mathf.Abs(cur.x - nr.x) < 1e-5f && Mathf.Abs(cur.y - nr.y) < 1e-5f && Mathf.Abs(cur.width - nr.width) < 1e-5f && Mathf.Abs(cur.height - nr.height) < 1e-5f) return;
            float oldH = ViewH;
            _cam.rect = nr;
            float newH = ViewH;
            if (_configured) _size = Mathf.Clamp(_size * newH / oldH, MinSize, MaxSize);
            if (_targetSize.HasValue) _targetSize = Mathf.Clamp(_targetSize.Value * newH / oldH, MinSize, MaxSize);
            if (_configured) { Clamp(); Apply(); }
        }

        /// <summary>Orthographic size that shows the whole field, leaving a thin strip for the top HUD.</summary>
        public float FitSize
        {
            get
            {
                float halfW = (_max.x - _min.x) / 2f + 1.1f;
                float halfH = (_max.y - _min.y) / 2f + 1.1f;
                return Mathf.Max(halfH / 0.97f, halfW / Aspect / 0.98f);
            }
        }

        /// <summary>Largest orthographic size at which a hex is still at least 44 points tall.</summary>
        public float TapSafeSize => HexHeight * ViewH / (2f * MinTapPoints * PixelsPerPoint);

        float MinSize => 3.2f;
        float MaxSize => FitSize * 1.15f;

        /// <summary>Default framing: the whole field if hexes are big enough, else zoomed in on the given point.</summary>
        public void DefaultFrame(Vector3 focus)
        {
            float s = Mathf.Min(FitSize, TapSafeSize);
            _targetSize = null; _targetCenter = null;
            _size = Mathf.Clamp(s, MinSize, MaxSize);
            _center = s >= FitSize - 0.01f ? (Vector2)((_min + _max) / 2f) : (Vector2)focus;
            Apply();
        }

        public void FitAll()
        {
            _targetSize = FitSize;
            _targetCenter = (Vector2)((_min + _max) / 2f);
        }

        /// <summary>The current framing, so it can be restored after the replay zooms out to show everything.</summary>
        public (Vector2 centre, float size) SaveView() => (_targetCenter ?? _center, _targetSize ?? _size); // a pending move counts: the view the player is about to have

        public void RestoreView((Vector2 centre, float size) v)
        {
            _targetCenter = v.centre;
            _targetSize = Mathf.Clamp(v.size, MinSize, MaxSize);
        }

        /// <summary>Centres the camera on a point even if it is already in view.</summary>
        public void CenterOn(Vector3 world) { _targetCenter = world; }

        /// <summary>Eases to a given orthographic size (smaller = closer), within the allowed range.</summary>
        public void ZoomTo(float size) { _targetSize = Mathf.Clamp(size, MinSize, MaxSize); }

        public bool ZoomedIn => _size < FitSize * 0.97f;

        /// <summary>Moves the camera so the point is in view; does nothing if it already is (avoids constant motion).</summary>
        public void Focus(Vector3 world, float margin = 0.18f)
        {
            if (IsInView(world, margin)) return;
            _targetCenter = world;
        }

        public bool IsInView(Vector3 world, float margin)
        {
            var vp = _cam.WorldToViewportPoint(world);
            return vp.x > margin && vp.x < 1 - margin && vp.y > margin && vp.y < 1 - margin;
        }

        /// <summary>Pans by a screen-space drag in pixels.</summary>
        public void Pan(Vector2 screenDelta)
        {
            _targetCenter = null;
            float worldPerPixel = 2f * _size / ViewH;
            var d = _rotation * new Vector3(screenDelta.x * worldPerPixel, screenDelta.y * worldPerPixel, 0);
            _center -= (Vector2)d;
            Clamp();
            Apply();
        }

        /// <summary>Zooms by a factor (greater than 1 zooms out) keeping the world point under the screen pixel fixed.</summary>
        public void Zoom(float factor, Vector2 screenPivot)
        {
            _targetSize = null; _targetCenter = null;
            var before = _cam.ScreenToWorldPoint(new Vector3(screenPivot.x, screenPivot.y, 10f));
            _size = Mathf.Clamp(_size * factor, MinSize, MaxSize);
            Apply();
            var after = _cam.ScreenToWorldPoint(new Vector3(screenPivot.x, screenPivot.y, 10f));
            _center += (Vector2)(before - after);
            Clamp();
            Apply();
        }

        public void ZoomStep(float factor) => Zoom(factor, _cam.pixelRect.center);

        public void Tick(float dt)
        {
            if (!_configured) return;
            float k = 1f - Mathf.Exp(-dt * 6f);
            if (_targetCenter.HasValue)
            {
                _center = Vector2.Lerp(_center, _targetCenter.Value, k);
                if ((_center - _targetCenter.Value).sqrMagnitude < 0.0004f) _targetCenter = null;
            }
            if (_targetSize.HasValue)
            {
                _size = Mathf.Lerp(_size, _targetSize.Value, k);
                if (Mathf.Abs(_size - _targetSize.Value) < 0.01f) _targetSize = null;
            }
            // Keep the zoom valid if the window was resized.
            _size = Mathf.Clamp(_size, MinSize, MaxSize);
            Clamp();
            Apply();
        }

        void Clamp()
        {
            // The camera centre stays over the map (plus a hex), so the player cannot get lost.
            float halfH = _size, halfW = _size * Aspect;
            var lo = new Vector2(_min.x - 1f, _min.y - 1f);
            var hi = new Vector2(_max.x + 1f, _max.y + 1f);
            Vector2 c = _center;
            c.x = halfW * 2 >= hi.x - lo.x ? (lo.x + hi.x) / 2f : Mathf.Clamp(c.x, lo.x + halfW, hi.x - halfW);
            c.y = halfH * 2 >= hi.y - lo.y ? (lo.y + hi.y) / 2f : Mathf.Clamp(c.y, lo.y + halfH, hi.y - halfH);
            _center = c;
        }

        void Apply()
        {
            _cam.orthographicSize = _size;
            _cam.transform.SetPositionAndRotation(new Vector3(_center.x, _center.y, -10f), _rotation);
        }

        /// <summary>Distance in screen pixels between two world points.</summary>
        public float ScreenDistance(Vector3 a, Vector2 screen)
        {
            var p = _cam.WorldToScreenPoint(a);
            return ((Vector2)p - screen).magnitude;
        }
    }
}
