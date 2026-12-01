using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>Every sound the game will make. The view only says "this happened"; what plays (if anything) is up to the implementation.</summary>
    public enum SoundCue
    {
        ButtonTap,
        SelectUnit,
        OrderGiven,
        OrderCleared,
        TurnBegins,
        Move,
        Clash,
        Charge,
        Volley,
        Flank,
        Shaken,
        Rout,
        Rally,
        Surrounded,
        Destroyed,
        Escaped,
        Message,
        Victory,
        Defeat,
    }

    /// <summary>
    /// What an audio back end has to do. No audio assets exist yet, so the game runs on NullAudio; when sounds arrive, write one
    /// class that plays clips for the cues and assign it to GameAudio.Current (the Sound setting switches it on and off).
    /// </summary>
    public interface IGameAudio
    {
        void Play(SoundCue cue);
    }

    public sealed class NullAudio : IGameAudio
    {
        public void Play(SoundCue cue) { }
    }

    /// <summary>The one place the view calls. Silent unless a back end is assigned and the Sound setting is on.</summary>
    public static class GameAudio
    {
        public static IGameAudio Current = new NullAudio();
        public static bool Enabled = true;

        /// <summary>Cues the game has asked for since it started, newest last (kept short): lets tests and the recording tool see what would play.</summary>
        public static readonly System.Collections.Generic.List<SoundCue> Log = new System.Collections.Generic.List<SoundCue>();
        const int LogLimit = 64;

        public static void Play(SoundCue cue)
        {
            if (Log.Count >= LogLimit) Log.RemoveAt(0);
            Log.Add(cue);
            if (!Enabled || Current == null) return;
            Current.Play(cue);
        }
    }
}
