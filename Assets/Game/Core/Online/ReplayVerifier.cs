using System;
using BattleGame.Core.Data;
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
        public static VerifyResult Verify(BattleDefinition def, SaveData save)
        {
            try
            {
                if (save.BattleId != def.Id) return Fail("The save is for a different battle.");
                if (save.PlayerSide < 0 || save.PlayerSide > 1) return Fail("Bad side.");
                if (save.Difficulty != Difficulty.Normal) return Fail("Only normal-difficulty games count.");
                if (!save.Started) return Fail("The battle never started.");

                var s = BattleSession.Start(def, save.PlayerSide, save.Difficulty, save.Seed);
                foreach (var d in save.Deployments)
                {
                    if (d.FacingOnly) s.SetFacing(d.UnitId, d.Facing);
                    else if (!s.TryDeploy(d.UnitId, Hex.FromOffset(d.Col, d.Row), out var err)) return Fail("Illegal deployment: " + err);
                }
                s.BeginBattle();
                int turn = 0;
                foreach (var orders in save.Turns)
                {
                    if (s.Phase != BattlePhase.Command) return Fail("Orders continue after the battle ended.");
                    turn++;
                    foreach (var o in orders)
                        if (!s.TryIssueOrder(o, out var err)) return Fail("Illegal order on turn " + turn + ": " + err);
                    s.EndTurn();
                }
                if (s.Phase != BattlePhase.Ended) return Fail("The battle was not finished.");
                var r = s.GetResult();
                return new VerifyResult { Valid = true, Score = r.Score.Total, Turns = r.TurnsPlayed, Winner = r.Winner };
            }
            catch (Exception e)
            {
                return Fail("Replay failed: " + e.Message);
            }
        }

        /// <summary>True when the replay is valid and matches what the client claimed.</summary>
        public static bool Matches(BattleDefinition def, SaveData save, ScoreSubmission claimed, out string reason)
        {
            var v = Verify(def, save);
            if (!v.Valid) { reason = v.Reason; return false; }
            if (claimed.Board.BattleId != def.Id || claimed.Board.Side != save.PlayerSide) { reason = "Wrong board."; return false; }
            if (claimed.Score != v.Score || claimed.Turns != v.Turns) { reason = "Claimed " + claimed.Score + " in " + claimed.Turns + " turns, replay gives " + v.Score + " in " + v.Turns + "."; return false; }
            if (claimed.Seed != save.Seed) { reason = "Seed differs."; return false; }
            reason = null;
            return true;
        }

        static VerifyResult Fail(string reason) => new VerifyResult { Valid = false, Reason = reason };
    }
}
