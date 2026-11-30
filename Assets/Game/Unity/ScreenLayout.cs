namespace BattleGame.UnityView
{
    /// <summary>A rectangle in pixels with the origin at the top-left (the IMGUI / UI convention). No UnityEngine types, so it is unit-testable.</summary>
    public readonly struct Box
    {
        public readonly float X, Y, W, H;
        public Box(float x, float y, float w, float h) { X = x; Y = y; W = w < 0 ? 0 : w; H = h < 0 ? 0 : h; }
        public float Right => X + W;
        public float Bottom => Y + H;
        public bool Contains(float px, float py) => px >= X && px < Right && py >= Y && py < Bottom;
        public override string ToString() => "(" + X + "," + Y + " " + W + "x" + H + ")";
    }

    /// <summary>A rectangle normalised to 0..1 with the origin at the BOTTOM-left: what Camera.rect expects.</summary>
    public readonly struct NormRect
    {
        public readonly float X, Y, W, H;
        public NormRect(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
    }

    /// <summary>The screen split into bands that never overlap the map: the map camera renders only into Map.</summary>
    public readonly struct ViewBands
    {
        public readonly Box Safe, Top, Bottom, Right, Map;
        public ViewBands(Box safe, Box top, Box bottom, Box right, Box map) { Safe = safe; Top = top; Bottom = bottom; Right = right; Map = map; }
    }

    /// <summary>
    /// Pure screen-layout maths. Unity reports Screen.safeArea in physical pixels with the origin at the bottom-left;
    /// IMGUI and the UI work in the same pixels but with the origin at the top-left. Every HUD band is derived from the
    /// safe area here, and the map camera is limited to the space no band uses, so no hex is ever under a panel.
    /// </summary>
    public static class ScreenLayout
    {
        /// <summary>
        /// Converts Screen.safeArea (pixels, bottom-left origin) to a top-left-origin box clamped to the screen.
        /// A missing or empty safe area (some devices report 0 before the first frame) falls back to the whole screen.
        /// </summary>
        public static Box SafeAreaTopLeft(float screenW, float screenH, float safeX, float safeY, float safeW, float safeH)
        {
            if (screenW <= 0 || screenH <= 0) return new Box(0, 0, 0, 0);
            if (safeW <= 0 || safeH <= 0) return new Box(0, 0, screenW, screenH);
            float left = Clamp(safeX, 0, screenW);
            float right = Clamp(safeX + safeW, left, screenW);
            float bottomUp = Clamp(safeY, 0, screenH);                 // distance from the screen bottom to the safe bottom
            float topUp = Clamp(safeY + safeH, bottomUp, screenH);      // distance from the screen bottom to the safe top
            return new Box(left, screenH - topUp, right - left, topUp - bottomUp);
        }

        /// <summary>Splits the safe area into a top band, a bottom band, a right band (between them) and the map in the rest.</summary>
        public static ViewBands Split(Box safe, float topH, float bottomH, float rightW)
        {
            topH = Clamp(topH, 0, safe.H);
            bottomH = Clamp(bottomH, 0, safe.H - topH);
            rightW = Clamp(rightW, 0, safe.W);
            float midH = safe.H - topH - bottomH;
            var top = new Box(safe.X, safe.Y, safe.W, topH);
            var bottom = new Box(safe.X, safe.Bottom - bottomH, safe.W, bottomH);
            var right = new Box(safe.Right - rightW, top.Bottom, rightW, midH);
            var map = new Box(safe.X, top.Bottom, safe.W - rightW, midH);
            return new ViewBands(safe, top, bottom, right, map);
        }

        /// <summary>Converts a top-left pixel box into the bottom-left normalised rectangle Camera.rect needs.</summary>
        public static NormRect ToCameraRect(Box box, float screenW, float screenH)
        {
            if (screenW <= 0 || screenH <= 0) return new NormRect(0, 0, 1, 1);
            return new NormRect(box.X / screenW, (screenH - box.Bottom) / screenH, box.W / screenW, box.H / screenH);
        }

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
