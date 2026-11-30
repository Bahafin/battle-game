# Online features: what is built and what you set up

## Built (in the repo)
- **Device board** (works offline, no account): best 20 results per battle and side, saved to `scores.json`. Results wait in a queue until they can be delivered.
- **Accounts**: guest first (Unity anonymous sign-in, no email, no login screen), then **Sign in with Apple** is linked on top so scores survive a new phone. iOS only; Windows and Android stay guests.
- **Shared leaderboards** (Unity Leaderboards): one board per battle and side (`cannae_s0`, `cannae_s1`, `thermopylae_s0`, `thermopylae_s1`). Score is the 0-100 result, ties broken by fewer turns (`ScoreSubmission.RankValue`). Only normal-difficulty games are submitted.
- **Display names**: 3-16 characters, small blocklist (`NameRules`), friendly generated guest names.
- **Account deletion** (App Store guideline 5.1.1(v)) is implemented in the account service; a button still has to be placed in the UI (design lead).
- If the Unity project is not linked or the player is offline, the game runs on the device board with no errors.

## You set up (I cannot do these)
1. **Unity Cloud project**: in the Unity Editor, Edit > Project Settings > Services, create or link a project. This writes the Project ID into `ProjectSettings`; commit that change.
2. **Unity dashboard**: enable Authentication, and under ID Providers add **Sign in with Apple** with Bundle ID `com.refought.game`.
3. **Leaderboards**: create the four boards from `ugs/leaderboards/*.lb` (CLI: `ugs deploy ugs/leaderboards`, needs a Unity service account), or by hand: sort descending, update type keep best. Note: Unity says Leaderboards is "free for a limited time". Attach no billing without deciding.
4. **Apple Developer portal**: enable the **Sign in with Apple** capability on the App ID `com.refought.game`. Without it the iOS archive can fail to sign.
5. **App Store Connect**: update App Privacy answers (user ID, gameplay data / scores, display name) and publish a privacy policy URL.
6. **Unity DSA notices** (Unity requires apps that use Authentication to integrate its DSA notification API): not done; read https://docs.unity.com/en-us/authentication/dsa-notifications.

## Known gaps
- **Not tested on a device.** The Apple bridge (`Assets/Plugins/iOS/AppleSignInBridge.mm`) and the Xcode entitlement step compile only in the iOS CI job; sign-in itself needs a TestFlight build and an Apple ID.
- **Deleting an account removes the Unity login but not its leaderboard rows.** Removing those needs a small server-side step (Cloud Code or the admin API), not built.
- **Cheating**: scores are accepted from the device. Replay verification (seed + orders) is the planned next step.
- **Apple nonce** is not used (Unity's docs do not require one).
- UI is not placed yet: leaderboard screen, name editor, Sign in with Apple button and Delete account. The services are ready for it (`OnlineHost.Service`, `OnlineHost.Account`).
