namespace BattleGame.UnityView
{
    /// <summary>
    /// What the order buttons and the info line say about a selected formation. Pure, so the rules the buttons follow are tested.
    /// Core facts: a routing formation can only be ordered to rally; a rally does nothing while an enemy is adjacent (so the
    /// button is off); a routing formation in contact flees on its own each turn, whatever the player does.
    /// </summary>
    public static class OrderAdvice
    {
        /// <summary>Hold, Charge and Withdraw are for formations that are not routing.</summary>
        public static bool CanGiveOtherOrders(bool routing) => !routing;

        /// <summary>Rally works only when no enemy is adjacent, routing or not.</summary>
        public static bool CanRally(bool inContact) => !inContact;

        /// <summary>The string-table key for the sentence that explains why buttons are off, or null when nothing needs explaining.</summary>
        public static string ReasonKey(bool routing, bool inContact)
        {
            if (routing && inContact) return "info.routing_in_contact";
            if (routing) return "info.routing_only_rally";
            if (inContact) return "info.rally_in_contact";
            return null;
        }
    }
}
