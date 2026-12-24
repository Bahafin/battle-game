using System;
using System.Collections.Generic;

namespace BattleGame.Core.Sim
{
    /// <summary>Winning is mostly a morale contest: formations shake, rout, and spread the panic to neighbors.</summary>
    public static class Morale
    {
        public const int RoutThreshold = 20;
        public const int ShakenThreshold = 45;
        public const int RoutSpread = 10;
        /// <summary>A formation reduced to this share (per mille) of its start strength is gone.</summary>
        public const int DestroyedPermille = 100;

        public static void Update(BattleState s, Formation f, List<BattleEvent> log)
        {
            if (!f.OnField) return;
            f.Morale = Math.Max(0, Math.Min(100, f.Morale));
            // H20: a general's ability can keep a formation above the rout line.
            var mods = s.ModsOf(f);
            if (mods != null && mods.MoraleFloor > 0 && f.Morale < mods.MoraleFloor && f.State != FormationState.Routing) f.Morale = mods.MoraleFloor;

            if ((long)f.Strength * 1000 <= (long)f.StartStrength * DestroyedPermille)
            {
                f.State = FormationState.Destroyed;
                log.Add(new BattleEvent { Kind = BattleEventKind.Destroyed, UnitId = f.Id, From = f.Position, Text = f.Name + " is destroyed" });
                SpreadPanic(s, f, log);
                return;
            }
            if (f.State == FormationState.Routing) return;

            if (f.Morale <= RoutThreshold)
            {
                f.State = FormationState.Routing;
                log.Add(new BattleEvent { Kind = BattleEventKind.Routed, UnitId = f.Id, From = f.Position, Text = f.Name + " breaks and routs" });
                SpreadPanic(s, f, log);
            }
            else if (f.Morale <= ShakenThreshold)
            {
                if (f.State == FormationState.Ready)
                    log.Add(new BattleEvent { Kind = BattleEventKind.Shaken, UnitId = f.Id, From = f.Position, Text = f.Name + " is shaken" });
                f.State = FormationState.Shaken;
            }
        }

        static void SpreadPanic(BattleState s, Formation source, List<BattleEvent> log)
        {
            foreach (var u in s.Units)
            {
                if (u == source || u.Side != source.Side || !u.IsActive) continue;
                if (u.Position.DistanceTo(source.Position) != 1) continue;
                var um = s.ModsOf(u);
                u.Morale -= um == null ? RoutSpread : Math.Max(0, RoutSpread - um.RoutSpreadCut);
                if (source.Profile.Elephant)
                {
                    // A stampede: maddened elephants run through their own line.
                    int trampled = (int)((long)u.Strength * Combat.ElephantTramplePermille / 1000);
                    u.Strength -= trampled;
                    u.Morale -= Combat.ElephantStampedeMorale;
                    log.Add(new BattleEvent { Kind = BattleEventKind.Message, UnitId = source.Id, OtherId = u.Id, From = source.Position, To = u.Position, Text = source.Name + " stampedes through " + u.Name + ": " + trampled + " lost" });
                }
                Update(s, u, log);
            }
        }

        public static void Rally(BattleState s, Formation f, List<BattleEvent> log)
        {
            if (!f.OnField || s.AdjacentEnemies(f).Count > 0) return;
            var rm = s.ModsOf(f);
            int rally = rm == null ? 0 : rm.RallyAdd;
            if (f.State == FormationState.Routing)
            {
                f.Morale = Math.Max(f.Morale + 20 + rally, RoutThreshold + 5);
                f.State = FormationState.Shaken;
            }
            else
            {
                f.Morale += 15 + rally;
            }
            f.Morale = Math.Min(f.Morale, Math.Max(f.StartMorale, RoutThreshold + 5));
            if (f.State == FormationState.Shaken && f.Morale > ShakenThreshold) f.State = FormationState.Ready;
            log.Add(new BattleEvent { Kind = BattleEventKind.Rallied, UnitId = f.Id, From = f.Position, Text = f.Name + " rallies" });
        }
    }
}
