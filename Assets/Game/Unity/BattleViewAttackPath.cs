using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Choosing the hex to attack from (docs/design/attack-path-api.md). Tapping an enemy that can be reached from more than one hex does not
    /// order the attack yet: the hexes it can strike from light up, each labelled Front, Flank or Rear with its movement cost. Tap one to attack
    /// from there; tap the enemy again for the usual way (the automatic hex, which is also marked). Anything else cancels the choice.
    /// A target with only one approach is attacked at once, as before.
    /// </summary>
    public sealed partial class BattleView
    {
        sealed class AttackPick
        {
            public string UnitId, TargetId;
            public bool Charge;
            public List<Tactics.AttackApproach> Options;
            public readonly List<GameObject> Labels = new List<GameObject>();
        }

        AttackPick _pick;

        /// <summary>The formation was tapped on an enemy: returns true when it started a choice (so the tap is used up).</summary>
        bool TryStartAttackPick(Formation unit, Formation target)
        {
            var state = _session.State;
            if (_selected == null) return false;
            if (_pick != null && _pick.TargetId == target.Id && _pick.UnitId == unit.Id) return false; // second tap on the enemy: the usual way
            var type = _chargeMode ? OrderType.Charge : OrderType.Attack;
            var options = Tactics.AttackApproaches(state, unit, target, type, PlannedVacated(unit));
            if (options.Count < 2) return false;
            ClearPick();
            ClearPreview();
            _pick = new AttackPick { UnitId = unit.Id, TargetId = target.Id, Charge = _chargeMode, Options = options };
            foreach (var o in options)
            {
                string where = o.Position == AttackPosition.Rear ? S.T("pick.rear") : o.Position == AttackPosition.Flank ? S.T("pick.flank") : S.T("pick.front");
                string text = S.F("pick.label", where, o.Cost) + (o.IsAutomaticChoice ? S.T("pick.auto_mark") : "");
                var go = new GameObject("Attack hex label");
                go.transform.SetParent(_lineRoot, false);
                go.transform.position = HexLayout.ToWorld(o.Hex, -0.6f);
                go.transform.rotation = _viewRotation;
                MapFx.MakeText(go.transform, _font, text, 0.062f, Color.white, new Vector3(0.01f, -0.01f, 0.01f)).color = new Color(0.05f, 0.03f, 0.02f, 0.95f);
                MapFx.MakeText(go.transform, _font, text, 0.062f, Color.white, Vector3.zero);
                _pick.Labels.Add(go);
            }
            _message = S.F("pick.help", target.Name);
            RefreshHighlights();
            return true;
        }

        void ClearPick()
        {
            if (_pick == null) return;
            foreach (var l in _pick.Labels) if (l != null) Destroy(l);
            _pick = null;
        }

        /// <summary>A tap while a choice is open: on one of the lit hexes it gives the order from there. Returns true when the tap was used.</summary>
        bool TapAttackHex(Hex h)
        {
            if (_pick == null) return false;
            foreach (var o in _pick.Options)
            {
                if (o.Hex != h) continue;
                var pick = _pick;
                ClearPick();
                _message = "";
                TryOrder(pick.Charge ? Order.Charge(pick.UnitId, pick.TargetId, h) : Order.Attack(pick.UnitId, pick.TargetId, h));
                return true;
            }
            return false;
        }

        void ColourPickHexes()
        {
            if (_pick == null) return;
            foreach (var o in _pick.Options)
            {
                if (!_tiles.TryGetValue(o.Hex, out var mesh)) continue;
                MeshFactory.SetColor(mesh, o.IsAutomaticChoice ? new Color(0.45f, 0.8f, 1f, 0.7f) : new Color(0.35f, 0.65f, 1f, 0.55f));
            }
            if (_tokens.TryGetValue(_pick.TargetId, out var t)) t.SetRing(new Color(1f, 0.55f, 0.1f));
        }
    }
}
