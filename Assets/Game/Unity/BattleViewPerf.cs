using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BattleGame.Core.Session;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Performance run: Refought.exe -perf result.txt [-battle cannae] [-side 0]. The game plays itself through the screens a
    /// player spends time on (title, battle select, deployment with a unit selected, orders, the replay at 1x, the summary) with
    /// the frame-rate cap off, and writes frame times and memory allocated per frame for each phase. Nothing is saved or sent.
    /// </summary>
    public sealed partial class BattleView
    {
        sealed class PerfPhase
        {
            public string Name;
            public readonly List<float> Ms = new List<float>();
            public long Allocated;
            public int Collections;
        }

        static string PerfFile
        {
            get
            {
                var a = Environment.GetCommandLineArgs();
                for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-perf") return a[i + 1];
                return null;
            }
        }

        static bool PerfActive => PerfFile != null;

        IEnumerator Sample(PerfPhase phase, float seconds, Func<bool> until = null)
        {
            long a0 = GC.GetTotalMemory(false);
            long total = 0;
            int c0 = GC.CollectionCount(0);
            float t = 0f;
            long last = GC.GetTotalMemory(false);
            while (t < seconds && (until == null || !until()))
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                phase.Ms.Add(dt * 1000f);
                t += dt;
                long now = GC.GetTotalMemory(false);
                if (now > last) total += now - last; // growth between frames; a collection in between hides some, so this is a lower bound
                last = now;
            }
            phase.Allocated = total;
            phase.Collections = GC.CollectionCount(0) - c0;
        }

        static string Summarise(PerfPhase p)
        {
            var s = new List<float>(p.Ms);
            s.Sort();
            if (s.Count == 0) return p.Name + ": no frames";
            float sum = 0f; foreach (var v in s) sum += v;
            float avg = sum / s.Count;
            float p95 = s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.95f))];
            float p99 = s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.99f))];
            int over16 = 0, over33 = 0;
            foreach (var v in s) { if (v > 16.7f) over16++; if (v > 33.3f) over33++; }
            return string.Format("{0,-22} frames {1,5}  avg {2,6:0.0} ms  p95 {3,6:0.0}  p99 {4,6:0.0}  max {5,7:0.0}  >16.7ms {6,4}  >33ms {7,3}  heap growth/frame {8,7:0} B  gen0 GCs {9}",
                p.Name, s.Count, avg, p95, p99, s[s.Count - 1], over16, over33, p.Allocated / (double)s.Count, p.Collections);
        }

        IEnumerator PerfRoutine()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            Application.runInBackground = true;
            var phases = new List<PerfPhase>();
            string id = RecordingOptions.Battle ?? "cannae";
            yield return new WaitForSeconds(2f);
            if (_loadError != null || !SelectBattle(id)) { File.WriteAllText(PerfFile, "cannot load " + id); Application.Quit(); yield break; }
            _tutorialOn = false;
            _speedIdx = 0; // 1x: the pace a player sees
            while (_painting) yield return null;
            GC.Collect();
            yield return new WaitForSeconds(0.5f);

            var title = new PerfPhase { Name = "title screen" }; phases.Add(title);
            _mode = Mode.Title; _page = MenuPage.Main;
            yield return Sample(title, 4f);

            var sel = new PerfPhase { Name = "briefing screen" }; phases.Add(sel);
            _mode = Mode.SideSelect;
            yield return Sample(sel, 3f);

            StartBattle(RecordingOptions.Side);
            while (_painting) yield return null;
            yield return new WaitForSeconds(0.3f);
            var deploy = new PerfPhase { Name = "deployment, idle" }; phases.Add(deploy);
            yield return Sample(deploy, 4f);

            BeginCommand();
            yield return new WaitForSeconds(0.3f);
            // Select one of the player's formations: reach highlights and the unit card are the heaviest idle state.
            foreach (var u in _session.State.Units)
                if (u.Side == _session.PlayerSide && u.OnField) { Select(u); break; }
            var orders = new PerfPhase { Name = "orders, unit selected" }; phases.Add(orders);
            yield return Sample(orders, 4f);
            Deselect();

            _session.AutoOrderPlayer();
            var replay = new PerfPhase { Name = "replay 1x (turn 1)" }; phases.Add(replay);
            EndTurn();
            yield return Sample(replay, 60f, () => _mode != Mode.Replay);

            var summary = new PerfPhase { Name = "summary card open" }; phases.Add(summary);
            yield return Sample(summary, 4f);

            // A later, busier turn.
            for (int turn = 0; turn < 2 && _session.Phase == BattlePhase.Command; turn++)
            {
                _session.AutoOrderPlayer();
                _skipAll = true;
                EndTurn();
                while (_mode == Mode.Replay) yield return null;
            }
            if (_session.Phase == BattlePhase.Command)
            {
                _session.AutoOrderPlayer();
                var replay2 = new PerfPhase { Name = "replay 1x (turn 4)" }; phases.Add(replay2);
                EndTurn();
                yield return Sample(replay2, 60f, () => _mode != Mode.Replay);
            }

            var sb = new StringBuilder();
            sb.AppendLine("Refought performance run, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ", battle " + id);
            sb.AppendLine("Window " + Screen.width + "x" + Screen.height + ", GPU " + SystemInfo.graphicsDeviceName + ", CPU " + SystemInfo.processorType + " x" + SystemInfo.processorCount);
            sb.AppendLine("Frame-rate cap and vsync off; times are work per frame, not display rate.");
            foreach (var p in phases) sb.AppendLine(Summarise(p));
            File.WriteAllText(PerfFile, sb.ToString());
            Application.Quit();
        }
    }
}
