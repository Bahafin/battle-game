using System.Collections;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// -shots out -shot-mode unit-turn: plays the in-code demo battle through the unit-turn screen and saves PNGs of each stage (ready, your move, preview, the
    /// computer's activations, the queue after a Wait, a mid-round resume from a v3 save, the round summary). -text-scale=1.25 and -reduce-motion change the
    /// file names (unit-turn-large-text-..., unit-turn-reduce-motion-...). Nothing is saved to disk and no score is sent.
    /// </summary>
    public sealed partial class BattleView
    {
        string _shotPrefix;

        /// <summary>A sensible order for the formation to act: attack an enemy it can reach, else step toward the nearest one.</summary>
        Order UtDemoOrder(Formation a)
        {
            var state = _session.State;
            var reach = Pathfinder.Reachable(state, a);
            Formation best = null; int bestD = int.MaxValue;
            foreach (var e in state.Units)
            {
                if (e.Side == a.Side || !e.OnField) continue;
                if (Tactics.BestAttackHex(state, a, e, reach, out _)) { int d = a.Position.DistanceTo(e.Position); if (d < bestD) { bestD = d; best = e; } }
            }
            if (best != null) return Order.Attack(a.Id, best.Id);
            Hex target = a.Position; int td = int.MaxValue;
            foreach (var r in reach)
                foreach (var e in state.Units)
                {
                    if (e.Side == a.Side || !e.OnField) continue;
                    int d = r.Hex.DistanceTo(e.Position);
                    if (d < td) { td = d; target = r.Hex; }
                }
            return target != a.Position ? Order.Move(a.Id, target) : Order.Hold(a.Id);
        }

        IEnumerator UnitTurnShots()
        {
            _shotPrefix = "unit-turn" + (_textScale > 1f ? "-large-text" : "") + (_reduceMotion ? "-reduce-motion" : "");
            var cat = Generals;
            if (cat != null) foreach (var g in cat.Generals) if (g.Ability != null) { _general = g; break; }

            StartBattle(ShotOptions.Side);
            while (_painting) yield return null;
            BeginCommand();
            yield return new WaitForSeconds(1.0f);
            yield return Shoot("1-ready");

            UtStartRound();
            while (_mode == Mode.Replay || _painting) yield return null;
            yield return new WaitForSeconds(1.2f);
            yield return Shoot("2-your-move");

            // A previewed order waits for Confirm: this is the only undo (Cancel).
            if (_actor != null)
            {
                TryOrder(UtDemoOrder(_actor));
                yield return new WaitForSeconds(0.8f);
                yield return Shoot("3-preview");
                _shotImpacts = 0; _shotStrongImpact = false; _shotImpactAt = -1f;
                ConfirmPreview();
                float waited = 0f;
                while (_mode == Mode.Replay && !(_shotStrongImpact && Time.unscaledTime - _shotImpactAt > 0.1f) && waited < 8f) { waited += Time.unscaledDeltaTime; yield return null; }
                if (_mode == Mode.Replay)
                {
                    _paused = true;
                    yield return new WaitForSecondsRealtime(1.2f);
                    yield return Shoot("4-playback");
                    _paused = false;
                }
                while (_mode == Mode.Replay || _painting) yield return null;
                yield return new WaitForSeconds(1.2f);
                yield return Shoot("5-next-actor");
            }

            // Wait: the formation moves to the end of the queue, marked.
            if (_actor != null && _mode == Mode.Command)
            {
                TryOrder(Order.Wait(_actor.Id));
                ConfirmPreview();
                while (_mode == Mode.Replay || _painting) yield return null;
                yield return new WaitForSeconds(1.2f);
                yield return Shoot("6-waited");
            }

            // Save and resume in the middle of the round, in memory (SaveData v3 and back).
            if (_session.RoundStarted)
            {
                var save = SaveData.FromJson(_session.ToSave().ToJson());
                var resumed = BattleSession.FromSave(_def, save, Generals);
                StartBattle(ShotOptions.Side, resumed);
                while (_painting) yield return null;
                yield return new WaitForSeconds(1.5f);
                yield return Shoot("7-resumed");
            }

            // The computer plays the rest of the round, then the summary card.
            _fastForward = true;
            UtAutoRest();
            while (_mode == Mode.Replay || _painting) yield return null;
            yield return new WaitForSeconds(1.5f);
            yield return Shoot("8-summary");
            ShotOptions.Finished = true;
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }
    }
}
