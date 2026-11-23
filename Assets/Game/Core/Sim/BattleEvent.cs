using System.Collections.Generic;
using BattleGame.Core.Hexes;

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

        public override string ToString() => Text ?? Kind.ToString();
    }

    public sealed class TurnReport
    {
        public int Turn;
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        public bool BattleEnded;
    }
}
