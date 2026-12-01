using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace BattleGame.Online
{
    /// <summary>
    /// Asks iOS for a Sign in with Apple identity token (native code in Plugins/iOS/AppleSignInBridge.mm).
    /// Only available on an iOS device; everywhere else Available is false and Request reports "unavailable".
    /// The token is passed straight to the account service and is never logged or stored.
    /// </summary>
    public sealed class AppleSignIn : MonoBehaviour
    {
        public const string ObjectName = "RefoughtAppleSignIn";

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void Refought_AppleSignIn(string gameObjectName);
        public static bool Available => true;
#else
        public static bool Available => false;
#endif

        static AppleSignIn _instance;
        Action<string, string> _pending; // (token, error). error "cancelled" means the player backed out.

        static AppleSignIn Instance()
        {
            if (_instance != null) return _instance;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            return _instance = go.AddComponent<AppleSignIn>();
        }

        public static void Request(Action<string, string> done)
        {
            if (!Available) { done(null, "unavailable"); return; }
            var i = Instance();
            if (i._pending != null) { done(null, "busy"); return; }
            i._pending = done;
#if UNITY_IOS && !UNITY_EDITOR
            Refought_AppleSignIn(ObjectName);
#endif
        }

        // Called from native code through UnitySendMessage: "ok:<token>", "cancelled" or "error:<message>".
        public void OnAppleResult(string result)
        {
            var cb = _pending;
            _pending = null;
            if (cb == null || result == null) return;
            if (result.StartsWith("ok:", StringComparison.Ordinal)) cb(result.Substring(3), null);
            else if (result == "cancelled") cb(null, "cancelled");
            else cb(null, result.StartsWith("error:", StringComparison.Ordinal) ? result.Substring(6) : "error");
        }
    }
}
