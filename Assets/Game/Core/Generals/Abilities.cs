using System;
using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Sim;

namespace BattleGame.Core.Generals
{
    /// <summary>An ability chosen this turn that fires when the turn resolves (after holding is declared, before anyone moves).</summary>
    public sealed class PendingAbility
    {
        /// <summary>The chosen formation, or null for a side-wide ability.</summary>
        public string TargetId;
    }

    /// <summary>An ability in effect: its ModifierSet applies to Units (null = the whole side) until TurnsLeft runs out.</summary>
    public sealed class ActiveAbility
    {
        public int Side;
        public GeneralAbility Ability;
        public HashSet<string> Units;
        public int TurnsLeft;

        public bool Covers(Formation f) => f.Side == Side && (Units == null || Units.Contains(f.Id));
    }

    /// <summary>Checks, fires and expires general abilities. No random numbers are drawn anywhere here.</summary>
    public static class AbilityRules
    {
        const int DefaultEnemyReach = 3;

        public static GeneralAbility AbilityOf(BattleState s, int side) => s.Gen?.Leader[side]?.Ability;

        /// <summary>Whether this side may choose its ability now with this target (null target for a side-wide ability).</summary>
        public static bool CanUse(BattleState s, int side, string targetId, out string error)
        {
            error = null;
            var a = AbilityOf(s, side);
            if (a == null) { error = "No general with an ability"; return false; }
            if (s.Ended) { error = "The battle is over"; return false; }
            if (s.AbilityUsed[side] || s.Pending[side] != null) { error = "The ability has been used"; return false; }
            if (a.Target == AbilityTarget.None)
            {
                if (targetId != null) { error = "This ability has no target"; return false; }
                return true;
            }
            var t = targetId == null ? null : s.Find(targetId);
            if (t == null || !t.OnField) { error = "Pick a formation"; return false; }
            if (a.Target == AbilityTarget.Own)
            {
                if (t.Side != side) { error = "Pick one of your own formations"; return false; }
                if (!t.IsActive) { error = t.Name + " cannot fight"; return false; }
                if (a.Requires.HasValue && !ModifierSet.Matches(t.Profile, a.Requires.Value)) { error = "Wrong kind of formation"; return false; }
                return true;
            }
            if (t.Side == side) { error = "Pick an enemy formation"; return false; }
            if (!t.IsActive) { error = t.Name + " is not fighting"; return false; }
            int reach = a.Radius > 0 ? a.Radius : DefaultEnemyReach;
            foreach (var u in s.Units)
                if (u.Side == side && u.OnField && u.Position.DistanceTo(t.Position) <= reach) return true;
            error = "Out of reach";
            return false;
        }

        /// <summary>
        /// Fires the pending abilities of both sides. Called by TurnResolver after holding is declared, so a dropped order
        /// does not earn the hold defence. Side 0 first (fixed, so the result is the same in every replay).
        /// </summary>
        public static void FireAll(BattleState s, Dictionary<string, Order> orders, List<BattleEvent> log)
        {
            if (s.Gen == null) return;
            for (int side = 0; side < 2; side++)
            {
                var p = s.Pending[side];
                if (p == null) continue;
                s.Pending[side] = null;
                s.AbilityUsed[side] = true;
                Fire(s, side, p, orders, log);
            }
        }

        static void Fire(BattleState s, int side, PendingAbility p, Dictionary<string, Order> orders, List<BattleEvent> log)
        {
            var a = AbilityOf(s, side);
            var general = s.Gen.Leader[side];
            var target = p.TargetId == null ? null : s.Find(p.TargetId);
            log.Add(new BattleEvent { Kind = BattleEventKind.Message, UnitId = target?.Id, Text = general.Name + ": " + a.Name });

            if (a.Target == AbilityTarget.Enemy)
            {
                if (a.DropOrder && target != null && target.OnField)
                {
                    orders[target.Id] = Order.Hold(target.Id);
                    log.Add(new BattleEvent { Kind = BattleEventKind.Message, UnitId = target.Id, Text = target.Name + " is thrown into confusion" });
                }
                return;
            }

            // The affected set: the side, the chosen formation, or every friend within Radius of it.
            HashSet<string> units = null;
            var affected = new List<Formation>();
            if (a.Target == AbilityTarget.Own && target != null)
            {
                units = new HashSet<string>();
                foreach (var u in s.Units)
                {
                    if (u.Side != side || !u.OnField) continue;
                    if (u == target || (a.Radius > 0 && u.Position.DistanceTo(target.Position) <= a.Radius)) { units.Add(u.Id); affected.Add(u); }
                }
            }
            else
            {
                foreach (var u in s.Units) if (u.Side == side && u.OnField) affected.Add(u);
            }

            if (!a.Mods.IsIdentity)
            {
                s.Active.Add(new ActiveAbility { Side = side, Ability = a, Units = units, TurnsLeft = a.Turns });
                s.ModsChanged();
            }
            if (a.MoraleInstant > 0)
                foreach (var u in affected)
                {
                    if (!u.IsActive && u.State != FormationState.Routing) continue;
                    int cap = Math.Min(100, u.StartMorale + 10);
                    if (u.Morale < cap) u.Morale = Math.Min(cap, u.Morale + a.MoraleInstant);
                    if (u.State == FormationState.Shaken && u.Morale > Morale.ShakenThreshold) u.State = FormationState.Ready;
                }
            if (a.FaceEnemy)
                foreach (var u in affected)
                {
                    if (!u.IsActive) continue;
                    Formation strongest = null;
                    foreach (var e in s.AdjacentEnemies(u)) if (strongest == null || e.Strength > strongest.Strength) strongest = e;
                    if (strongest != null) u.Facing = u.Position.DirectionToNeighbor(strongest.Position);
                }
        }

        /// <summary>Counts abilities down at the end of a turn and removes the finished ones.</summary>
        public static void EndTurn(BattleState s)
        {
            if (s.Active.Count == 0) return;
            for (int i = s.Active.Count - 1; i >= 0; i--)
                if (--s.Active[i].TurnsLeft <= 0) s.Active.RemoveAt(i);
            s.ModsChanged();
        }
    }
}
