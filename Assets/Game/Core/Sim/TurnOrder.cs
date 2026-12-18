using System.Collections.Generic;

namespace BattleGame.Core.Sim
{
    /// <summary>One place in the nominal act order of a turn.</summary>
    public sealed class TurnSlot
    {
        public string UnitId;
        public int Side;
        /// <summary>The initiative class: 0 first (cavalry), up to 3 (heavy infantry).</summary>
        public int InitiativeClass;
    }

    /// <summary>
    /// The order formations act in this turn, for display. It is exactly <see cref="TurnResolver.InitiativeOrder"/>: initiative class first, the sides
    /// alternating inside a class, the leader swapping every turn. A move into a hex a friend is about to leave is deferred during resolution, so the
    /// real order can differ slightly; the displayed order is the nominal one. Read-only: nothing here changes a battle.
    /// </summary>
    public static class TurnOrder
    {
        /// <summary>The string-table key for an initiative class label (Cavalry, Archers, Infantry, Heavy).</summary>
        public static string ClassLabelKey(int initiativeClass) => "turnorder.class." + System.Math.Max(0, System.Math.Min(3, initiativeClass));

        public static List<TurnSlot> Nominal(BattleState state)
        {
            var slots = new List<TurnSlot>();
            foreach (var u in TurnResolver.InitiativeOrder(state))
                slots.Add(new TurnSlot { UnitId = u.Id, Side = u.Side, InitiativeClass = u.Stats.Initiative });
            return slots;
        }
    }
}
