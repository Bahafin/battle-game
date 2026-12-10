using System;
using System.Globalization;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Command-line switches for store screenshots (see tools/store/make-screenshots.ps1). Normal play ignores all of this.
    ///   Refought.exe -shots out_dir -battle cannae -side 0 -seed 7 -shot-turn 3 -shot-super 3 -ui-scale 1
    /// The game plays itself (the computer orders both sides) and saves four PNGs: the briefing, a moment of fighting,
    /// the end-of-turn summary and the result. Unlike video mode the normal interface stays on. Nothing is saved, no score is
    /// sent anywhere, and tips are off.
    /// </summary>
    public static class ShotOptions
    {
        public static readonly bool Active;
        public static readonly string OutDir;
        public static readonly string Battle;
        public static readonly int Side;
        public static readonly ulong Seed = 7;
        public static readonly int Turn = 3;
        /// <summary>Screenshot size multiplier: the window is this many times smaller than the PNG (a window cannot exceed the desktop).</summary>
        public static readonly int Super = 1;
        /// <summary>Overrides the points-to-pixels UI scale so a small window looks like a phone (above 0 to use).</summary>
        public static readonly float UiScale;
        /// <summary>"select" saves the battle-select (era) screen at four scroll positions; "breach" saves a wall hex before and after a forced breach. Empty: the normal four shots.</summary>
        public static readonly string Mode = "";
        public static bool Finished;

        static ShotOptions()
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
            {
                switch (a[i])
                {
                    case "-shots": OutDir = a[i + 1]; Active = true; break;
                    case "-battle": Battle = a[i + 1]; break;
                    case "-shot-mode": Mode = a[i + 1]; break;
                    case "-side": int.TryParse(a[i + 1], out Side); break;
                    case "-seed": ulong.TryParse(a[i + 1], out Seed); break;
                    case "-shot-turn": int.TryParse(a[i + 1], out Turn); break;
                    case "-shot-super": int.TryParse(a[i + 1], out Super); break;
                    case "-ui-scale": float.TryParse(a[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out UiScale); break;
                }
            }
            if (Super < 1) Super = 1;
            if (Turn < 1) Turn = 1;
        }
    }
}
