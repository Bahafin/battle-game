using System.Collections.Generic;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Cached GUILayout options. GUILayout.Height(x) allocates an option object and, because the options are a params list,
    /// an array on every call, twice per frame (layout and repaint); with dozens of controls that is most of the interface's
    /// garbage. These return the same small arrays for the same (rounded) sizes, so passing them allocates nothing.
    /// </summary>
    public static class Opt
    {
        static readonly Dictionary<int, GUILayoutOption[]> _h = new Dictionary<int, GUILayoutOption[]>();
        static readonly Dictionary<int, GUILayoutOption[]> _w = new Dictionary<int, GUILayoutOption[]>();
        static readonly Dictionary<long, GUILayoutOption[]> _wh = new Dictionary<long, GUILayoutOption[]>();

        public static readonly GUILayoutOption[] ExpandH = { GUILayout.ExpandHeight(true) };

        public static GUILayoutOption[] H(float height)
        {
            int k = Mathf.RoundToInt(height);
            if (!_h.TryGetValue(k, out var o)) _h[k] = o = new[] { GUILayout.Height(k) };
            return o;
        }

        public static GUILayoutOption[] W(float width)
        {
            int k = Mathf.RoundToInt(width);
            if (!_w.TryGetValue(k, out var o)) _w[k] = o = new[] { GUILayout.Width(k) };
            return o;
        }

        public static GUILayoutOption[] WH(float width, float height)
        {
            int w = Mathf.RoundToInt(width), h = Mathf.RoundToInt(height);
            long k = ((long)w << 32) | (uint)h;
            if (!_wh.TryGetValue(k, out var o)) _wh[k] = o = new[] { GUILayout.Width(w), GUILayout.Height(h) };
            return o;
        }
    }
}
