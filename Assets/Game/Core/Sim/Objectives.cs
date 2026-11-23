using System;
using BattleGame.Core.Data;

namespace BattleGame.Core.Sim
{
    public static class Objectives
    {
        /// <summary>
        /// How much of a side's objectives are met right now, per mille (0-1000), averaged across objectives.
        /// turnsCompleted is the number of turns fully resolved.
        /// </summary>
        public static int Evaluate(BattleState s, int side, int turnsCompleted)
        {
            var def = s.Def.Sides[side];
            if (def.Objectives.Count == 0) return 0;
            int enemy = 1 - side;
            long total = 0;
            foreach (var o in def.Objectives) total += EvaluateOne(s, side, enemy, o, turnsCompleted);
            return (int)(total / def.Objectives.Count);
        }

        public static int EvaluateOne(BattleState s, int side, int enemy, ObjectiveDefinition o, int turnsCompleted)
        {
            switch (o.Type)
            {
                case ObjectiveType.BreakEnemy:
                    return Math.Min(1000, s.BrokenPermille(enemy) * 1000 / Math.Max(1, o.Target));
                case ObjectiveType.Hold:
                case ObjectiveType.Capture:
                {
                    if (o.Hexes.Count == 0) return 0;
                    int held = 0;
                    foreach (var h in o.Hexes)
                        if (s.Control.TryGetValue(h, out int owner) && owner == side) held++;
                    return held * 1000 / o.Hexes.Count;
                }
                case ObjectiveType.Survive:
                {
                    int broken = s.Stats[side].BrokenOnTurn;
                    int survived = broken > 0 ? broken - 1 : turnsCompleted;
                    return Math.Min(1000, survived * 1000 / Math.Max(1, o.Turns));
                }
                default:
                    return 0;
            }
        }
    }
}
