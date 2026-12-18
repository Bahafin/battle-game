using BattleGame.Core.Hexes;

namespace BattleGame.Core.Rules
{
    public enum OrderType
    {
        /// <summary>Stay put, fight enemies in the front arc, +25% defense against frontal attacks.</summary>
        Hold,
        /// <summary>Move toward a hex. No attack.</summary>
        Move,
        /// <summary>Move next to (or in range of) a target and attack it.</summary>
        Attack,
        /// <summary>Attack with a bonus if the unit moved at least one hex first.</summary>
        Charge,
        /// <summary>Step back from the nearest enemy, keeping the current facing.</summary>
        Withdraw,
        /// <summary>Recover morale. Works only out of contact with the enemy.</summary>
        Rally,
    }

    /// <summary>
    /// Unit-turn mode only (docs/design/unit-turn-plan.md). A stance rides on a Hold order, so the Classic order list (and the manual built from it) is unchanged.
    /// </summary>
    public enum OrderStance
    {
        None,
        /// <summary>Act last this round: the formation moves to the end of the queue, once per round. Does nothing else.</summary>
        Wait,
        /// <summary>Hold with an extra defence bonus (Combat.DefendExtraPercent) until the formation next acts.</summary>
        Defend,
    }

    public sealed class Order
    {
        /// <summary>None in every Classic order. Wait and Defend are Hold orders with a stance, legal only in a unit-turn battle.</summary>
        public OrderStance Stance;
        public static Order Wait(string unit) => new Order { UnitId = unit, Type = OrderType.Hold, Stance = OrderStance.Wait };
        public static Order Defend(string unit) => new Order { UnitId = unit, Type = OrderType.Hold, Stance = OrderStance.Defend };

        public string UnitId;
        public OrderType Type;
        public Hex Destination;
        public string TargetId;
        /// <summary>
        /// Attack and Charge only: the hex the player wants to attack from (flank or rear approach). Null means the
        /// automatic choice. If it cannot be reached or cannot strike the target, the resolver falls back to the
        /// automatic choice and logs why.
        /// </summary>
        public Hex? AttackHex;

        public static Order Attack(string unit, string target, Hex from) => new Order { UnitId = unit, Type = OrderType.Attack, TargetId = target, AttackHex = from };
        public static Order Charge(string unit, string target, Hex from) => new Order { UnitId = unit, Type = OrderType.Charge, TargetId = target, AttackHex = from };

        public static Order Hold(string unit) => new Order { UnitId = unit, Type = OrderType.Hold };
        public static Order Move(string unit, Hex to) => new Order { UnitId = unit, Type = OrderType.Move, Destination = to };
        public static Order Attack(string unit, string target) => new Order { UnitId = unit, Type = OrderType.Attack, TargetId = target };
        public static Order Charge(string unit, string target) => new Order { UnitId = unit, Type = OrderType.Charge, TargetId = target };
        public static Order Withdraw(string unit) => new Order { UnitId = unit, Type = OrderType.Withdraw };
        public static Order Rally(string unit) => new Order { UnitId = unit, Type = OrderType.Rally };

        public override string ToString()
        {
            if (Stance != OrderStance.None) return UnitId + " " + Stance.ToString().ToLowerInvariant();
            switch (Type)
            {
                case OrderType.Move: return UnitId + " move " + Destination;
                case OrderType.Attack: return UnitId + " attack " + TargetId + (AttackHex.HasValue ? " from " + AttackHex.Value : "");
                case OrderType.Charge: return UnitId + " charge " + TargetId + (AttackHex.HasValue ? " from " + AttackHex.Value : "");
                default: return UnitId + " " + Type.ToString().ToLowerInvariant();
            }
        }

        public static bool TryParseType(string s, out OrderType type)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "hold": type = OrderType.Hold; return true;
                case "move": type = OrderType.Move; return true;
                case "attack": type = OrderType.Attack; return true;
                case "charge": type = OrderType.Charge; return true;
                case "withdraw": type = OrderType.Withdraw; return true;
                case "rally": type = OrderType.Rally; return true;
                default: type = OrderType.Hold; return false;
            }
        }
    }
}
