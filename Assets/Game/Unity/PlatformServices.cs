using System.Runtime.InteropServices;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>What the game asks of the device that is not rules or drawing: share a piece of text, ask for an app-store review.</summary>
    public interface IPlatformServices
    {
        /// <summary>True when ShareText opens the system share sheet; false when it only copies to the clipboard.</summary>
        bool HasShareSheet { get; }
        void ShareText(string text);
        /// <summary>Asks the store to show its rating prompt. The system decides whether it actually appears.</summary>
        void RequestReview();
    }

    /// <summary>Works everywhere: copies the text to the clipboard. Review requests do nothing.</summary>
    public sealed class ClipboardPlatform : IPlatformServices
    {
        public bool HasShareSheet => false;
        public void ShareText(string text) { GUIUtility.systemCopyBuffer = text ?? ""; }
        public void RequestReview() { }
    }

#if UNITY_IOS && !UNITY_EDITOR
    /// <summary>iOS: the system share sheet and the store review prompt (Assets/Plugins/iOS/RefoughtPlatform.mm).</summary>
    public sealed class IosPlatform : IPlatformServices
    {
        [DllImport("__Internal")] static extern void Refought_ShareText(string text);
        [DllImport("__Internal")] static extern void Refought_RequestReview();
        public bool HasShareSheet => true;
        public void ShareText(string text) { Refought_ShareText(text ?? ""); }
        public void RequestReview() { Refought_RequestReview(); }
    }
#endif

    /// <summary>The one place the view asks. Picks the right implementation for the device.</summary>
    public static class Platform
    {
        public static IPlatformServices Current =
#if UNITY_IOS && !UNITY_EDITOR
            new IosPlatform();
#else
            new ClipboardPlatform();
#endif
    }

    /// <summary>
    /// When to ask for a review: only after a win, from the third win on, at most once per app version (the store limits how
    /// often the prompt may appear anyway), never in a recording. Pure, so it is tested without a device.
    /// </summary>
    public static class ReviewPolicy
    {
        public const int WinsNeeded = 3;

        public static bool ShouldAsk(bool justWon, int totalWins, string lastAskedVersion, string currentVersion, bool recording)
        {
            if (recording || !justWon) return false;
            if (totalWins < WinsNeeded) return false;
            return lastAskedVersion != currentVersion;
        }

        /// <summary>"I scored 67 on Battle of Marathon as Athens and Plataea. That beats Miltiades (60). Refought: ..."</summary>
        public static string ShareMessage(int score, string battleName, string sideName, string commander, int benchmark)
        {
            string text = "I scored " + score + " on " + battleName + " as " + sideName + ".";
            if (score > benchmark) text += " That beats " + commander + " (" + benchmark + ").";
            else text += " " + commander + " scored " + benchmark + ".";
            return text + " Refought: refight history, beat the real commander.";
        }
    }
}
