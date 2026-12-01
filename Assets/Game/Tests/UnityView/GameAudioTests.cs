using NUnit.Framework;

namespace BattleGame.UnityView.Tests
{
    public class GameAudioTests
    {
        sealed class Recorder : IGameAudio
        {
            public readonly System.Collections.Generic.List<SoundCue> Played = new System.Collections.Generic.List<SoundCue>();
            public void Play(SoundCue cue) { Played.Add(cue); }
        }

        [SetUp]
        public void Reset()
        {
            GameAudio.Current = new NullAudio();
            GameAudio.Enabled = true;
            GameAudio.Log.Clear();
        }

        [Test]
        public void NullAudio_AcceptsEveryCueWithoutError()
        {
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue))) Assert.DoesNotThrow(() => GameAudio.Play(cue));
        }

        [Test]
        public void BackEnd_ReceivesCues_WhenSoundIsOn_AndNothingWhenOff()
        {
            var rec = new Recorder();
            GameAudio.Current = rec;
            GameAudio.Play(SoundCue.Clash);
            GameAudio.Enabled = false;
            GameAudio.Play(SoundCue.Rout);
            Assert.AreEqual(new[] { SoundCue.Clash }, rec.Played.ToArray());
            // the log still records what the game asked for, so a recording can show what would have played
            Assert.AreEqual(new[] { SoundCue.Clash, SoundCue.Rout }, GameAudio.Log.ToArray());
        }

        [Test]
        public void Log_IsBounded()
        {
            for (int i = 0; i < 500; i++) GameAudio.Play(SoundCue.Move);
            Assert.LessOrEqual(GameAudio.Log.Count, 64);
        }

        [Test]
        public void MissingBackEnd_IsSafe()
        {
            GameAudio.Current = null;
            Assert.DoesNotThrow(() => GameAudio.Play(SoundCue.Victory));
        }
    }
}
