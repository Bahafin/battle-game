# Refought: privacy policy (DRAFT for the owner)

Not legal advice. Have it reviewed before publishing, fill in the bracketed parts, and host it at a public URL (App Store Connect requires one). Reflects what the code does as of 2026-12-01; update it whenever data collection changes.

---

**Refought privacy policy** (effective [date])

Refought is made by [owner or company name], [contact address]. Contact: [support email].

## What the game stores on your device
- Your best results for each battle, results waiting to be sent to the online board, and (once save/resume ships) your game in progress. This never leaves your device unless listed below.

## What is sent to our service provider
The game uses Unity Gaming Services (Unity Technologies) for accounts and leaderboards. When you play online the following is processed:
- A player ID created automatically for you (a guest account). No email, name or password is needed.
- If you choose Sign in with Apple: Apple tells us only that your Apple account is linked to your player ID. We do not receive your name or email address.
- The display name you choose (or a name generated for you), which other players see on leaderboards.
- Your scores: battle, side, score and number of turns.
- Technical data Unity collects to run its services (such as IP address and device type), under Unity's own privacy policy: https://unity.com/legal/privacy-policy

We do not sell your data, show ads or track you across other apps or websites.

## Who sees what
Other players see your display name and scores on leaderboards. Nothing else.

## Choices and deleting your data
- You can play without signing in to anything beyond the automatic guest account.
- In the game, Settings > Delete account removes your account. [Note for the owner: today this removes the Unity login but not leaderboard rows; either build the cleanup or state "your leaderboard entries are removed within [N] days on request at [email]".]
- You can ask us to delete or export your data at [support email].

## Children
The game is not directed to children under [13/16, choose per your age rating]. We do not knowingly collect data from them.

## Where data is processed
Unity processes data in the United States and other countries. If you are in the EU/UK, the legal basis is performing the game's online features you request (Art. 6(1)(b) GDPR) and our legitimate interest in keeping leaderboards fair.

## Changes
We will post changes here and update the date above.

---

## Owner checklist (delete before publishing)
- App Store Connect > App Privacy: declare **User ID** (player ID), **Gameplay content** (scores), **Other user content / Name** (display name), all "linked to the user", used for **App functionality**, not for tracking. Add **Device ID/Diagnostics** only if you enable Unity Analytics or crash reporting (currently off).
- Unity's DSA/Authentication notice: https://docs.unity.com/en-us/authentication/dsa-notifications (not integrated yet).
- Account deletion must remain reachable inside the app (guideline 5.1.1(v)).
