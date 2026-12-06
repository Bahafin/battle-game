using System.Collections.Generic;
using System.Text;
using BattleGame.Core.Generals;

namespace BattleGame.UnityView
{
    /// <summary>Plain-words descriptions of a general's bonuses, built from the ModifierSet so the text always matches the rules (docs/design/generals.md 2.2).</summary>
    public static class GeneralText
    {
        static string ScopeName(int i)
        {
            switch ((ModScope)i)
            {
                case ModScope.Infantry: return S.T("gen.scope.infantry");
                case ModScope.Heavy: return S.T("gen.scope.heavy");
                case ModScope.Cavalry: return S.T("gen.scope.cavalry");
                case ModScope.Ranged: return S.T("gen.scope.ranged");
                case ModScope.Firearm: return S.T("gen.scope.firearm");
                default: return S.T("gen.scope.guns");
            }
        }

        static string Signed(int v) => (v >= 0 ? "+" : "") + v;

        /// <summary>One short line per effect.</summary>
        public static List<string> Lines(ModifierSet m)
        {
            var r = new List<string>();
            if (m == null) return r;
            if (m.All != 100) r.Add(S.F("gen.fx.dealt_all", Signed(m.All - 100)));
            for (int i = 0; i < ModifierSet.ScopeCount; i++) if (m.Dealt[i] != 100) r.Add(S.F("gen.fx.dealt", ScopeName(i), Signed(m.Dealt[i] - 100)));
            if (m.AllTaken != 100) r.Add(S.F("gen.fx.taken_all", Signed(m.AllTaken - 100)));
            for (int i = 0; i < ModifierSet.ScopeCount; i++) if (m.Taken[i] != 100) r.Add(S.F("gen.fx.taken", ScopeName(i), Signed(m.Taken[i] - 100)));
            for (int i = 0; i < ModifierSet.ScopeCount; i++) if (m.Charge[i] != 0) r.Add(S.F("gen.fx.charge", ScopeName(i), Signed(m.Charge[i])));
            if (m.FlankAdd != 0) r.Add(S.F("gen.fx.flank", Signed(m.FlankAdd)));
            if (m.RearAdd != 0) r.Add(S.F("gen.fx.rear", Signed(m.RearAdd)));
            if (m.FlankTakenAdd != 0) r.Add(S.F("gen.fx.flank_taken", Signed(m.FlankTakenAdd)));
            if (m.FlankMoraleHitAdd != 0 || m.RearMoraleHitAdd != 0) r.Add(S.F("gen.fx.shock", Signed(m.FlankMoraleHitAdd), Signed(m.RearMoraleHitAdd)));
            if (m.StartMoraleAdd != 0) r.Add(S.F("gen.fx.start_morale", Signed(m.StartMoraleAdd)));
            if (m.RallyAdd != 0) r.Add(S.F("gen.fx.rally", Signed(m.RallyAdd)));
            if (m.RecoveryAdd != 0) r.Add(S.F("gen.fx.recovery", Signed(m.RecoveryAdd)));
            if (m.RoutSpreadCut != 0) r.Add(S.F("gen.fx.rout_spread", m.RoutSpreadCut));
            if (m.EncircledCut != 0) r.Add(S.F("gen.fx.encircled", m.EncircledCut));
            if (m.EncircleAdd != 0) r.Add(S.F("gen.fx.encircle", Signed(m.EncircleAdd)));
            if (m.BreakMoraleAdd != 0) r.Add(S.F("gen.fx.break_morale", Signed(m.BreakMoraleAdd)));
            if (m.CutDownOwnPct != 100) r.Add(S.F("gen.fx.cutdown_own", m.CutDownOwnPct));
            if (m.CutDownCavPct != 100) r.Add(S.F("gen.fx.cutdown_cav", m.CutDownCavPct));
            if (m.MoveAdd != 0) r.Add(S.F("gen.fx.move", Signed(m.MoveAdd)));
            if (m.WithdrawAdd != 0) r.Add(S.F("gen.fx.withdraw", Signed(m.WithdrawAdd)));
            if (m.SeizeInitiative) r.Add(S.T("gen.fx.initiative"));
            if (m.IgnoreZoc) r.Add(S.T("gen.fx.zoc"));
            if (m.IgnoreShaken) r.Add(S.T("gen.fx.shaken"));
            if (m.MoraleFloor > 0) r.Add(S.F("gen.fx.floor", m.MoraleFloor));
            return r;
        }

        public static string Passive(General g) => Join(Lines(g.Passive));

        /// <summary>The ability's effect in words: what it changes, for how long, who it affects.</summary>
        public static string Ability(General g)
        {
            var a = g.Ability;
            if (a == null) return "";
            var lines = Lines(a.Mods);
            if (a.MoraleInstant != 0) lines.Add(S.F("gen.fx.morale_now", Signed(a.MoraleInstant)));
            if (a.DropOrder) lines.Add(S.T("gen.fx.drop_order"));
            if (a.FaceEnemy) lines.Add(S.T("gen.fx.face_enemy"));
            string who = a.Target == AbilityTarget.None ? S.T("gen.who.side")
                       : a.Target == AbilityTarget.Enemy ? S.T("gen.who.enemy")
                       : a.Radius > 0 ? S.F("gen.who.own_near", a.Radius) : S.T("gen.who.own");
            if (a.Requires.HasValue) who += " " + S.F("gen.who.only", ScopeName((int)a.Requires.Value));
            string duration = a.Turns > 1 ? S.F("gen.turns", a.Turns) : S.T("gen.turn");
            return who + ", " + duration + ": " + Join(lines);
        }

        static string Join(List<string> lines)
        {
            if (lines.Count == 0) return S.T("gen.fx.none");
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++) { if (i > 0) sb.Append("; "); sb.Append(lines[i]); }
            return sb.ToString();
        }

        public static string EraName(string era)
        {
            switch (era)
            {
                case Eras.Ancient: return S.T("gen.era.ancient");
                case Eras.Medieval: return S.T("gen.era.medieval");
                case Eras.EarlyModern: return S.T("gen.era.earlymodern");
                case Eras.Napoleonic: return S.T("gen.era.napoleonic");
                default: return S.T("gen.era.modern");
            }
        }
    }
}
