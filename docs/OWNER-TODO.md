# Waiting on the owner

The one list of decisions and tasks only the owner can do. Updated 2026-12-05. Tick items off or tell the App dev session and it will update this file.

## 0. Decisions made (2026-12-05)
- **Name: Tactia** (approved). Owner-side still to do: run the USPTO and EUIPO searches (classes 9 and 41; links in `docs/marketing/naming-round3.md`), check Google Play and social handles, buy a domain (`.com` is registered; `.game` looked free), and rename the app in App Store Connect when ready (the bundle id `com.refought.game` stays).
- **Eras and money:** Ancient era is FREE; later eras (Medieval/Ottoman, Early Modern, Napoleonic) are in-app purchases, each with occasional tasters/promotions. Start with what exists and add eras and battles as we go.
- **Engine Phase A (Mohács first)** approved: profile model, no new orders. Ancient battles must stay bit-identical (live leaderboard).
- **Fact-check process** approved: skill in `.claude/skills/battle-fact-check`, ledgers in `docs/battles/ledgers/`.
- **Icon:** E (before/after hex) unless something clearly better is found; design lead has authority.
- **Generals (v2 design in `docs/design/generals.md`):** build the mechanics first, monetization later. Roster is era-neutral (16 commanders, ancient to modern, including Genghis Khan and Atatürk). Each has a small capped **era bonus** (stronger in a battle of their own era), so paid and free generals can rank together. The AI side may field a general (chosen deterministically; only when the player picks one). App is free to download; eras and generals are sold in-game with tasters (one free trial battle per paid general, a "general of the week", bundles). **Family Sharing on non-consumables.** Apple first, Android also ships. Unity IAP: stay on 4.15.1 for the first release (it ships Google Play Billing 8.3.0, accepted until Aug 2027), spike 5.x later.
- **History is history:** outcomes are not changed to avoid offence; wording stays factual and hedged where sources disagree. (Legal note, not legal advice: lawsuits over depicting events centuries old are very unlikely; the realistic risks are App Store/Steam content rules and regional store or age-rating issues, plus any real-person or trademark use. Have the privacy policy and age-rating answers reviewed before launch.)

## 0b. Decisions made (2026-12-07)
- **Vienna 1683:** all five proposal defaults accepted (scale 70,000 v about 61,000 units; playable Ottoman side with three ways to limit defeat; one neutral sentence naming both killings; earlier charge allowed, hussar bonus only on an engaged target; ten 90-minute turns, 04:00 to 19:00). Recorded as DECIDED in `docs/battles/ledgers/vienna-1683.md`.
- **Scaled-for-play numbers:** the owner will decide after playing; no change to battle JSON numbers until then.
- **Napoleon and Kutuzov** were added by another session; the generals files are not to be edited from the fact-check work.
- **Fact sign-off:** assumed OK for now ("assume what we have is enough"). Sources will be supplied by the owner later; the Army Press (CSI) Cannae PDF is still missing, so the CSI column in `cannae.md` stays "pending CSI".
- Round-2 fact check done for all ledgers; per-battle status, open rows and proposed changes (none applied) are in `docs/battles/ledgers/SUMMARY.md`.

## 1. Do these soon (they block or test finished work)
- [ ] **Create the missing leaderboards** in the Unity dashboard (Leaderboards): sort descending, update type keep best. Only `cannae_s0` exists. Needed: `cannae_s1`, `thermopylae_s0`, `thermopylae_s1`, `marathon_s0`, `marathon_s1`, `leuctra_s0`, `leuctra_s1`. Ready-made files are in `ugs/leaderboards/` (deploy with the `ugs` CLI and a Unity service account, or create by hand). Until then those scores wait on the device and are retried.
- [ ] **Create the Commanders leaderboards** (generals; same settings: sort descending, update type keep best). Ten boards, ready-made files in `ugs/leaderboards/*_cmd.lb`: `cannae_s0_cmd`, `cannae_s1_cmd`, `thermopylae_s0_cmd`, `thermopylae_s1_cmd`, `marathon_s0_cmd`, `marathon_s1_cmd`, `leuctra_s0_cmd`, `leuctra_s1_cmd`, `mohacs_s0_cmd`, `mohacs_s1_cmd`. Not needed until the generals UI ships; until then nothing is submitted to them. (Classic Mohács boards `mohacs_s0`/`mohacs_s1` are also not created yet.)
- [ ] **Play the latest TestFlight build** on the iPhone 14 Pro Max and report: landscape edges and notch, panels over hexes, ordering troops with the summary open, the new order flow, battle select, the account screen, save and resume, tutorial. Send what you see to the App dev session; it relays to the design lead.
- [x] ~~**Try Sign in with Apple on the device**~~ (works since the entitlement fix, 2026-12-02) (account screen). The Apple provider (Unity) and the capability (Apple portal) are already set. Confirm it links, and what happens if the Apple account is already used elsewhere.
- [ ] **Fact sign-off** on scenario numbers (every battle file lists them in its sources): Cannae (Roman army scaled to ~84% for balance, now about 1.3:1 instead of ~1.6:1), Thermopylae, Marathon, Leuctra. Research notes are in `docs/battles/`.

- [ ] **Rotate the Cloudflare API token** that was pasted in chat for the AI art route (Cloudflare dashboard > My Profile > API Tokens). It is stored only in `~/.refought` on this PC, not in the repo. After rotating, tell the design lead if more art is needed.
- [ ] **Read Cloudflare Workers AI terms for commercial use of generated images** (FLUX schnell weights are Apache 2.0; Cloudflare terms not confirmed) and disclose AI-generated art on Steam. The five images and prompts are logged in `docs/design/ai-art-log.md`.

## 2. App Store and legal (owner-side)
- [ ] **Publish a privacy policy** at a public URL. Draft with checklist: `docs/legal/privacy-policy-draft.md` (fill the brackets, get a review).
- [ ] **App Store Connect > App Privacy**: declare User ID, Gameplay content (scores), Name (display name); all linked to the user, for app functionality, not tracking.
- [ ] **Unity DSA notice** for apps using Authentication: https://docs.unity.com/en-us/authentication/dsa-notifications (not built yet).
- [ ] **Trademark searches** (USPTO, EUIPO) and **buy the domain** for Refought (research: `docs/marketing/naming.md`).
- [ ] **TestFlight internal tester group** (so builds reach your phone without manual steps).
- [ ] **Published contact address** for support and reports (needed by the privacy policy and moderation).

## 3. Decisions
- [ ] **Era scope (decided in chat 2026-12-04: not ancient-only).** Battles planned: Constantinople 1453, Mohács 1526, Vienna 1683, Austerlitz 1805, Waterloo 1815. This needs new unit types and terrain (musketeers, artillery, walls, squares): plan in `docs/design/era-engine-extensions.md` (being written). Approve the plan and the era packs before engine work starts.
- [ ] **Pick a NEW NAME (era-neutral).** Round 2 (`docs/marketing/naming-round2.md`) was ancient-leaning; round 3 is being written (`naming-round3.md`). Then pick an **app icon** from `docs/design/icon-concepts*` (era-neutral set coming). Run the USPTO/EUIPO searches for the finalists.
- [ ] **Generals, still open** (`docs/design/generals.md` section 9): (1) confirm two board classes per battle side, **Classic** (today's boards, unchanged) and **Commanders** (any general, free and paid together); (2) approve the roster of 16 and the free three (proposed: Hannibal, Suleiman, Wellington; one from each of three eras); (3) **prices and bundles**; (4) **fact sign-off** on the general claims (section 4; nothing was source-checked yet); (5) **Atatürk and Turkish storefront review** (Turkey has a law protecting his memory; also age-rating answers); (6) agree not to sell generals before a battle of their era exists (8 of the 16 have none yet).
- [ ] **Family Sharing is irreversible.** Apple does not let you turn it off once it is on for an in-app purchase. You decided ON for non-consumables, so double-check each product when you create it. On Google Play I did not verify that in-app items are shared.
- [ ] **When store work starts:** accept the Paid Applications Agreement and enter banking and tax details; create the IAP products (ids in `generals.md` section 6.1) in App Store Connect and, for Android, in Play Console; Sandbox testers; update App Privacy ("Purchases"). Later: create the new `_cmd` leaderboards (two per battle side).
- [ ] **New unit type for chariots/elephants?** Gaugamela and Zama need it. It is a non-MVP feature, so it needs your approval.
- [ ] **Does Android ship?** It builds in CI but you cannot test it. If not, Google sign-in and Play Games stay out.
- [ ] **Unity Leaderboards is "free for a limited time"** with no published end date. Accept the risk, or move to Cloudflare Workers + D1 (hard stops on the free plan, 3-5 extra days). No billing is attached today.
- [ ] **Cheating and moderation:** scores are accepted from the device. A replay verifier exists (`ReplayVerifier`) but no server runs it. How much cheating is acceptable at launch, and who handles reports?
- [ ] **Account deletion leaves leaderboard rows** (Unity removes the login only). Build a cleanup (needs Cloud Code or the admin API, which may add cost), or promise removal on request in the policy.
- [ ] **Art:** the current look is painted board-game, code-drawn plus free assets. Any paid or AI-generated art needs your approval (policy: `docs/design/`). The AI image route hit "prepaid credits depleted" (HTTP 402).
- [ ] **Steam model, prices, rank names** (open items from the plan doc).
- [ ] **Videos:** OBS did not install (admin prompt was cancelled). Not needed now; the in-game recorder replaced it. Say if you want OBS anyway.

## 4. Where things are
- Plan doc: https://claude.ai/artifact/EosYdfernKBohZfytyL4jR
- Online setup and known gaps: `docs/features/online-setup.md`
- Online options research: `docs/features/online-features.md`
- Video options and tools: `docs/marketing/video-options.md`, `tools/video/`
- Design docs: `docs/design/`
