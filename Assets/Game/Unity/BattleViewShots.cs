using System.Collections;
using System.IO;
using BattleGame.Core.Data;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>Store-screenshot mode (ShotOptions): drives the game and saves PNGs of the briefing, a fight, the summary and the result.</summary>
    public sealed partial class BattleView
    {
        int _shotImpacts;
        bool _shotStrongImpact;
        float _shotImpactAt = -1f;

        /// <summary>Called from the attack animation: remembers that a hit has just landed, and whether it was a big one.</summary>
        void NoteImpactForShots(BattleEvent ev)
        {
            if (!ShotOptions.Active) return;
            _shotImpacts++;
            if (ev.Position != AttackPosition.Front || ev.DefenderLosses >= 400 || _shotImpacts >= 3)
            {
                _shotStrongImpact = true;
                _shotImpactAt = Time.unscaledTime;
            }
        }

        IEnumerator Shoot(string name)
        {
            Directory.CreateDirectory(ShotOptions.OutDir);
            yield return new WaitForEndOfFrame();
            string file = Path.Combine(ShotOptions.OutDir, (_shotPrefix ?? (ShotOptions.Battle ?? "cannae") + "-s" + ShotOptions.Side) + "-" + name + ".png");
            ScreenCapture.CaptureScreenshot(file, ShotOptions.Super);
            yield return null;
            yield return null;
            Debug.Log("Shot saved: " + file);
        }

        IEnumerator WaitUntilIdle()
        {
            while (_mode == Mode.Replay || _painting) yield return null;
        }

        IEnumerator ShotRoutine()
        {
            string id = ShotOptions.Battle ?? "cannae";
            if (ShotOptions.Mode == "unit-turn")
            {
                // The unit-turn demo battle is built in code (UnitTurnUi.DemoBattle): no shipped battle sets the mode yet.
                var demo = UnitTurnUi.DemoBattle();
                var problems = BattleValidator.Validate(demo);
                if (problems.Count > 0) { Debug.LogError("Shots: the demo battle is invalid: " + string.Join("; ", problems)); Application.Quit(); yield break; }
                _defs[demo.Id] = demo;
                id = demo.Id;
            }
            yield return new WaitForSeconds(2f);
            if (_loadError != null || !SelectBattle(id)) { Debug.LogError("Shots: cannot load battle " + id); Application.Quit(); yield break; }
            _tutorialOn = false; // this run only; not saved
            _speedIdx = 2;

            if (ShotOptions.Mode == "select") { yield return SelectShots(); yield break; }
            if (ShotOptions.Mode == "order") { yield return OrderShots(); yield break; }
            if (ShotOptions.Mode == "breach") { yield return BreachShots(); yield break; }
            if (ShotOptions.Mode == "unit-turn") { yield return UnitTurnShots(); yield break; }
            if (ShotOptions.Mode == "mode-toggle")
            {
                // The briefing of a battle that has a unit-turn variant: Classic, then Unit turn (-battle vienna).
                for (int i = 0; i < 2; i++)
                {
                    _playUnitTurn = i == 1;
                    PickBattleCard(BaseIdOf(id));
                    _mode = Mode.SideSelect;
                    while (_painting) yield return null;
                    yield return new WaitForSeconds(0.8f);
                    yield return Shoot("briefing-" + (i == 0 ? "classic" : "unit-turn"));
                }
                ShotOptions.Finished = true;
                Application.Quit();
                yield break;
            }

            // 1. The briefing.
            _mode = Mode.SideSelect;
            yield return null;
            while (_painting) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shoot("1-briefing");

            // Play: the computer orders both sides.
            StartBattle(ShotOptions.Side);
            while (_painting) yield return null;
            BeginCommand();
            yield return new WaitForSeconds(0.3f);

            bool tookAction = false, tookSummary = false;
            int guard = 0;
            while (_session.Phase == BattlePhase.Command && guard++ < 40)
            {
                int turn = _session.State.Turn;
                bool actionTurn = turn >= ShotOptions.Turn && !tookAction;
                _session.AutoOrderPlayer();
                _shotImpacts = 0; _shotStrongImpact = false; _shotImpactAt = -1f;
                _skipAll = !actionTurn && !tookSummary;
                EndTurn();
                // The replay: on the chosen turn, wait for a good hit and capture it mid-animation.
                while (_mode == Mode.Replay)
                {
                    if (actionTurn && !tookAction && _shotStrongImpact && Time.unscaledTime - _shotImpactAt > 0.1f)
                    {
                        tookAction = true;
                        // Freeze the replay on the hit so its numbers and badges stay on screen, and give the camera a moment to settle.
                        _paused = true;
                        yield return new WaitForSecondsRealtime(1.2f);
                        yield return Shoot("2-fight");
                        _paused = false;
                    }
                    yield return null;
                }
                if (actionTurn && !tookAction) tookAction = true; // no strong hit this turn: go on to the summary
                yield return null;
                if (_mode == Mode.Command && actionTurn && !tookSummary)
                {
                    yield return new WaitForSeconds(0.9f); // let the camera settle and the arrows appear
                    tookSummary = true;
                    yield return Shoot("3-summary");
                    _summaryOpen = false;
                }
                if (_mode == Mode.Result) break;
            }
            // The battle may not have ended yet: finish it quickly.
            guard = 0;
            while (_mode != Mode.Result && _session.Phase == BattlePhase.Command && guard++ < 40)
            {
                _session.AutoOrderPlayer();
                _skipAll = true;
                EndTurn();
                yield return WaitUntilIdle();
            }
            yield return WaitUntilIdle();
            yield return new WaitForSeconds(0.5f);
            if (_mode == Mode.Result) yield return Shoot("4-result");
            ShotOptions.Finished = true;
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }
    }
}
