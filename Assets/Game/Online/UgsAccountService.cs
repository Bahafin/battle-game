using System;
using BattleGame.Core.Online;
using Unity.Services.Authentication;
using Unity.Services.Core;

namespace BattleGame.Online
{
    /// <summary>
    /// Unity Authentication behind IAccountService. Guest first (anonymous sign-in), then Apple is linked on top.
    /// Callbacks run on the main thread (Unity's synchronization context resumes awaits there).
    /// </summary>
    public sealed class UgsAccountService : IAccountService
    {
        public AccountInfo Current { get; private set; } = new AccountInfo { Kind = AccountKind.None };
        public bool AppleAvailable => AppleSignIn.Available;
        public bool Ready { get; private set; }
        /// <summary>Short technical reason for the last failed sign-in or link, for the player to report. Never contains the Apple token.</summary>
        public string LastError { get; private set; }
        public event Action Changed;

        public async void SignInAsGuest(Action<AccountInfo> done)
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                Ready = true;
                await Refresh();
            }
            catch (Exception) { Ready = false; } // no Project ID yet, or offline: the game keeps working with the device board
            done?.Invoke(Current);
        }

        async System.Threading.Tasks.Task Refresh()
        {
            var auth = AuthenticationService.Instance;
            var kind = AccountKind.Guest;
            try
            {
                var info = await auth.GetPlayerInfoAsync();
                if (info.GetAppleId() != null) kind = AccountKind.Apple;
            }
            catch (Exception) { }
            string name = auth.PlayerName;
            if (string.IsNullOrEmpty(name))
            {
                try { name = await auth.GetPlayerNameAsync(); } catch (Exception) { }
            }
            Current = new AccountInfo { Kind = kind, PlayerId = auth.PlayerId, DisplayName = Clean(name) };
            Changed?.Invoke();
        }

        /// <summary>Unity appends "#12345" to every name; players do not see it.</summary>
        public static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            int h = name.LastIndexOf('#');
            return h > 0 ? name.Substring(0, h).Replace('_', ' ') : name.Replace('_', ' ');
        }

        public void LinkApple(Action<LinkOutcome> done) => Apple(false, done);
        public void SwitchToApple(Action<LinkOutcome> done) => Apple(true, done);

        void Apple(bool signInInstead, Action<LinkOutcome> done)
        {
            if (!Ready || !AppleSignIn.Available) { done?.Invoke(LinkOutcome.Unavailable); return; }
            AppleSignIn.Request(async (token, error) =>
            {
                LastError = null;
                if (token == null)
                {
                    LastError = "apple:" + error;
                    UnityEngine.Debug.Log("Sign in with Apple did not return a token: " + error);
                    done?.Invoke(error == "cancelled" ? LinkOutcome.Cancelled : LinkOutcome.Failed);
                    return;
                }
                try
                {
                    if (signInInstead) await AuthenticationService.Instance.SignInWithAppleAsync(token);
                    else await AuthenticationService.Instance.LinkWithAppleAsync(token);
                    await Refresh();
                    done?.Invoke(LinkOutcome.Linked);
                }
                catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
                {
                    done?.Invoke(LinkOutcome.AlreadyLinkedElsewhere);
                }
                catch (AuthenticationException e)
                {
                    LastError = "unity:" + e.ErrorCode;
                    UnityEngine.Debug.Log("Unity Authentication refused the Apple sign-in, error code " + e.ErrorCode);
                    done?.Invoke(LinkOutcome.Failed);
                }
                catch (Exception e)
                {
                    LastError = "error:" + e.GetType().Name;
                    UnityEngine.Debug.Log("Apple sign-in failed: " + e.GetType().Name);
                    done?.Invoke(LinkOutcome.Failed);
                }
            });
        }

        public async void SetDisplayName(string name, Action<string> done)
        {
            string problem = NameRules.Check(name);
            if (problem != null) { done?.Invoke(problem); return; }
            if (!Ready) { done?.Invoke("You are offline. Try again when you are connected."); return; }
            try
            {
                // Unity names cannot contain spaces.
                await AuthenticationService.Instance.UpdatePlayerNameAsync(name.Trim().Replace(' ', '_'));
                await Refresh();
                done?.Invoke(null);
            }
            catch (Exception) { done?.Invoke("Could not save the name. Try again later."); }
        }

        public async void DeleteAccount(Action<string> done)
        {
            if (!Ready) { done?.Invoke("You are offline. Try again when you are connected."); return; }
            try
            {
                await AuthenticationService.Instance.DeleteAccountAsync();
                Ready = false;
                Current = new AccountInfo { Kind = AccountKind.None };
                Changed?.Invoke();
                done?.Invoke(null);
            }
            catch (Exception) { done?.Invoke("Could not delete the account. Try again later."); }
        }

        public void SignOut()
        {
            try { AuthenticationService.Instance.SignOut(true); } catch (Exception) { }
            Ready = false;
            Current = new AccountInfo { Kind = AccountKind.None };
            Changed?.Invoke();
        }
    }
}
