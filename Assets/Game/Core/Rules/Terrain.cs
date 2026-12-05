namespace BattleGame.Core.Rules
{
    public enum Terrain { Open, Forest, Hill, River, Marsh, Road, Water }

    /// <summary>
    /// Movement costs are in movement points (open ground costs 2, so a unit with 4 MP walks 2 open hexes).
    /// Defense is a percentage applied to the defender (130 = 30% harder to hurt).
    /// </summary>
    public static class TerrainRules
    {
        /// <summary>A move cost no unit can pay: the hex cannot be entered at all, not even as a first step.</summary>
        public const int Impassable = 1000;

        public static int MoveCost(Terrain t, UnitType type) => MoveCost(t, UnitRules.ClassProfile(type));

        /// <summary>Guns use foot costs on every terrain so far (Phase A); Water is impassable to everyone.</summary>
        public static int MoveCost(Terrain t, UnitProfile profile)
        {
            bool mounted = profile.Mounted;
            switch (t)
            {
                case Terrain.Road: return 1;
                case Terrain.Open: return 2;
                case Terrain.Hill: return 3;
                case Terrain.Forest: return mounted ? 6 : 4;
                case Terrain.Marsh: return mounted ? 8 : 5;
                case Terrain.River: return mounted ? 6 : 6;
                case Terrain.Water: return Impassable;
                default: return 2;
            }
        }

        public static bool IsPassable(Terrain t, UnitProfile profile) => MoveCost(t, profile) < Impassable;

        public static int DefensePercent(Terrain t)
        {
            switch (t)
            {
                case Terrain.Forest: return 125;
                case Terrain.Hill: return 130;
                case Terrain.Marsh: return 90;
                case Terrain.River: return 80;
                default: return 100;
            }
        }

        /// <summary>Defence against fire (volleys, arrows, guns). Equal to DefensePercent on every terrain so far.</summary>
        public static int FireDefensePercent(Terrain t) => DefensePercent(t);

        /// <summary>Attacking downhill from a hill gives a bonus.</summary>
        public static int AttackPercent(Terrain attackerOn, Terrain defenderOn)
        {
            if (attackerOn == Terrain.Hill && defenderOn != Terrain.Hill) return 115;
            if (attackerOn == Terrain.River || attackerOn == Terrain.Marsh) return 85;
            return 100;
        }

        public static char ToChar(Terrain t)
        {
            switch (t)
            {
                case Terrain.Forest: return 'F';
                case Terrain.Hill: return 'H';
                case Terrain.River: return '~';
                case Terrain.Marsh: return 'M';
                case Terrain.Road: return '=';
                case Terrain.Water: return 'W';
                default: return '.';
            }
        }

        public static bool TryFromChar(char c, out Terrain t)
        {
            switch (c)
            {
                case '.': t = Terrain.Open; return true;
                case 'F': t = Terrain.Forest; return true;
                case 'H': t = Terrain.Hill; return true;
                case '~': t = Terrain.River; return true;
                case 'M': t = Terrain.Marsh; return true;
                case '=': t = Terrain.Road; return true;
                case 'W': t = Terrain.Water; return true;
                default: t = Terrain.Open; return false;
            }
        }
    }
}
