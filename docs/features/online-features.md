# Online features: leaderboards and user management (research)

Checked: 2026-11-30, public pages only (no accounts created, nothing signed up). Numbers come from the vendors' own pages (URLs beside each). Items marked **[unverified]** are from general knowledge, or from a page that did not state the point. Vendor pricing changes often; recheck before committing.

## 0. Summary

| Stage | What | Single best option | Main risk | Money starts when |
|---|---|---|---|---|
| 0 | No server. Local boards plus platform boards | Game Center (iOS) + Steam leaderboards (Windows); Play Games Services only if Android ships | Boards are per platform and cannot be merged. Steam client writes are cheatable | Only fixed fees: Apple Developer Program, Steam Direct $100 per app. Nothing usage-based |
| 1 | Optional cross-platform backend | Unity Gaming Services (Authentication + Leaderboards + Cloud Code) | Leaderboards is "free for a limited time" with no end date or later price published | When Unity ends the Leaderboards promotion, or Cloud Code/Cloud Save usage passes the free amounts with a payment method on file |
| 1 (alt, cannot bill) | Cloudflare Workers + D1 | Free plan hard-stops (errors) and never bills unless you upgrade ($5/month) | More code to write and own (auth, moderation); the C# simulation cannot run in a 10 ms Worker | Only if the owner clicks upgrade |

## 1. Platform-native options

Each works on its own platform only. None gives a cross-platform board.

### Apple Game Center (iOS/macOS/tvOS)
- Cost: no per-use fee. Needs the Apple Developer Program (about $99/year, **[unverified]** here, but the owner needs it anyway for TestFlight/App Store).
- Setup: App Store Connect, select the app, Game Center in the sidebar, add leaderboards. Leaderboards must be approved ("Submit Game Center components") before players see them. Once live or submitted they cannot be deleted, only archived. https://developer.apple.com/help/app-store-connect/configure-game-center/configure-leaderboards
- Limits: 100 leaderboards per app, or up to 500 using up to 100 leaderboard sets (100 per set). Types: Classic (never resets) and Recurring (reset schedule from 5 minutes to 30 days). Same source.
- Identity: sign-in is the device's Apple/Game Center account, so no login screen to build. Rules: don't show Player IDs, don't mine or reverse-lookup them (guidelines 4.5.3, 4.5.5). https://developer.apple.com/app-store/review/guidelines/
- Anti-cheat: **[unverified]** no server-side hook for you to verify scores; the client submits them.
- Unity: Apple's open-source Unity plug-ins, Apple.Core + Apple.GameKit (leaderboards, achievements, matchmaking). Install by building `.tgz` packages with `python3 build.py`; no tagged releases shown on the repo page; 236 commits, 16 open issues; iOS 15.6+. Developer-forum threads report trouble opening the leaderboard UI. https://github.com/apple/unityplugins
- Does Game Center satisfy Guideline 4.8? 4.8 applies to a third-party/social login used to set up the app's *primary account*. Game Center is not named there. Using Game Center alone should not trigger 4.8 (inference; the text is silent on it).

### Steamworks (Windows)
- Cost: Steam Direct $100 per app, non-refundable, recoupable once the app reaches $1,000 adjusted gross revenue. Also identity/tax verification (15-30 days), 21 days after paying before release, and a "coming soon" page for 2 weeks. https://partner.steamgames.com/steamdirect . No extra cost for leaderboards or achievements is stated.
- Leaderboards: created in the Steamworks app admin or with `FindOrCreateLeaderboard`. Up to 10,000 per title. One entry per player per board. Score is an int32 plus up to 64 int32 of "details". Reads can be limited to Friends. A replay file can be attached to a score with `AttachLeaderboardUGC` (stored through Steam Cloud). No upload rate limits stated. https://partner.steamgames.com/doc/features/leaderboards
- Anti-cheat: setting Writes to Trusted blocks client writes, so scores can only be set via the `SetLeaderboardScore` Web API, i.e. from your own server. Same source.
- Unity: Steamworks.NET (MIT, Unity package, Windows/macOS/Linux, built against Steamworks SDK 1.65). https://github.com/rlabrecque/Steamworks.NET . Facepunch.Steamworks is the alternative **[not verified here]**.

### Google Play Games Services (Android only; only if Google Play ships)
- Cost: no usage fee on the pages read. Google Play developer fee (about $25 one time) **[unverified]**.
- Leaderboards: up to 70 per game. Daily, weekly and all-time views are automatic (reset at UTC-7). Public and social views. Optional min/max score limits to discard clearly fraudulent scores, `Players.hide` to hide a cheater, and "tamper protection" (Android only, on by default for new boards). https://developer.android.com/games/pgs/leaderboards
- Unity: Google Play Games plugin for Unity (v11+ has automatic sign-in), installed from a `.unitypackage` in the GitHub repo. https://developer.android.com/games/pgs/unity/unity-start

### Cross-platform verdict
Game Center, Steam and PGS are three separate player pools. A player on iPhone and on Windows has two identities and two boards. Acceptable for Stage 0.

## 2. Cross-platform backends (free tiers)

**Unity Gaming Services (UGS)**
- Free: Authentication free. Leaderboards "free for a limited time" (no end date and no later price on the English page; a machine-translated CN page says the same). Cloud Save 5 GiB, 1M writes, 1M reads per month. Cloud Code 1M invocations, 20 compute hours, 1 GiB egress per month. Remote Config free. https://unity.com/products/gaming-services/pricing
- Beyond free: listed pay-as-you-go rates (Cloud Save $0.50/GiB, $0.025 per 10k writes, $0.009 per 10k reads; Cloud Code $1.50/M invocations, $0.00002 per compute second, $0.25/GiB egress). The page does **not** say whether usage stops or bills at the limit, or whether a payment method is required first **[unverified]**.
- Unity SDK: official Unity packages for iOS, Android, Windows. Anonymous sign-in plus linking Apple/Google/Facebook/Steam is described at https://docs.unity.com/en-us/authentication/use-cases . Game Center / PGS providers **[unverified]**.
- Effort: low, about 4-6 days.

**Firebase**
- Spark (no card): Auth 50K MAU; Firestore 1 GiB, 20K writes/day, 50K reads/day, 10 GiB/month egress; Realtime DB 100 simultaneous connections, 1 GB, 10 GB/month. **Cloud Functions are not available on Spark; Blaze (pay as you go, card) is required** (2M invocations/month free, then $0.40/M). https://firebase.google.com/pricing
- Spark behaviour at quota: page does not say **[unverified]**. Blaze bills past the free amounts.
- Unity SDK: iOS and Android supported. **Desktop (Windows) is beta and "only for workflows during the development of your game, not for publicly shipping code"**. https://firebase.google.com/docs/unity/setup . This rules it out for the Windows/Steam build.
- Effort: medium, 6-9 days.

**Supabase**
- Free: 2 active projects, 500 MB DB per project, 50K MAU, 5 GB egress, 500K Edge Function invocations; **free projects pause after 1 week of inactivity**. Pro from $25/month, spend cap on by default. https://supabase.com/pricing
- Free-plan behaviour past quota **[unverified]**. No official Unity SDK verified (community client or plain REST).
- Effort: medium, 6-9 days.

**PlayFab (Microsoft)**
- "Development Mode": up to 10 titles, each limited to **1,000 lifetime player accounts**. Pay-as-you-go is $0/month but most meters have no free quota; Standard $99/month. Overage shows as billed "Additional Usage". The page does not say what happens after 1,000 players. https://developer.microsoft.com/en-us/games/products/playfab/pricing
- Not recommended: the free path is capped at 1,000 players.

**Nakama / Heroic Labs**
- Self-hosted is Apache-2, free software, but needs CockroachDB/Postgres and a host you pay for. https://github.com/heroiclabs/nakama . Heroic Cloud: no free tier listed; Satori from $600/month; Nakama cloud price not shown. https://heroiclabs.com/pricing/
- Official Unity client. Effort high, 8-12 days plus running a server. Conflicts with "no server, no budget".

**Appwrite**
- Free: 2 projects, resources shared across projects; numeric limits not on the pages fetched **[unverified]** (see https://appwrite.io/pricing). Free plan **hard-stops**: API access denied after the bandwidth limit, function executions disabled for the period; Pro continues with overage and offers a budget cap. https://appwrite.io/docs/advanced/billing/free
- No official Unity SDK verified. Effort 7-10 days.

**Cloudflare Workers + D1 (plain serverless)**
- Workers Free: 100,000 requests/day, 10 ms CPU per request. D1 Free: 5M rows read/day, 100K rows written/day, 5 GB storage, 10 databases. https://developers.cloudflare.com/workers/platform/pricing/ , https://developers.cloudflare.com/d1/platform/pricing/
- **Hard stop, no bill**: past the daily limit Workers returns error 1027 (or bypasses the Worker if fail-open), D1 errors until 00:00 UTC. Paid plan is a $5/month minimum, only if you upgrade. https://developers.cloudflare.com/workers/platform/limits/
- No SDK; plain HTTPS from UnityWebRequest on every platform. Effort 8-12 days (auth, rate limiting, moderation, queries all yours).

Privacy (general, **[unverified]** against each vendor's DPA): all are US companies; for EU players you need a privacy policy naming the processor and data location, and a deletion path.

## 3. User management

- **Guest first.** First launch creates an anonymous account (UGS `SignInAnonymouslyAsync`, or a random device-local ID on a custom backend). No login screen. Scores show a generated name until the player edits it. Switching device loses the guest account; tell the player.
- **Optional linking** later: Sign in with Apple (iOS), Google (Android), Steam (Windows).
- **Sign in with Apple (Guideline 4.8).** Apps that use a third-party or social login "(such as Facebook Login, Google Sign-In ...)" to set up or authenticate the user's primary account "must also offer as an equivalent option another login service" that limits collection to name and email, allows a private email, and does not track interactions for advertising without consent. That is Sign in with Apple in practice. Exceptions include apps that exclusively use the company's own account system. Game Center is not named. Safest: on iOS offer guest + Apple + Game Center, no Google/Facebook. https://developer.apple.com/app-store/review/guidelines/
- **Account deletion (5.1.1(v)).** "If your app supports account creation, you must also offer account deletion within the app." Also: "If your app doesn't include significant account-based features, let people use it without a login." Guest-first fits this. A custom/UGS backend needs an in-app "Delete my data" that removes the user and scores. Game Center data is Apple's, not yours.
- **Google Play.** Data safety form is mandatory for every published app (not internal-test-only), with a privacy policy even when collecting nothing, and it must stay accurate; it asks whether users can request deletion. https://support.google.com/googleplay/android-developer/answer/10787469 . Google's separate account-deletion rule for apps with account creation is **[unverified]** (not stated on that page).
- **Apple privacy nutrition label.** Required in App Store Connect; you answer for third-party SDKs; tracking identifiers need App Tracking Transparency. https://developer.apple.com/app-store/user-privacy-and-data-use/ . Which categories a leaderboard triggers is **[unverified]**; assume User ID and Gameplay Content, linked to identity, once there is a backend.
- **Privacy policy** needed from the moment any server exists: what is stored (random ID, display name, score, replay), why, retention, deletion, contact.
- **Children.** Mature-teen rated, so not the Kids Category (Kids rules 1.3 forbid third-party analytics and ads). COPPA/GDPR-K can still apply if you have actual knowledge of under-13 users **[unverified, legal point; get advice]**. Keep it light: no free text beyond a short display name, no chat, no email, no birthdate (5.1.4 limits asking), honest age rating (2.3.6).
- **Minimum user record:** `userId` (random), `displayName`, `createdAt`, optional `linkedProvider + providerId`. No email, no IP stored.
- **UGC rules (1.2).** A public display name is user-generated content: filter objectionable material, offer a report mechanism with timely response, block abusive users, publish contact info.

## 4. Leaderboard design

- **Boards:** one per `battle x side x difficulty` (e.g. 10 x 2 x 3 = 60). Fits Game Center (100), PGS (70), Steam (10,000). With many more battles, use Game Center sets or move difficulty into a filter field on a custom backend.
- **Daily/weekly:** Game Center recurring boards, PGS automatic daily/weekly/all-time, UGS reset schedules **[unverified]**, Steam none built in (make a new board per week or use a custom backend). A "Daily Battle" with a fixed battle and seed is natural for the deterministic sim; Stage 1.
- **Friends vs global:** Game Center, Steam (Reads = Friends) and PGS (social view) give friends for free; a custom backend has no friends graph, skip it.
- **Score:** one integer, higher is better, tiebreak fewer turns.
- **Anti-cheat ladder:**
  1. MVP: accept client-submitted scores; set min/max limits where supported (PGS). Accept some cheating.
  2. Stage 1: submit `seed + orders + claimed score`; store as **pending**, show only once verified.
  3. Verify by re-running the same C# sim: (a) UGS Cloud Code C# modules sharing the sim assembly **[unverified]**; (b) a headless .NET job on the owner's PC or GitHub Actions (public repo) polling pending rows **[unverified]** minutes suffice; (c) a Cloudflare Worker cannot: 10 ms CPU on free, and the sim is C#.
  4. Cheap pre-check: reject scores outside plausible bounds or impossible replay lengths.
  5. Steam: switch to Trusted writes only once a verifier exists.
- **Name moderation:** 3-16 chars, bundled blocklist on client and server, report button, hide-player on the backend (PGS `Players.hide`), published contact address. Game Center aliases are Apple's **[unverified]** how much Apple moderates.
- **Data model (custom backend):**
  ```
  users(id, displayName, createdAt, hiddenAt?)
  scores(id, userId, boardKey "battle|side|difficulty", score, seed, orders, version, status pending|verified|rejected, ts)
  reports(id, scoreId|userId, reason, ts)
  ```
  Board query: best verified score per user for `boardKey`, order by score desc, tiebreak ts.

## 5. Recommendation

### Stage 0: no server (matches the design plan)
- Local boards plus Game Center on iOS (Apple.GameKit) and Steam leaderboards/achievements on Windows (Steamworks.NET). Put both behind an `IScoreService` so Stage 1 slots in.
- Effort about 5-7 days (Game Center 2-3, Steam 2-3, shared interface and local board 1).
- Cost: nothing usage-based. Fixed fees: Apple Developer Program (already needed), Steam $100 per app, Google $25 only if Android ships **[unverified]**.
- Main risk: Apple's Unity plug-in is untagged with reported UI problems (test on a device early), and client-submitted scores are cheatable.
- Skip Google Play Games unless Android ships.

### Stage 1: optional cross-platform backend
- **Recommended: Unity Gaming Services** (Authentication anonymous + linking, Leaderboards, Cloud Code for replay verification). Effort 4-6 days plus 2-3 for the verifier.
- Why: one Unity SDK on iOS/Windows/Android, free Authentication, a C# server runtime where the sim can be reused.
- **Main risk:** Leaderboards is "free for a limited time" with no published end date or price.
- **Exact point it could start costing money:** (1) when Unity ends the Leaderboards promotion; (2) when a month exceeds Cloud Code 1M invocations / 20 compute hours / 1 GiB egress, or Cloud Save 5 GiB / 1M writes / 1M reads, **if** a payment method is attached (whether overage is blocked without one is **[unverified]**). If one replay costs about 0.5-2 s of compute **[estimate]**, 20 hours is roughly 36,000-144,000 replays a month.
- **Runner-up if the owner wants a guarantee of never being billed: Cloudflare Workers + D1.** The free plan stops rather than bills; the only way to pay is to upgrade ($5/month). Costs about 3-5 extra days, and the verifier runs off-platform.
- Avoid: PlayFab (1,000-player Development Mode cap), Firebase (Windows SDK not for shipping; functions need a card), Supabase (projects pause after a week idle), Nakama (needs a paid host), Appwrite (no verified Unity SDK).

### What the owner should decide
1. Is Stage 0 platform-only enough for launch, or must the board be cross-platform at launch?
2. Will a payment method ever be attached to a backend account? That is the line between "cannot bill" and "could bill".
3. Will Android ship? If not, drop PGS and Google sign-in (which also avoids Guideline 4.8).
4. Guest + platform links only, or any email login? Recommendation: no email.
5. How much cheating is acceptable at launch, and who handles reports (a contact address must be published)?
6. Accept the Unity Leaderboards promotion risk, or pay the extra days for Cloudflare?

### Not verified
Supabase free-plan behaviour past quota and restore window; Appwrite numeric free limits; Firebase Spark behaviour at quota; UGS payment-method requirement and Leaderboards post-promotion price; UGS Game Center/PGS providers and Cloud Code C# module reuse; Facepunch.Steamworks; Apple/Google/Steam fixed fees other than Steam Direct; Apple's current age-rating scheme; Google's account-deletion rule; COPPA/GDPR legal points.
