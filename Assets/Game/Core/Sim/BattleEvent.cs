using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Sim
{
    public enum BattleEventKind { Message, Moved, Attacked, Shaken, Routed, Rallied, Fled, Destroyed, Surrounded, CutDown, BattleEnded }

    public enum AttackPosition { Front, Flank, Rear }

    /// <summary>One line of the combat log, also what the UI animates.</summary>
    public sealed class BattleEvent
    {
        public BattleEventKind Kind;
        public string UnitId;
        public string OtherId;
        public Hex From;
        public Hex To;
        public AttackPosition Position;
        public bool Ranged;
        public bool Charge;
        public int DefenderLosses;
        public int AttackerLosses;
        public string Text;

        /// <summary>State of the acting formation (UnitId) and the other one (OtherId) once the step this event belongs to
        /// has resolved, so a replay can show bars and labels changing step by step. Unset when the event names no unit.</summary>
        public FormationSnapshot Unit;
        public FormationSnapshot Other;

        public override string ToString() => Text ?? Kind.ToString();
    }

    public struct FormationSnapshot
    {
        public bool Set;
        public int Strength;
        public int Morale;
        public FormationState State;
        public Hex Position;

        public static FormationSnapshot Of(Formation f) =>
            f == null ? default : new FormationSnapshot { Set = true, Strength = f.Strength, Morale = f.Morale, State = f.State, Position = f.Position };
    }

    public sealed class TurnReport
    {
        public int Turn;
        /// <summary>Every order both sides gave this turn (filter by the unit's side to show what the enemy did).</summary>
        public readonly List<Order> Orders = new List<Order>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        public bool BattleEnded;
    }

    /// <summary>What one formation's activation did (unit-turn mode). Events are stamped like a TurnReport's.</summary>
    public sealed class ActivationReport
    {
        public int Turn;
        /// <summary>Slot in the round's queue (a waiting formation's second slot has a higher index).</summary>
        public int Index;
        public string UnitId;
        /// <summary>The order actually played (after confusion, lock and routing rules).</summary>
        public Order Order;
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
    }
}
