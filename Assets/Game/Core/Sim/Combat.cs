using System;
using System.Collections.Generic;
using BattleGame.Core.Generals;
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
        /// <summary>[SCENARIO] Unit-turn Defend: frontal damage taken is cut by a further 1/1.15 on top of the hold defence. Small on purpose (a Hold is already 1.25).</summary>
        public const int DefendExtraPercent = 115;
        public const int RetaliateFrontPercent = 50, RetaliateFlankPercent = 25;
        /// <summary>Only the front ranks can fight: men beyond this many add staying power, and strike at OverFrontagePercent.</summary>
        public const int Frontage = 5000;
        public const int OverFrontagePercent = 25;
        public const int CadetPlayerDealtPercent = 115, CadetPlayerTakenPercent = 85;

        // Gunpowder rules (era-engine-extensions.md 1.4). Only units with the Firearm or Guns trait trigger them.
        /// <summary>Base losses per mille for a musket volley or a gun.</summary>
        public const int FireBase = 70;
        /// <summary>A charge into a ready firearm or gun unit from the front meets a volley first, at this percent.</summary>
        public const int ClosingVolleyPercent = 50;
        /// <summary>Extra morale lost by a unit hit by guns.</summary>
        public const int GunMoraleHit = 3;
        /// <summary>Damage guns take from arrows and javelins (not from guns or firearms): crews work behind mantlets and gabions.</summary>
        public const int GunsVsArrowsPercent = 85;
        // Elephants (Zama). Only units with the Elephant trait trigger these; no ancient battle fields one.
        /// <summary>Damage an elephant formation takes from arrows, javelins and sling shot (the beasts are pricked and maddened).</summary>
        public const int ElephantVsMissilesPercent = 150;
        /// <summary>Extra morale lost by an elephant formation each time missiles hit it.</summary>
        public const int ElephantMissileMoraleHit = 6;
        /// <summary>When an elephant formation breaks or is destroyed, friends next to it lose this share (per mille) of their strength to the stampede.</summary>
        public const int ElephantTramplePermille = 60;
        /// <summary>Extra morale friends next to a broken elephant formation lose (on top of the normal rout spread).</summary>
        public const int ElephantStampedeMorale = 10;
        static int ElephantShock(Formation target, bool fire) => fire && target.Profile.Elephant ? ElephantMissileMoraleHit : 0;

        /// <summary>Strength of fire at will by a holding firearm or gun unit (melee holders use HoldAttackPercent).</summary>
        public const int HoldFirePercent = 60;

        // Square (Phase B). A holding Square unit with enemy horse within SquareRadius forms square for the turn.
        public const int SquareRadius = 3;
        /// <summary>Damage a squared unit takes from mounted strikers.</summary>
        public const int SquareVsHorsePercent = 50;
        /// <summary>Damage a squared unit takes from gun fire (squares were artillery targets).</summary>
        public const int SquareVsGunsPercent = 130;
        /// <summary>A squared unit strikes at this percent (it cannot advance or volley as a line).</summary>
        public const int SquareOwnStrikePercent = 50;

        /// <summary>Whether a unit would form square if it held now: it has the Square trait and an active enemy horse unit is within SquareRadius.</summary>
        public static bool WouldSquare(BattleState s, Formation f)
        {
            if (!f.Profile.Square || !f.IsActive) return false;
            foreach (var e in s.Units)
                if (e.Side != f.Side && e.IsActive && e.Profile.Mounted && e.Position.DistanceTo(f.Position) <= SquareRadius) return true;
            return false;
        }

        /// <summary>Where a strike by <paramref name="attacker"/> from attackerHex lands. A squared unit has no flank or rear against horse.</summary>
        public static AttackPosition PositionVs(Formation defender, Formation attacker, Hex attackerHex) =>
            defender.InSquare && attacker.Profile.Mounted ? AttackPosition.Front : PositionOf(defender, attackerHex);

        /// <summary>The extra percent a holding unit strikes with.</summary>
        public static int HoldPercent(Formation u) => u.Profile.Firearm || u.Profile.Guns ? HoldFirePercent : HoldAttackPercent;

        /// <summary>Gun damage by distance: canister at 1, round shot at 2, long range at 3.</summary>
        public static int GunRangePercent(int distance) => distance <= 1 ? 150 : distance == 2 ? 100 : 60;

        /// <summary>
        /// Whether a strike is fire (no terrain attack step, fire defence, no melee retaliation) rather than melee.
        /// With no Firearm or Guns unit this is exactly "distance > 1", the old ranged rule.
        /// </summary>
        public static bool IsFire(Formation striker, int distance, bool charge) =>
            distance > 1 || striker.Profile.Guns || (!charge && striker.Profile.Firearm);

        static int GunShock(Formation striker) => striker.Profile.Guns ? GunMoraleHit : 0;

        /// <summary>A charge from the front into a ready firearm or gun unit meets a closing volley.</summary>
        public static bool ClosingVolley(Formation charger, Hex fromHex, Formation target, AttackPosition pos) =>
            fromHex.DistanceTo(target.Position) == 1 && pos == AttackPosition.Front && target.State == FormationState.Ready &&
            (target.Profile.Firearm || target.Profile.Guns) && target.Strength > 0;

        /// <summary>
        /// Whether the target strikes back after this strike, and whether that answer is fire. Fire at distance 1 is answered
        /// only by firearms and guns (return fire); melee is answered in melee, except guns answer a frontal attack with canister.
        /// Beyond distance 1 nobody answers. With no Firearm or Guns unit this is the old "melee only" rule.
        /// </summary>
        public static bool Retaliates(Formation target, int distance, bool fire, AttackPosition pos, out bool replyFire)
        {
            replyFire = false;
            if (distance > 1) return false;
            if (fire)
            {
                replyFire = true;
                return target.Profile.Firearm || target.Profile.Guns;
            }
            replyFire = target.Profile.Guns && pos == AttackPosition.Front;
            return true;
        }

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

        /// <summary>Position percent with general bonuses: H3/H5 add to the flank and rear multipliers (striker) and to the flank multiplier (target).</summary>
        public static int PositionPercent(AttackPosition p, ModifierSet striker, ModifierSet target)
        {
            int pct = PositionPercent(p);
            if (p == AttackPosition.Rear) { if (striker != null) pct += striker.RearAdd; }
            else if (p == AttackPosition.Flank) { if (striker != null) pct += striker.FlankAdd; if (target != null) pct += target.FlankTakenAdd; }
            return pct;
        }

        static long Pct(long v, int percent) => v * percent / 100;

        /// <summary>
        /// Soldiers the striker would kill or scatter. Pure: does not change the state.
        /// extraPercent covers hold attacks and retaliation; randomPercent is 85-115 in play and 100 for AI estimates.
        /// </summary>
        public static int ComputeLosses(BattleState s, Formation striker, Hex strikerHex, Formation target,
            AttackPosition pos, bool fire, bool charge, int extraPercent, int randomPercent) =>
            ComputeLosses(s, striker, strikerHex, target, strikerHex.DistanceTo(target.Position), pos, fire, charge, extraPercent, randomPercent);

        /// <param name="dist">Distance of the strike (only gun range steps and the volley base use it); the AI passes the
        /// distance it plans for, which can differ from the target's current position.</param>
        public static int ComputeLosses(BattleState s, Formation striker, Hex strikerHex, Formation target, int dist,
            AttackPosition pos, bool fire, bool charge, int extraPercent, int randomPercent)
        {
            var a = striker.Stats;
            var d = target.Stats;
            var ap = striker.Profile;
            // Fire by guns, or a volley by firearms at distance 1, uses FireBase; arrows and javelins RangedBase.
            int basePermille = !fire ? MeleeBase : (ap.Guns || (ap.Firearm && dist <= 1)) ? FireBase : RangedBase;
            long v = (long)FightingStrength(striker.Strength) * basePermille;
            if (ap.FirepowerPercent != 100) v = Pct(v, ap.FirepowerPercent);
            if (ap.Guns && fire) v = Pct(v, GunRangePercent(dist));
            v = v * a.Attack / d.Defense;
            v = Pct(v, UnitRules.CounterPercent(striker.Type, target.Type));
            if (fire && target.Profile.Guns && !ap.Guns && !ap.Firearm) v = Pct(v, GunsVsArrowsPercent);
            if (fire && target.Profile.Elephant && !ap.Guns && !ap.Firearm) v = Pct(v, ElephantVsMissilesPercent);
            if (striker.Quality != 100) v = Pct(v, striker.Quality);
            var sm = s.ModsOf(striker);
            var tm = s.ModsOf(target);
            v = Pct(v, sm == null && tm == null ? PositionPercent(pos) : PositionPercent(pos, sm, tm));
            if (!fire) v = Pct(v, TerrainRules.AttackPercent(s.Map.TerrainAt(strikerHex), s.Map.TerrainAt(target.Position)));
            var targetTerrain = s.Map.TerrainAt(target.Position);
            v = v * 100 / (fire ? TerrainRules.FireDefensePercent(targetTerrain) : TerrainRules.DefensePercent(targetTerrain));
            if (target.Holding && pos == AttackPosition.Front) v = v * 100 / HoldDefensePercent;
            if (target.Defending && pos == AttackPosition.Front) v = v * 100 / DefendExtraPercent;
            if (target.InSquare)
            {
                if (ap.Mounted) v = Pct(v, SquareVsHorsePercent);
                else if (ap.Guns && fire) v = Pct(v, SquareVsGunsPercent);
            }
            if (striker.InSquare) v = Pct(v, SquareOwnStrikePercent);
            if (charge)
            {
                int bonus = a.ChargeBonus;
                if (sm != null) bonus += sm.ChargeFor(ap);
                // Spears stop a frontal charge; so does a square.
                if (target.Profile.Spear && pos == AttackPosition.Front && target.IsActive) bonus = 0;
                if (target.InSquare && ap.Mounted) bonus = 0;
                v = Pct(v, 100 + bonus);
            }
            if (striker.State == FormationState.Shaken && !(sm != null && sm.IgnoreShaken)) v = Pct(v, 75);
            if (target.State == FormationState.Routing) v = Pct(v, 150);
            // H1/H2: general bonuses, after the routing step and before extraPercent. Skipped entirely in a Classic battle.
            if (sm != null) v = sm.ApplyDealt(v, ap);
            if (tm != null) v = tm.ApplyTaken(v, target.Profile);
            v = Pct(v, extraPercent);
            if (s.Difficulty == Difficulty.Cadet)
            {
                if (striker.Side == s.PlayerSide) v = Pct(v, CadetPlayerDealtPercent);
                else if (target.Side == s.PlayerSide) v = Pct(v, CadetPlayerTakenPercent);
            }
            if (striker.Side != s.PlayerSide)
            {
                var sd = s.Def.Sides[striker.Side];
                // An AI side with a general may use its own damage percent (generals.md 3.3).
                v = Pct(v, sm != null && sd.AiDamagePercentWithGeneral >= 0 ? sd.AiDamagePercentWithGeneral : sd.AiDamagePercent);
            }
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

        /// <summary>
        /// The AI's estimate of an attack from <paramref name="hex"/>: losses dealt, and losses taken back (retaliation, return
        /// fire, canister, a closing volley). No randomness. Pure. For ancient units this is exactly the estimate the AI
        /// always made, including its use of the attacker's current hex for terrain defence.
        /// </summary>
        public static int EstimateExchange(BattleState s, Formation u, Hex hex, Formation enemy, bool charge, out int taken)
        {
            // The target is assumed to hold, so a Square unit with horse near is planned for as squared (the flag is
            // restored before returning).
            bool wasSquare = enemy.InSquare;
            if (enemy.Profile.Square) enemy.InSquare = WouldSquare(s, enemy);
            try
            {
                taken = 0;
                int dist = hex.DistanceTo(enemy.Position);
                bool fire = IsFire(u, dist, charge);
                var pos = PositionVs(enemy, u, hex);
                int inflicted = ComputeLosses(s, u, hex, enemy, pos, fire, charge, 100, 100);
                var backPos = PositionOf(hex, hex.RoughDirectionTo(enemy.Position), enemy.Position);
                if (Retaliates(enemy, dist, fire, pos, out bool replyFire) && enemy.IsActive && pos != AttackPosition.Rear)
                {
                    int retaliate = pos == AttackPosition.Front ? RetaliateFrontPercent : RetaliateFlankPercent;
                    taken = ComputeLosses(s, enemy, enemy.Position, u, dist, backPos, replyFire, false, retaliate, 100);
                }
                if (charge && ClosingVolley(u, hex, enemy, pos))
                    taken += ComputeLosses(s, enemy, enemy.Position, u, 1, backPos, true, false, ClosingVolleyPercent, 100);
                return inflicted;
            }
            finally { enemy.InSquare = wasSquare; }
        }

        /// <summary>Runs one attack, with the defender striking back if it can, and logs it.</summary>
        public static BattleEvent Resolve(BattleState s, Formation att, Formation def, bool charge, int extraPercent, List<BattleEvent> log)
        {
            int dist = att.Position.DistanceTo(def.Position);
            bool ranged = IsFire(att, dist, charge);
            var pos = PositionVs(def, att, att.Position);

            if (charge && ClosingVolley(att, att.Position, def, pos))
            {
                // The defender fires first; the charge goes in only if the charger is still fighting.
                int roll0 = s.Rng.Range(85, 116);
                int volley = ComputeLosses(s, def, def.Position, att, PositionVs(att, def, def.Position), true, false, ClosingVolleyPercent, roll0);
                att.Strength -= volley;
                att.Morale -= MoraleLoss(att, volley) + GunShock(def) + ElephantShock(att, true);
                var vev = new BattleEvent
                {
                    Kind = BattleEventKind.Attacked, UnitId = def.Id, OtherId = att.Id, From = def.Position, To = att.Position,
                    Position = AttackPosition.Front, Ranged = true, DefenderLosses = volley,
                    Text = def.Name + " meets the charge of " + att.Name + " with a volley: " + volley + " lost",
                };
                log.Add(vev);
                Morale.Update(s, att, log);
                if (!att.IsActive) return vev;
            }

            int roll = s.Rng.Range(85, 116);
            int losses = ComputeLosses(s, att, att.Position, def, pos, ranged, charge, extraPercent, roll);

            int dir = att.Position.DirectionToNeighbor(def.Position);
            att.Facing = dir >= 0 ? dir : att.Position.RoughDirectionTo(def.Position);

            def.Strength -= losses;
            // Siege guns wear a wall down: each gun strike on a unit standing on a wall or gate hex is one hit on that hex.
            if (att.Profile.Guns && ranged && s.Map.HitWall(def.Position))
                log.Add(new BattleEvent { Kind = BattleEventKind.Message, UnitId = att.Id, OtherId = def.Id, From = att.Position, To = def.Position, Text = att.Name + " opens a breach at " + def.Position });
            int hit = pos == AttackPosition.Rear ? RearMoraleHit : pos == AttackPosition.Flank ? FlankMoraleHit : 0;
            var attMods = s.ModsOf(att);
            if (attMods != null) hit += pos == AttackPosition.Rear ? attMods.RearMoraleHitAdd : pos == AttackPosition.Flank ? attMods.FlankMoraleHitAdd : 0;
            def.Morale -= MoraleLoss(def, losses) + hit + GunShock(att) + ElephantShock(def, ranged);

            int attLosses = 0;
            if (Retaliates(def, dist, ranged, pos, out bool replyFire) && def.IsActive && pos != AttackPosition.Rear && def.Strength > 0)
            {
                int retaliate = pos == AttackPosition.Front ? RetaliateFrontPercent : RetaliateFlankPercent;
                var backPos = PositionVs(att, def, def.Position);
                int roll2 = s.Rng.Range(85, 116);
                attLosses = ComputeLosses(s, def, def.Position, att, backPos, replyFire, false, retaliate, roll2);
                att.Strength -= attLosses;
                att.Morale -= MoraleLoss(att, attLosses) + GunShock(def) + ElephantShock(att, replyFire);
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
            if (wasActive && !def.IsActive && att.IsActive) att.Morale = Math.Min(100, att.Morale + 5 + (attMods != null ? attMods.BreakMoraleAdd : 0));
            return ev;
        }
    }
}
