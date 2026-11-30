using NUnit.Framework;

namespace BattleGame.UnityView.Tests
{
    /// <summary>
    /// Safe-area and band maths, checked with the real numbers of an iPhone 14 Pro Max in landscape:
    /// 932x430 points at 3x = 2796x1290 pixels, insets 59 pt left and right (notch and Dynamic Island side) and 21 pt at the bottom.
    /// Unity reports Screen.safeArea in pixels with the origin at the bottom-left.
    /// </summary>
    public class ScreenLayoutTests
    {
        const float Scale = 3f;
        const float ScreenW = 932 * Scale, ScreenH = 430 * Scale;

        static Box IphoneLandscapeSafe() =>
            ScreenLayout.SafeAreaTopLeft(ScreenW, ScreenH, 59 * Scale, 21 * Scale, (932 - 118) * Scale, (430 - 21) * Scale);

        [Test]
        public void IphoneLandscape_SafeAreaFlipsToTopLeftOrigin()
        {
            var s = IphoneLandscapeSafe();
            Assert.AreEqual(177f, s.X, 0.01f);                 // 59 pt left inset
            Assert.AreEqual(0f, s.Y, 0.01f);                   // nothing is cut off at the top
            Assert.AreEqual(2442f, s.W, 0.01f);                // 2796 - 2 * 177
            Assert.AreEqual(1227f, s.H, 0.01f);                // 1290 - 63 (21 pt home indicator)
            Assert.AreEqual(ScreenW - 177f, s.Right, 0.01f);   // symmetric right inset
            Assert.AreEqual(ScreenH - 63f, s.Bottom, 0.01f);   // the bottom inset is left free at the bottom
        }

        [Test]
        public void IphoneLandscape_InPoints()
        {
            var s = IphoneLandscapeSafe();
            Assert.AreEqual(59f, s.X / Scale, 0.01f);
            Assert.AreEqual(814f, s.W / Scale, 0.01f);
            Assert.AreEqual(409f, s.H / Scale, 0.01f);
        }

        [Test]
        public void Portrait_NotchAtTopHomeBarAtBottom()
        {
            // iPhone 14 Pro Max portrait: 430x932 pt, insets 59 pt top and 34 pt bottom. Unity's safeArea y is the bottom inset.
            var s = ScreenLayout.SafeAreaTopLeft(430 * 3, 932 * 3, 0, 34 * 3, 430 * 3, (932 - 59 - 34) * 3);
            Assert.AreEqual(59f * 3, s.Y, 0.01f);
            Assert.AreEqual(932f * 3 - 34f * 3, s.Bottom, 0.01f);
            Assert.AreEqual(430f * 3, s.W, 0.01f);
        }

        [Test]
        public void EmptyOrMissingSafeArea_FallsBackToWholeScreen()
        {
            var s = ScreenLayout.SafeAreaTopLeft(1280, 720, 0, 0, 0, 0);
            Assert.AreEqual(0f, s.X); Assert.AreEqual(0f, s.Y); Assert.AreEqual(1280f, s.W); Assert.AreEqual(720f, s.H);
        }

        [Test]
        public void SafeAreaLargerThanScreen_IsClamped()
        {
            var s = ScreenLayout.SafeAreaTopLeft(1000, 500, -50, -50, 2000, 2000);
            Assert.GreaterOrEqual(s.X, 0f); Assert.GreaterOrEqual(s.Y, 0f);
            Assert.LessOrEqual(s.Right, 1000.01f); Assert.LessOrEqual(s.Bottom, 500.01f);
        }

        [Test]
        public void Bands_NeverOverlapTheMap()
        {
            var safe = IphoneLandscapeSafe();
            float ui = 2.875f, pad = 8 * ui, btn = 44 * ui;
            var b = ScreenLayout.Split(safe, btn + pad * 2, btn + pad * 2, btn + pad * 2 + 300);
            // The map sits strictly between the top and bottom bands and left of the right band.
            Assert.AreEqual(b.Top.Bottom, b.Map.Y, 0.01f);
            Assert.AreEqual(b.Bottom.Y, b.Map.Bottom, 0.01f);
            Assert.AreEqual(b.Right.X, b.Map.Right, 0.01f);
            Assert.AreEqual(b.Right.Y, b.Map.Y, 0.01f);
            Assert.AreEqual(b.Right.Bottom, b.Map.Bottom, 0.01f);
            // Everything stays inside the safe area.
            foreach (var box in new[] { b.Top, b.Bottom, b.Right, b.Map })
            {
                Assert.GreaterOrEqual(box.X, safe.X - 0.01f); Assert.GreaterOrEqual(box.Y, safe.Y - 0.01f);
                Assert.LessOrEqual(box.Right, safe.Right + 0.01f); Assert.LessOrEqual(box.Bottom, safe.Bottom + 0.01f);
            }
            // The map keeps real area on a phone: more than half the safe height.
            Assert.Greater(b.Map.H, safe.H * 0.5f);
        }

        [Test]
        public void MapPixelsAreNotInAnyBand()
        {
            var safe = IphoneLandscapeSafe();
            var b = ScreenLayout.Split(safe, 100, 100, 200);
            for (float x = b.Map.X; x < b.Map.Right; x += 37)
                for (float y = b.Map.Y; y < b.Map.Bottom; y += 37)
                    Assert.IsFalse(b.Top.Contains(x, y) || b.Bottom.Contains(x, y) || b.Right.Contains(x, y), "map pixel " + x + "," + y + " is under a band");
        }

        [Test]
        public void OversizedBands_AreClampedAndNeverNegative()
        {
            var safe = new Box(0, 0, 400, 200);
            var b = ScreenLayout.Split(safe, 150, 150, 900);
            Assert.GreaterOrEqual(b.Map.W, 0f);
            Assert.GreaterOrEqual(b.Map.H, 0f);
            Assert.LessOrEqual(b.Top.H + b.Bottom.H, 200.01f);
            Assert.LessOrEqual(b.Right.W, 400.01f);
        }

        [Test]
        public void CameraRect_IsBottomLeftNormalised()
        {
            var safe = IphoneLandscapeSafe();
            var b = ScreenLayout.Split(safe, 150, 150, 300);
            var r = ScreenLayout.ToCameraRect(b.Map, ScreenW, ScreenH);
            Assert.AreEqual(b.Map.X / ScreenW, r.X, 1e-5f);
            // Map bottom is 150 + 63 px above the screen bottom (bottom band plus the home-indicator inset).
            Assert.AreEqual((ScreenH - b.Map.Bottom) / ScreenH, r.Y, 1e-5f);
            Assert.AreEqual(b.Map.W / ScreenW, r.W, 1e-5f);
            Assert.AreEqual(b.Map.H / ScreenH, r.H, 1e-5f);
            Assert.That(r.X + r.W, Is.LessThanOrEqualTo(1f + 1e-5f));
            Assert.That(r.Y + r.H, Is.LessThanOrEqualTo(1f + 1e-5f));
            Assert.Greater(r.Y, 63f / ScreenH);   // lifted above the home indicator
        }
    }
}
