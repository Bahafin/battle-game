using System;
using System.IO;
using BattleGame.Core.Data;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Save and resume. The save is the core's SaveData (battle, side, difficulty, seed, deployments and every turn's
    /// orders); resuming replays it, which is exact because the core is deterministic. It is written when the battle begins
    /// and again as each turn is ended (so a replay that is cut short still resumes after that turn), and deleted when the
    /// battle ends. Orders given in the turn in progress are not saved. Recording runs never save.
    /// </summary>
    public sealed partial class BattleView
    {
        SaveData _save;
        string _saveNotice = "";

        static string SavePath => Path.Combine(Application.persistentDataPath, "battle-save.json");

        /// <summary>Reads and checks the save file; a damaged or outdated one is deleted.</summary>
        void LoadSaveInfo()
        {
            _save = null;
            try
            {
                if (!File.Exists(SavePath)) return;
                var save = SaveData.FromJson(File.ReadAllText(SavePath));
                if (save.Started && _defs.ContainsKey(save.BattleId)) _save = save;
                else DeleteSave();
            }
            catch (Exception)
            {
                DeleteSave();
            }
        }

        void SaveGame()
        {
            if (RecordingOptions.Active || ShotOptions.Active || PerfActive || _session == null || _session.Phase != BattlePhase.Command) return;
            try
            {
                var save = _session.ToSave();
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, save.ToJson());
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
                _save = save;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not save the battle: " + e.Message);
            }
        }

        void DeleteSave()
        {
            _save = null;
            try { if (File.Exists(SavePath)) File.Delete(SavePath); } catch (Exception) { }
        }

        string ResumeLabel()
        {
            if (_resumeFor == _save && _resumeLabel != null) return _resumeLabel;
            var def = _defs[_save.BattleId];
            _resumeFor = _save;
            if (_save.TurnMode == TurnModes.UnitTurn)
                return _resumeLabel = S.F("ut.resume_label", def.Name, def.Sides[_save.PlayerSide].Name, UnitTurnUi.ResumeRound(_save, def));
            return _resumeLabel = "Resume: " + def.Name + " as " + def.Sides[_save.PlayerSide].Name + ", turn " + Mathf.Min(_save.Turns.Count + 1, def.MaxTurns);
        }

        void ResumeGame()
        {
            if (_save == null) return;
            try
            {
                if (!SelectBattle(_save.BattleId)) throw new InvalidOperationException("battle not found");
                var session = BattleSession.FromSave(_def, _save, Generals);
                _cadet = _save.Difficulty == Difficulty.Cadet;
                StartBattle(_save.PlayerSide, session);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not resume the battle: " + e.Message);
                DeleteSave();
                _saveNotice = S.T("save.that_saved_battle_could_not");
            }
        }
    }
}
