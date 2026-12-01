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
