using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Command-line switches for making repeatable videos. Normal play ignores all of this.
    ///   Refought.exe -record out_dir -battle cannae -side 0 -seed 12345 -fps 30 -maxseconds 300 [-screen-width 1920 -screen-height 1080]
    /// The game then plays itself (the computer's AI plays both sides, with the given seed) and writes numbered PNG
    /// frames at a fixed frame rate, so the same seed always gives the same footage. Encode with tools/video/encode.ps1.
    /// </summary>
    public static class RecordingOptions
    {
        public static readonly bool Active;
        public static readonly string OutDir;
        public static readonly string Battle;
        public static readonly int Side;
        public static readonly ulong? Seed;
        public static readonly int Fps = 30;
        public static readonly float MaxSeconds = 300f;
        public static bool Finished;

        static RecordingOptions()
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
            {
                switch (a[i])
                {
                    case "-record": OutDir = a[i + 1]; Active = true; break;
                    case "-battle": Battle = a[i + 1]; break;
                    case "-side": int.TryParse(a[i + 1], out Side); break;
                    case "-seed": if (ulong.TryParse(a[i + 1], out var s)) Seed = s; break;
                    case "-fps": int.TryParse(a[i + 1], out Fps); break;
                    case "-maxseconds": float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out MaxSeconds); break;
                }
            }
            if (Fps < 1) Fps = 30;
        }

        public static IEnumerator Capture()
        {
            Directory.CreateDirectory(OutDir);
            Time.captureFramerate = Fps;
            int n = 0;
            float elapsed = 0f;
            var wait = new WaitForEndOfFrame();
            while (!Finished && elapsed < MaxSeconds)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "frame_" + n.ToString("000000") + ".png"));
                n++;
                elapsed += 1f / Fps;
            }
            // Hold the result screen for two seconds, then stop.
            for (int i = 0; i < Fps * 2; i++)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "frame_" + n.ToString("000000") + ".png"));
                n++;
            }
            yield return wait;
            Application.Quit();
        }
    }
}
