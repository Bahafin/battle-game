using System.Collections;
using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using UnityEngine;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Phase C map art (docs/design/era-phase-c-notes.md section 4): a wall that guns wear down becomes a breach. The map texture is painted once from the
    /// battle definition, so a breach that opens mid-battle is drawn as a hex-shaped overlay painted by <see cref="ArtKit.BuildHexTile"/>; the replay
    /// shows it the moment the log says "opens a breach", with a dust puff and a short pop. View only: the rules own the terrain (state.Map.TerrainAt).
    /// </summary>
    public sealed partial class BattleView
    {
        readonly Dictionary<Hex, GameObject> _breachMarks = new Dictionary<Hex, GameObject>();

        bool _breachBusy;
        BattleEvent _pendingBreach;

        void ClearBreachMarks()
        {
            _breachBusy = false;
            foreach (var kv in _breachMarks) if (kv.Value != null) Destroy(kv.Value);
            _breachMarks.Clear();
        }

        /// <summary>True when the event is "a gun opens a breach at <see cref="BattleEvent.To"/>" and that hex is not yet drawn as one.</summary>
        bool IsNewBreachEvent(BattleEvent ev)
        {
            if (ev.Kind != BattleEventKind.Message || ev.OtherId == null || _session == null) return false;
            var map = _session.State.Map;
            return map.Contains(ev.To) && map.TerrainAt(ev.To) == Terrain.Breach && !_breachMarks.ContainsKey(ev.To);
        }

        GameObject MakeBreachMark(Hex hex)
        {
            if (_breachMarks.TryGetValue(hex, out var existing) && existing != null) return existing;
            var tex = ArtKit.BuildHexTile(_def, hex.Col, hex.Row, Terrain.Breach, out var size);
            var go = new GameObject("Breach " + hex);
            go.transform.SetParent(_mapRoot, false);
            go.transform.localPosition = HexLayout.ToWorld(hex, 0.55f);
            var rect = Rect.MinMaxRect(-size.x / 2f, -size.y / 2f, size.x / 2f, size.y / 2f);
            go.AddComponent<MeshFilter>().sharedMesh = ArtKit.QuadMesh(rect, Color.white);
            go.AddComponent<MeshRenderer>().sharedMaterial = ArtKit.TextureMaterial(tex);
            _breachMarks[hex] = go;
            return go;
        }

        /// <summary>Makes the overlay for every breach the live map already has (a resumed save, a replay that was skipped). Not while a replay is playing.</summary>
        void SyncBreaches()
        {
            if (_session == null || _def == null || _mode == Mode.Replay || _breachBusy) return;
            var map = _session.State.Map;
            if (!map.Changed && _breachMarks.Count == 0) return;
            for (int row = 0; row < _def.Height; row++)
                for (int col = 0; col < _def.Width; col++)
                {
                    var hex = Hex.FromOffset(col, row);
                    if (map.TerrainAt(hex) == Terrain.Breach && _def.TerrainAt(col, row) != Terrain.Breach && !_breachMarks.ContainsKey(hex)) MakeBreachMark(hex);
                }
        }

        /// <summary>Replay beat: the camera goes to the hex, the rubble pops in under a puff of dust, the log line stays up long enough to read.</summary>
        IEnumerator OpenBreach(BattleEvent ev)
        {
            _breachBusy = true; // SyncBreaches must not draw this hex while the animation is about to
            var hex = ev.To;
            var world = HexLayout.ToWorld(hex);
            _rig.Focus(world);
            yield return Tween(0.35f, _ => { });
            GameAudio.Play(SoundCue.Message);
            var mark = MakeBreachMark(hex);
            var mat = mark.GetComponent<MeshRenderer>().sharedMaterial;
            if (!_reduceMotion)
            {
                _fx.Smoke(world, Vector3.up, true);
                _fx.Smoke(world + new Vector3(0.3f, 0f, 0f), new Vector3(0.6f, 0.8f, 0f), true);
                _fx.Smoke(world - new Vector3(0.3f, 0f, 0f), new Vector3(-0.6f, 0.8f, 0f), true);
            }
            _fx.Float(world, S.T("fx.breach"), new Color(1f, 0.85f, 0.4f), 0.16f, 1.6f, 0.7f);
            float pop = _reduceMotion ? 0f : 0.22f;
            yield return Tween(0.5f, p =>
            {
                if (mark == null) return;
                float e = 1f - (1f - p) * (1f - p);
                mat.color = new Color(1f, 1f, 1f, Mathf.Clamp01(p * 3f));
                mark.transform.localScale = Vector3.one * (1f + pop * (1f - e));
            });
            if (mark != null) { mat.color = Color.white; mark.transform.localScale = Vector3.one; }
            _breachBusy = false;
            yield return Tween(1.2f, _ => { });
        }

        /// <summary>Badge text for a unit the computer never moves ("HOLDS"), or empty. A player's own pending move order cancels it: holdsPosition binds only the computer.</summary>
        string HoldsBadge(Formation f, bool planning)
        {
            if (!f.HoldsPosition || !f.OnField) return "";
            if (planning && f.Side == _session.PlayerSide)
            {
                var pending = _session.PendingOrder(f.Id);
                if (pending != null && pending.Type != OrderType.Hold) return "";
            }
            return S.T("badge.holds");
        }
    }
}
