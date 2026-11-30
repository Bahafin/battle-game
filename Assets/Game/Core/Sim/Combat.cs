using System;
using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Sim
{
    /// <summary>
    /// Combat maths. All integer arithmetic, applied one multiplier at a time, so results are identical on every platform.
    /// </summary>
    public static class Combat
    {
        /// <summary>Losses inflicted in one melee exchange, per mille of the striker's strength, before modifiers.</summary>
        public const int MeleeBase = 80;
        public const int RangedBase = 60;
        public const int FrontPercent = 100, FlankPercent = 150, RearPercent = 200;
        public const int FlankMoraleHit = 8, RearMoraleHit = 15;
        public const int HoldDefensePercent = 125;
        public const int HoldAttackPercent = 75;
        public const int RetaliateFrontPercent = 50, RetaliateFlankPercent = 25;
        /// <summary>Only the front ranks can fight: men beyond this many add staying power, and strike at OverFrontagePercent.</summary>
        public const int Frontage = 5000;
        public const int OverFrontagePercent = 25;
        public const int CadetPlayerDealtPercent = 115, CadetPlayerTakenPercent = 85;

        /// <summary>Where an attack coming from attackerHex lands, relative to the defender's facing.</summary>
        public static AttackPosition PositionOf(Formation defender, Hex attackerHex) => PositionOf(defender.Position, defender.Facing, attackerHex);

        public static AttackPosition PositionOf(Hex defenderHex, int defenderFacing, Hex attackerHex)
        {
            int d = defenderHex.DirectionToNeighbor(attackerHex);
            if (d < 0) d = defenderHex.RoughDirectionTo(attackerHex);
            int rel = HexDir.Normalize(d - defenderFacing);
            if (rel == 0 || rel == 1 || rel == 5) return AttackPosition.Front;
            if (rel == 3) return AttackPosition.Rear;
            return AttackPosition.Flank;
        }

        public static int PositionPercent(AttackPosition p) =>
            p == AttackPosition.Rear ? RearPercent : p == AttackPosition.Flank ? FlankPercent : FrontPercent;

        static long Pct(long v, int percent) => v * percent / 100;

        /// <summary>
        /// Soldiers the striker would kill or scatter. Pure: does not change the state.
        /// extraPercent covers hold attacks and retaliation; randomPercent is 85-115 in play and 100 for AI estimates.
        /// </summary>
        public static int ComputeLosses(BattleState s, Formation striker, Hex strikerHex, Formation target,
            AttackPosition pos, bool ranged, bool charge, int extraPercent, int randomPercent)
        {
            var a = striker.Stats;
            var d = target.Stats;
            long v = (long)FightingStrength(striker.Strength) * (ranged ? RangedBase : MeleeBase);
            v = v * a.Attack / d.Defense;
            v = Pct(v, UnitRules.CounterPercent(striker.Type, target.Type));
            v = Pct(v, PositionPercent(pos));
            if (!ranged) v = Pct(v, TerrainRules.AttackPercent(s.Map.TerrainAt(strikerHex), s.Map.TerrainAt(target.Position)));
            v = v * 100 / TerrainRules.DefensePercent(s.Map.TerrainAt(target.Position));
            if (target.Holding && pos == AttackPosition.Front) v = v * 100 / HoldDefensePercent;
            if (charge)
            {
                int bonus = a.ChargeBonus;
                // Spears stop a frontal charge.
                if (target.Type == UnitType.HeavyInfantry && pos == AttackPosition.Front && target.IsActive) bonus = 0;
                v = Pct(v, 100 + bonus);
            }
            if (striker.State == FormationState.Shaken) v = Pct(v, 75);
            if (target.State == FormationState.Routing) v = Pct(v, 150);
            v = Pct(v, extraPercent);
            if (s.Difficulty == Difficulty.Cadet)
            {
                if (striker.Side == s.PlayerSide) v = Pct(v, CadetPlayerDealtPercent);
                else if (target.Side == s.PlayerSide) v = Pct(v, CadetPlayerTakenPercent);
            }
            if (striker.Side != s.PlayerSide) v = Pct(v, s.Def.Sides[striker.Side].AiDamagePercent);
            v = Pct(v, randomPercent);
            v /= 1000;
            return (int)Math.Min(v, target.Strength);
        }

        public static int FightingStrength(int strength) =>
            strength <= Frontage ? strength : Frontage + (int)((long)(strength - Frontage) * OverFrontagePercent / 100);

        public static int MoraleLoss(Formation f, int losses) => (int)((long)losses * 100 / Math.Max(1, f.StartStrength));

        public static bool CanStrike(Formation striker, Hex fromHex, Formation target)
        {
            int dist = fromHex.DistanceTo(target.Position);
            return dist >= 1 && dist <= striker.Stats.Range;
        }

        /// <summary>Runs one attack, with the defender striking back if it can, and logs it.</summary>
        public static BattleEvent Resolve(BattleState s, Formation att, Formation def, bool charge, int extraPercent, List<BattleEvent> log)
        {
            bool ranged = att.Position.DistanceTo(def.Position) > 1;
            var pos = PositionOf(def, att.Position);
            int roll = s.Rng.Range(85, 116);
            int losses = ComputeLosses(s, att, att.Position, def, pos, ranged, charge, extraPercent, roll);

            int dir = att.Position.DirectionToNeighbor(def.Position);
            att.Facing = dir >= 0 ? dir : att.Position.RoughDirectionTo(def.Position);

            def.Strength -= losses;
            int hit = pos == AttackPosition.Rear ? RearMoraleHit : pos == AttackPosition.Flank ? FlankMoraleHit : 0;
            def.Morale -= MoraleLoss(def, losses) + hit;

            int attLosses = 0;
            if (!ranged && def.IsActive && pos != AttackPosition.Rear && def.Strength > 0)
            {
                int retaliate = pos == AttackPosition.Front ? RetaliateFrontPercent : RetaliateFlankPercent;
                var backPos = PositionOf(att, def.Position);
                int roll2 = s.Rng.Range(85, 116);
                attLosses = ComputeLosses(s, def, def.Position, att, backPos, false, false, retaliate, roll2);
                att.Strength -= attLosses;
                att.Morale -= MoraleLoss(att, attLosses);
            }

            var stats = s.Stats[att.Side];
            if (pos == AttackPosition.Flank) { stats.FlankAttacks++; stats.FlairPoints += 1; }
            else if (pos == AttackPosition.Rear) { stats.RearAttacks++; stats.FlairPoints += 2; }

            var ev = new BattleEvent
            {
                Kind = BattleEventKind.Attacked,
                UnitId = att.Id,
                OtherId = def.Id,
                From = att.Position,
                To = def.Position,
                Position = pos,
                Ranged = ranged,
                Charge = charge,
                DefenderLosses = losses,
                AttackerLosses = attLosses,
                Text = att.Name + (charge ? " charges " : ranged ? " shoots at " : " attacks ") + def.Name +
                       (pos != AttackPosition.Front ? " in the " + pos.ToString().ToLowerInvariant() : "") +
                       ": " + losses + " lost" + (attLosses > 0 ? ", " + attLosses + " lost in return" : ""),
            };
            log.Add(ev);

            bool wasActive = def.IsActive;
            Morale.Update(s, def, log);
            Morale.Update(s, att, log);
            if (wasActive && !def.IsActive && att.IsActive) att.Morale = Math.Min(100, att.Morale + 5);
            return ev;
        }
    }
}
