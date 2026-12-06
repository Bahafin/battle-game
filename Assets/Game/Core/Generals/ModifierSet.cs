using BattleGame.Core.Rules;

namespace BattleGame.Core.Generals
{
    /// <summary>
    /// Who a bonus applies to: the four counter classes plus two trait scopes. A formation matches its class, and also
    /// Firearm / Guns when its profile has that trait; matching percent steps multiply (musketeers: Infantry and Firearm).
    /// </summary>
    public enum ModScope { Infantry = 0, Heavy = 1, Cavalry = 2, Ranged = 3, Firearm = 4, Guns = 5 }

    /// <summary>
    /// A bundle of small combat, morale and movement bonuses (generals.md 2.2). All integers; percent fields have the
    /// identity 100, add fields 0, flags false. Never attached to shared <see cref="UnitProfile"/> objects: BattleState
    /// holds one per side (passive + era + home), plus temporary ones for active abilities.
    /// </summary>
    public sealed class ModifierSet
    {
        public const int ScopeCount = 6;

        /// <summary>H1/H2: damage dealt / taken, percent, for every scope at once (the era bonus uses this).</summary>
        public int All = 100, AllTaken = 100;
        /// <summary>H1/H2 per scope.</summary>
        public readonly int[] Dealt = { 100, 100, 100, 100, 100, 100 };
        public readonly int[] Taken = { 100, 100, 100, 100, 100, 100 };
        /// <summary>H6: charge bonus points added per scope (the spear rule still zeroes the whole bonus).</summary>
        public readonly int[] Charge = new int[ScopeCount];

        /// <summary>H3: points added to the flank / rear multiplier (150 / 200) of your attacks. H5: flank multiplier of attacks against you.</summary>
        public int FlankAdd, RearAdd, FlankTakenAdd;
        /// <summary>H4: extra morale a flank / rear attack of yours takes from its target.</summary>
        public int FlankMoraleHitAdd, RearMoraleHitAdd;
        /// <summary>H8: start morale (raises Morale and StartMorale, capped at 100).</summary>
        public int StartMoraleAdd;
        /// <summary>H9 rally, H10 out-of-contact recovery.</summary>
        public int RallyAdd, RecoveryAdd;
        /// <summary>H11: less rout spread received. H12: less encirclement morale loss you suffer / more you inflict.</summary>
        public int RoutSpreadCut, EncircledCut, EncircleAdd;
        /// <summary>H13: extra morale gained when you break a foe.</summary>
        public int BreakMoraleAdd;
        /// <summary>H15: percent of the usual cut-down your routing formations suffer. H16: percent of the usual cut-down your cavalry inflicts.</summary>
        public int CutDownOwnPct = 100, CutDownCavPct = 100;
        /// <summary>H7 move points, H17 withdraw steps (abilities only).</summary>
        public int MoveAdd, WithdrawAdd;
        /// <summary>H18 initiative, H19 zone of control, H24 Shaken penalty (abilities only).</summary>
        public bool SeizeInitiative, IgnoreZoc, IgnoreShaken;
        /// <summary>H20: a formation under this floor cannot rout from morale (0 = none; abilities only).</summary>
        public int MoraleFloor;

        public static ModifierSet Identity() => new ModifierSet();

        public ModifierSet Clone() => Combine(this, null);

        /// <summary>Percent steps multiply (rounded down, one step at a time), adds sum, flags or, the floor takes the larger.</summary>
        public static ModifierSet Combine(ModifierSet a, ModifierSet b)
        {
            var r = new ModifierSet();
            if (a != null) r.Merge(a);
            if (b != null) r.Merge(b);
            return r;
        }

        void Merge(ModifierSet o)
        {
            All = All * o.All / 100; AllTaken = AllTaken * o.AllTaken / 100;
            for (int i = 0; i < ScopeCount; i++)
            {
                Dealt[i] = Dealt[i] * o.Dealt[i] / 100;
                Taken[i] = Taken[i] * o.Taken[i] / 100;
                Charge[i] += o.Charge[i];
            }
            FlankAdd += o.FlankAdd; RearAdd += o.RearAdd; FlankTakenAdd += o.FlankTakenAdd;
            FlankMoraleHitAdd += o.FlankMoraleHitAdd; RearMoraleHitAdd += o.RearMoraleHitAdd;
            StartMoraleAdd += o.StartMoraleAdd;
            RallyAdd += o.RallyAdd; RecoveryAdd += o.RecoveryAdd;
            RoutSpreadCut += o.RoutSpreadCut; EncircledCut += o.EncircledCut; EncircleAdd += o.EncircleAdd;
            BreakMoraleAdd += o.BreakMoraleAdd;
            CutDownOwnPct = CutDownOwnPct * o.CutDownOwnPct / 100; CutDownCavPct = CutDownCavPct * o.CutDownCavPct / 100;
            MoveAdd += o.MoveAdd; WithdrawAdd += o.WithdrawAdd;
            SeizeInitiative |= o.SeizeInitiative; IgnoreZoc |= o.IgnoreZoc; IgnoreShaken |= o.IgnoreShaken;
            if (o.MoraleFloor > MoraleFloor) MoraleFloor = o.MoraleFloor;
        }

        public bool IsIdentity
        {
            get
            {
                if (All != 100 || AllTaken != 100) return false;
                for (int i = 0; i < ScopeCount; i++) if (Dealt[i] != 100 || Taken[i] != 100 || Charge[i] != 0) return false;
                return FlankAdd == 0 && RearAdd == 0 && FlankTakenAdd == 0 && FlankMoraleHitAdd == 0 && RearMoraleHitAdd == 0 &&
                       StartMoraleAdd == 0 && RallyAdd == 0 && RecoveryAdd == 0 && RoutSpreadCut == 0 && EncircledCut == 0 &&
                       EncircleAdd == 0 && BreakMoraleAdd == 0 && CutDownOwnPct == 100 && CutDownCavPct == 100 &&
                       MoveAdd == 0 && WithdrawAdd == 0 && !SeizeInitiative && !IgnoreZoc && !IgnoreShaken && MoraleFloor == 0;
            }
        }

        // ---- scopes of a profile ----

        /// <summary>Whether the profile belongs to the scope.</summary>
        public static bool Matches(UnitProfile p, ModScope scope)
        {
            switch (scope)
            {
                case ModScope.Firearm: return p.Firearm;
                case ModScope.Guns: return p.Guns;
                default: return (int)p.Class == (int)scope;
            }
        }

        /// <summary>Damage dealt by a formation with this profile: All, then each matching scope, one rounded step at a time.</summary>
        public long ApplyDealt(long v, UnitProfile p)
        {
            v = v * All / 100;
            v = v * Dealt[(int)p.Class] / 100;
            if (p.Firearm) v = v * Dealt[(int)ModScope.Firearm] / 100;
            if (p.Guns) v = v * Dealt[(int)ModScope.Guns] / 100;
            return v;
        }

        public long ApplyTaken(long v, UnitProfile p)
        {
            v = v * AllTaken / 100;
            v = v * Taken[(int)p.Class] / 100;
            if (p.Firearm) v = v * Taken[(int)ModScope.Firearm] / 100;
            if (p.Guns) v = v * Taken[(int)ModScope.Guns] / 100;
            return v;
        }

        public int ChargeFor(UnitProfile p)
        {
            int n = Charge[(int)p.Class];
            if (p.Firearm) n += Charge[(int)ModScope.Firearm];
            if (p.Guns) n += Charge[(int)ModScope.Guns];
            return n;
        }

        /// <summary>The combined dealt percent a profile gets (for validation and display): 100 at identity.</summary>
        public int DealtPercent(UnitProfile p) => (int)ApplyDealt(100, p);
        public int TakenPercent(UnitProfile p) => (int)ApplyTaken(100, p);
    }
}
