using System.Collections;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using UnityEngine;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView
{
    /// <summary>Extra screenshot modes for the Phase C art (ShotOptions.Mode): the battle-select / era screen, and a wall hex before and after a breach.</summary>
    public sealed partial class BattleView
    {
        IEnumerator SelectShots()
        {
            _mode = Mode.BattleSelect;
            for (int i = 0; i < 4; i++)
            {
                _battleScroll = new Vector2(0f, i * 420f * _ui);
                yield return new WaitForSeconds(0.6f);
                yield return Shoot("select-" + i);
            }
            ShotOptions.Finished = true;
            Application.Quit();
        }

        /// <summary>-shot-mode order: the planning screen with the turn-order strip and a formation selected.</summary>
        IEnumerator OrderShots()
        {
            StartBattle(ShotOptions.Side);
            while (_painting) yield return null;
            BeginCommand();
            yield return new WaitForSeconds(0.5f);
            foreach (var u in _session.State.Units)
                if (u.OnField && u.Side == _session.PlayerSide) { Select(u); break; }
            yield return new WaitForSeconds(1.0f);
            yield return Shoot("order-strip");
            ShotOptions.Finished = true;
            Application.Quit();
        }

        IEnumerator BreachShots()
        {
            StartBattle(ShotOptions.Side);
            while (_painting) yield return null;
            BeginCommand();
            // A wall hex with a unit standing on it (the real case: a gun breaches the wall under a unit); failing that the gate, then any wall.
            Hex target = default; int best = 0; bool found = false;
            for (int row = 0; row < _def.Height; row++)
                for (int col = 0; col < _def.Width; col++)
                {
                    var t = _def.TerrainAt(col, row);
                    if (!ArtKit.IsWallTile(t)) continue;
                    var hex = Hex.FromOffset(col, row);
                    int score = (_session.State.UnitAt(hex) != null ? 100 : 0) - hex.DistanceTo(Hex.FromOffset(_def.Width / 2, _def.Height / 2));
                    if (!found || score > best) { target = hex; best = score; found = true; }
                }
            if (!found) { Debug.LogError("Shots: no wall on " + _def.Id); Application.Quit(); yield break; }
            _rig.Focus(HexLayout.ToWorld(target));
            _rig.ZoomTo(_rig.TapSafeSize);
            yield return new WaitForSeconds(1.5f);
            yield return Shoot("breach-0-before");
            _session.State.Map.SetTerrain(target, Terrain.Breach);
            var ev = new BattleEvent { Kind = BattleEventKind.Message, OtherId = "x", To = target, Text = "A gun opens a breach" };
            StartCoroutine(OpenBreach(ev));
            yield return new WaitForSeconds(0.85f);
            yield return Shoot("breach-1-puff");
            yield return new WaitForSeconds(2.4f);
            yield return Shoot("breach-2-after");
            ShotOptions.Finished = true;
            Application.Quit();
        }
    }
}
