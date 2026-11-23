using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Sim
{
    public enum FormationState { Ready, Shaken, Routing, Destroyed, Fled }

    /// <summary>One tappable token on the map: a formation of soldiers, not an individual.</summary>
    public sealed class Formation
    {
        public string Id;
        public string Name;
        public int Side;
        public UnitType Type;
        public Hex Position;
        public int Facing;
        public int StartStrength;
        public int Strength;
        public int StartMorale;
        public int Morale;
        public FormationState State;
        /// <summary>Set for the current turn when the unit holds its ground.</summary>
        public bool Holding;

        public UnitStats Stats => UnitRules.Stats(Type);

        /// <summary>Can take orders and fight.</summary>
        public bool IsActive => State == FormationState.Ready || State == FormationState.Shaken;

        /// <summary>Still occupies a hex on the map.</summary>
        public bool OnField => State != FormationState.Destroyed && State != FormationState.Fled;

        public Formation Clone() => (Formation)MemberwiseClone();

        public override string ToString() => Id + "@" + Position + " " + State + " str " + Strength + " mor " + Morale;
    }
}
