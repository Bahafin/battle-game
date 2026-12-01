using System;
using System.IO;
using BattleGame.Core.Online;
using UnityEngine;

namespace BattleGame.Online
{
    /// <summary>
    /// Owns the player's online state for the whole app: the device board (saved to disk), the Unity account and the
    /// shared board. Starts itself. The game calls Host.Service.Report(...) when a battle ends and never waits on it.
    /// </summary>
    public sealed class OnlineHost : MonoBehaviour
    {
        public static OnlineHost Instance { get; private set; }
        public static OnlineService Service => Instance != null ? Instance._service : null;
        public static UgsAccountService Account => Instance != null ? Instance._account : null;

        OnlineService _service;
        UgsAccountService _account;
        string _path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("RefoughtOnline");
            DontDestroyOnLoad(go);
            go.AddComponent<OnlineHost>();
        }

        void Awake()
        {
            Instance = this;
            _path = Path.Combine(Application.persistentDataPath, "scores.json");
            string json = null;
            try { if (File.Exists(_path)) json = File.ReadAllText(_path); } catch (Exception) { }
            var local = LocalScoreBoard.FromJson(json);
            local.Changed += Save;
            _service = new OnlineService(local);
            _account = new UgsAccountService();
            _account.SignInAsGuest(info =>
            {
                if (!_account.Ready) return; // offline or not set up: stay on the device board
                if (!string.IsNullOrEmpty(info.DisplayName)) local.PlayerName = info.DisplayName;
                _account.Changed += () => { if (!string.IsNullOrEmpty(_account.Current.DisplayName)) local.PlayerName = _account.Current.DisplayName; };
                _service.SetRemote(new UgsScoreService(_account));
            });
            // Setup check for the owner/CI: Refought.exe -onlinesmoke result.txt  (signs in as a guest, reads one board, quits).
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-onlinesmoke") StartCoroutine(Smoke(args[i + 1]));
        }

        System.Collections.IEnumerator Smoke(string file)
        {
            Application.runInBackground = true;
            float t = 0f;
            while (!_account.Ready && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            string text = "ready=" + _account.Ready + " signedIn=" + _account.Current.SignedIn + " hasPlayerId=" + !string.IsNullOrEmpty(_account.Current.PlayerId);
            if (_account.Ready)
            {
                bool done = false;
                new UgsScoreService(_account).Fetch(new BoardKey("cannae", 0), 5, (rows, err) =>
                {
                    text += " board_cannae_s0=" + (err == null ? "ok rows=" + rows.Count : "ERROR " + err);
                    done = true;
                });
                t = 0f;
                while (!done && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
                if (!done) text += " board_cannae_s0=timeout";
            }
            try { File.WriteAllText(file, text); } catch (Exception) { }
            Application.Quit();
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus && _service != null) _service.Flush(); // the network may be back
        }

        void Save()
        {
            try { File.WriteAllText(_path, _service.Local.ToJson()); } catch (Exception) { }
        }
    }
}
