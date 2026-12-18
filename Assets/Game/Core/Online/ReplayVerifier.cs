using System;
using BattleGame.Core.Data;
using BattleGame.Core.Generals;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;

namespace BattleGame.Core.Online
{
    public sealed class VerifyResult
    {
        public bool Valid;
        public string Reason;
        public int Score;
        public int Turns;
        public int Winner;
    }

    /// <summary>
    /// Re-plays a save (seed, deployment and every order) from scratch and works out the real result.
    /// Unlike BattleSession.FromSave this is strict: any illegal deployment or order makes the replay invalid, so a
    /// forged save cannot reach a score the rules would not allow. Used by the headless verifier tool and, later,
    /// by server code that checks submitted scores.
    /// </summary>
    public static class ReplayVerifier
    {
        /// <param name="catalog">The generals roster. Required for a save that names a general; a Classic save ignores it.</param>
        public static VerifyResult Verify(BattleDefinition def, SaveData save, GeneralCatalog catalog = null)
        {
            try
            {
                if (save.BattleId != def.Id) return Fail("The save is for a different battle.");
                if (save.PlayerSide < 0 || save.PlayerSide > 1) return Fail("Bad side.");
                if (save.Difficulty != Difficulty.Normal) return Fail("Only normal-difficulty games count.");
                if (!save.Started) return Fail("The battle never started.");

                General general = null;
                if (save.General != null)
                {
                    if (catalog == null) return Fail("The save names a general but no generals roster was given.");
                    if (save.GeneralsRev != catalog.Rev) return Fail("Unknown generals revision " + save.GeneralsRev + ".");
                    general = catalog.Find(save.General);
                    if (general == null) return Fail("Unknown general '" + save.General + "'.");
                }
                else if (save.AiGeneral != null || save.Ability != null) return Fail("An AI general or ability without a general.");

                var s = BattleSession.Start(def, save.PlayerSide, save.Difficulty, save.Seed, general, catalog);
                if (s.AiGeneral?.Id != save.AiGeneral) return Fail("The AI general '" + save.AiGeneral + "' differs from the recomputed '" + s.AiGeneral?.Id + "'.");
                foreach (var d in save.Deployments)
                {
                    if (d.FacingOnly) s.SetFacing(d.UnitId, d.Facing);
                    else if (!s.TryDeploy(d.UnitId, Hex.FromOffset(d.Col, d.Row), out var err)) return Fail("Illegal deployment: " + err);
                }
                s.BeginBattle();
                if (save.TurnMode != def.TurnMode) return Fail("The save's turn mode '" + save.TurnMode + "' differs from the battle's '" + def.TurnMode + "'.");
                if (def.TurnMode == TurnModes.UnitTurn)
                {
                    if (save.Turns.Count > 0) return Fail("A unit-turn save has no per-turn orders.");
                    if (!s.TryReplayUnitTurn(save, out var uerr)) return Fail("Illegal unit-turn replay: " + uerr);
                    if (s.Phase != BattlePhase.Ended) return Fail("The battle was not finished.");
                    var ur = s.GetResult();
                    return new VerifyResult { Valid = true, Score = ur.Score.Total, Turns = ur.TurnsPlayed, Winner = ur.Winner };
                }
                if (save.Activations.Count > 0) return Fail("A Classic save has no activations.");
                int turn = 0;
                bool abilityFired = false;
                foreach (var orders in save.Turns)
                {
                    if (s.Phase != BattlePhase.Command) return Fail("Orders continue after the battle ended.");
                    turn++;
                    foreach (var o in orders)
                        if (!s.TryIssueOrder(o, out var err)) return Fail("Illegal order on turn " + turn + ": " + err);
                    if (save.Ability != null && save.Ability.Turn == s.State.Turn)
                    {
                        if (s.AbilityUsed) return Fail("The ability was used twice.");
                        if (!s.TryUseAbility(save.Ability.UnitId, out var aerr)) return Fail("Illegal ability on turn " + save.Ability.Turn + ": " + aerr);
                        abilityFired = true;
                    }
                    s.EndTurn();
                }
                if (save.Ability != null && !abilityFired) return Fail("The ability turn " + save.Ability.Turn + " is not a turn of this battle (after the end or never reached).");
                if (s.Phase != BattlePhase.Ended) return Fail("The battle was not finished.");
                var r = s.GetResult();
                return new VerifyResult { Valid = true, Score = r.Score.Total, Turns = r.TurnsPlayed, Winner = r.Winner };
            }
            catch (Exception e)
            {
                return Fail("Replay failed: " + e.Message);
            }
        }

        /// <summary>True when the replay is valid and matches what the client claimed. <paramref name="expectedWeekId"/> is the current weekly-general id (0 = none); a claim with another week is rejected.</summary>
        public static bool Matches(BattleDefinition def, SaveData save, ScoreSubmission claimed, out string reason, GeneralCatalog catalog = null, int expectedWeekId = 0)
        {
            if (def.TurnMode == TurnModes.UnitTurn || claimed.TurnMode == TurnModes.UnitTurn) { reason = "Unit-turn results have no online board."; return false; }
            var v = Verify(def, save, catalog);
            if (!v.Valid) { reason = v.Reason; return false; }
            if (claimed.Board.BattleId != def.Id || claimed.Board.Side != save.PlayerSide) { reason = "Wrong board."; return false; }
            if (claimed.Score != v.Score || claimed.Turns != v.Turns) { reason = "Claimed " + claimed.Score + " in " + claimed.Turns + " turns, replay gives " + v.Score + " in " + v.Turns + "."; return false; }
            // Classic needs no general; Commanders needs one (a known id, checked by Verify). Ownership of a paid general cannot be proven here.
            bool commanders = claimed.Board.Class == BoardClass.Commanders;
            if (commanders != (save.General != null)) { reason = commanders ? "A Commanders score needs a general." : "A Classic score cannot use a general."; return false; }
            // The save does not record the week; the caller (a server) says which "general of the week" is current, 0 for none.
            if (claimed.WeekId != expectedWeekId) { reason = "The claimed week " + claimed.WeekId + " differs from the expected week " + expectedWeekId + "."; return false; }
            if (claimed.WeekId != 0 && !commanders) { reason = "A Classic score cannot carry a week."; return false; }
            if (claimed.GeneralId != save.General) { reason = "The claimed general differs from the replay."; return false; }
            if (claimed.AiGeneralId != save.AiGeneral) { reason = "The claimed AI general differs from the replay."; return false; }
            if (claimed.Seed != save.Seed) { reason = "Seed differs."; return false; }
            reason = null;
            return true;
        }

        static VerifyResult Fail(string reason) => new VerifyResult { Valid = false, Reason = reason };
    }
}
