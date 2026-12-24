# Waiting on the owner

The one list of decisions and tasks only the owner can do. Updated 2026-12-24. Tick items off or tell the App dev session and it will update this file.

## 0. Decisions made (2026-12-05)
- **Name: Tactia** (approved). Owner-side still to do: run the USPTO and EUIPO searches (classes 9 and 41; links in `docs/marketing/naming-round3.md`), check Google Play and social handles, buy a domain (`.com` is registered; `.game` looked free), and rename the app in App Store Connect when ready (the bundle id `com.refought.game` stays).
- **Eras and money:** Ancient era is FREE; later eras (Medieval/Ottoman, Early Modern, Napoleonic) are in-app purchases, each with occasional tasters/promotions. Start with what exists and add eras and battles as we go.
- **Engine Phase A (Mohács first)** approved: profile model, no new orders. Ancient battles must stay bit-identical (live leaderboard).
- **Fact-check process** approved: skill in `.claude/skills/battle-fact-check`, ledgers in `docs/battles/ledgers/`.
- **Icon:** E (before/after hex) unless something clearly better is found; design lead has authority.
- **Generals (v2 design in `docs/design/generals.md`):** build the mechanics first, monetization later. Roster is era-neutral (16 commanders, ancient to modern, including Genghis Khan and Atatürk). Each has a small capped **era bonus** (stronger in a battle of their own era), so paid and free generals can rank together. The AI side may field a general (chosen deterministically; only when the player picks one). App is free to download; eras and generals are sold in-game with tasters (one free trial battle per paid general, a "general of the week", bundles). **Family Sharing on non-consumables.** Apple first, Android also ships. Unity IAP: stay on 4.15.1 for the first release (it ships Google Play Billing 8.3.0, accepted until Aug 2027), spike 5.x later.
- **History is history:** outcomes are not changed to avoid offence; wording stays factual and hedged where sources disagree. (Legal note, not legal advice: lawsuits over depicting events centuries old are very unlikely; the realistic risks are App Store/Steam content rules and regional store or age-rating issues, plus any real-person or trademark use. Have the privacy policy and age-rating answers reviewed before launch.)

## 0.1 Decisions made (2026-12-07), generals
- **Napoleon and Kutuzov are added** to the roster (era-neutral, same capped era bonus as the others, balanced with the existing sweep so they are not pay-to-win). Austerlitz and Waterloo offer them (Napoleon leads the French side in both; the player can pick either general in any battle).
- **Board classes confirmed:** Classic and Commanders.
- **The free three stay Hannibal, Suleiman, Wellington**, but who is free is now a data file (`Assets/Game/Resources/Generals/offers.json`), with an optional weekly "general of the week" rule. Swapping or rotating is a one-line data change with tests; how-to in `generals.md` 3.4.
- **Roster of 16 approved.** Adding a general is data only, with validators that catch mistakes; how-to in `generals.md` 3.5. Five of the 16 are written.
- **"Era complete" bundle** designed (generals.md 6.5), no store code and no prices. The selling rule stays undecided (below).
- **Family Sharing on** for Apple non-consumables; see the Google note below.

## 0b. Decisions made (2026-12-07)
- **Vienna 1683:** all five proposal defaults accepted (scale 70,000 v about 61,000 units; playable Ottoman side with three ways to limit defeat; one neutral sentence naming both killings; earlier charge allowed, hussar bonus only on an engaged target; ten 90-minute turns, 04:00 to 19:00). Recorded as DECIDED in `docs/battles/ledgers/vienna-1683.md`.
- **Constantinople 1453 (PR #65, awaiting decisions):** ledger `docs/battles/ledgers/constantinople-1453.md`; owner decisions listed in the PR (era tag `medieval`, 1.4:1 scale and the -40 Giustiniani event, `holdsPosition` in the balance proxies, defenders' gun breaching walls, Kerkoporta variant, sensitivity and Turkey/Greece store check, online boards not created).
- **Scaled-for-play numbers:** the owner will decide after playing; no change to battle JSON numbers until then.
- **Napoleon and Kutuzov** were added by another session; the generals files are not to be edited from the fact-check work.
- **Fact sign-off:** assumed OK for now ("assume what we have is enough"). Sources will be supplied by the owner later; the Army Press (CSI) Cannae PDF is still missing, so the CSI column in `cannae.md` stays "pending CSI".
- Round-2 fact check done for all ledgers; per-battle status, open rows and proposed changes (none applied) are in `docs/battles/ledgers/SUMMARY.md`.

## 0.2 Open decisions blocking work (2026-12-10)
1. **Constantinople (merged, PR #65):** (a) era tag `medieval` (current) or `earlymodern`; (b) accept the 1.4:1 scale and the fixed -40 Giustiniani event; (c) `holdsPosition` only for computer-commanded sides, or as now also for proxies and auto-orders; (d) only besiegers' guns breach walls (now any gun hit counts); (e) Kerkoporta as an optional variant; (f) sensitivity framing, Turkey and Greece store-region check.
2. **Generals:** selling rule (A: no general before a battle of their era exists; B: any time; recommendation: Era complete bundle under A); prices and bundle contents; whether Kutuzov is named as the Russian general at Austerlitz (two data lines); Napoleon's era dates rest on Wikipedia only (row 9 unverified); abilities for Napoleon and Kutuzov were changed from the approved table because the originals broke the balance gate (see PR #62); Google Play will not share in-app purchases through Family Library.
3. **Vienna balance** sits at the band edges and every general loses 7 to 11 points on side 0; retune or accept.
4. **Fact-check findings (SUMMARY.md):** Leuctra unit totals versus the sources (Plutarch's 10,000 hoplites), Thermopylae "at dawn", Marathon thin-centre wording and 7,000 versus 9,000, Cannae's hills (Polybius says flat). Say which to apply to the battle files.
5. **Art:** replace the four AI briefing images and `title.jpg` with code-made art? The Medieval era card is really the pack's card (no battle has era `medieval` besides Constantinople).
6. **Video hooks** read once for tone ("Let them attack. Then strike.").
7. **Scaled-for-play note** stays on; decide after playing Waterloo, Austerlitz and Vienna.
8. **Fact-check tool (now a separate project, `C:\projects\factcheck`; see docs/FACTCHECK.md):** it is no longer part of this repo.

## 0.3 Owner tasks right now (2026-12-23)
**Test and react (most important first)**
- [ ] **Play unit turn on the newest TestFlight build** (run from 2026-12-23, after PR #107). Every battle now opens in unit turn (Heroes style: one formation acts, you see the result, then the next). Play Vienna first, then one ancient battle (Cannae has the most formations: try "Auto the rest"). Tell the App dev session what feels wrong: pacing, the order bar, Wait and Defend, difficulty. Balance is inside the gate by simulation only; several cells have 1 to 3 points of margin (see `docs/design/balance-unit-turn.md`).
- [ ] **Install the newest APK** (CI run of PR #107, artifact `android-apk`, kept 14 days) on the Android phone if it is connected, and tell the App dev session how it goes.
- [ ] **Review period dress in the era unit pictures** (medieval, Napoleonic, early modern incl. the Ottoman and European variants, skirmishers, bombard, culverin). `docs/design/ai-art-log.md` marks dress as NOT historically reviewed. Say which pictures to redo.

**Decisions only you can make**
- [ ] **Leaderboards for unit turn.** Unit turn is now the default, but its scores are not posted anywhere (Classic boards are not shared with it). Options: per-mode boards (up to 18 more boards, `ugs` files and the picker), or ship unit turn without boards at first. Recommendation: no boards until you are happy with the balance.
- [ ] **Keep the Classic switch?** Classic is still behind the briefing switch (and still carries the 576 golden runs). Keep it, or remove it later to halve the test surface.
- [ ] **Waterloo ledger:** log the seven sentences that have no ledger row (fact-check `find-claims` result), and whether to have the fact-check agent convert the 37 UNCHECKED rows to a checkable Quote format. See `docs/battles/ledgers/waterloo.md`.
- [ ] **Kutuzov:** keep him without a home battle, or have the fact-check agent look for a Russian-side 1812 source (only hostile Segur found so far; Clausewitz 1843 translation not found free).
- [ ] **Zama and Carrhae (built 2026-12-24, on main, balanced inside the gate in Classic and unit turn).** Create the four leaderboards `zama_s0`, `zama_s1`, `carrhae_s0`, `carrhae_s1` (files in `ugs/leaderboards/`, deploy with the `ugs` CLI; the `_cmd` boards only when the generals UI ships). Decisions flagged in the ledgers (`docs/battles/ledgers/zama.md`, `carrhae.md`): Zama sides are about even (Appian has Rome outnumbered), elephants start at morale 90, Rome's scripted cavalry charges were removed for balance; Carrhae's Parthian army is about equal to Rome's (no source gives Parthian numbers; the sourced ratio lost every game). Both ledgers were reviewed only by the agent that wrote them: a different-model reviewer should repeat the adversarial pass before the rows are relied on. Not done: briefing art, store screenshots and promo for the two battles, generals for Carrhae. New unit: war elephants (rules in `Combat.cs`, art by the design lead).
- [ ] **Next battles:** Agincourt, Hastings, Hattin (medieval), Panipat, Breitenfeld, Borodino, Gaugamela (needs chariots), per `docs/design/battle-candidates.md`. Say which to research next; sources must be checked in the corpus first (the fact-check agent adds them).
- [ ] **Register the fact-check MCP server** if you want it available to every session (your call; the sessions use the CLI today): add to the project `.mcp.json` `{"mcpServers":{"factcheck":{"command":"python","args":["C:\\projects\\factcheck\\fc.py","mcp"],"env":{"FACTCHECK_CORPUS":"C:\\Users\\bahaf\\.refought\\corpus"}}}}`.

**Still open from before**
- Save the Army Press Cannae PDF to `docs/sources/cannae-csi.pdf`.
- Sources for the battles, when you find them (the fact-check project ingests public-domain ones; copyrighted books stay private and local).
- Check the Unity dashboard: delete the stray board `cannae_s1cannae_s1`; all IDs in `ugs/leaderboards/` should be listed.
- Everything in sections 1 to 3 below that is still unticked (name and domain, privacy policy, App Store Connect, tester group, generals prices, Family Sharing confirmation, Cloudflare token rotation, and the rest).
- **Before launch, remind the owner about:** score cheating shortcuts (replay verifier is not run by a server), account-deletion leaderboard rows, and the Atatürk and Turkish storefront review.

## 1. Do these soon (they block or test finished work)
- [x] **Create the missing leaderboards** in the Unity dashboard (Leaderboards): sort descending, update type keep best. Only `cannae_s0` exists. Needed: `cannae_s1`, `thermopylae_s0`, `thermopylae_s1`, `marathon_s0`, `marathon_s1`, `leuctra_s0`, `leuctra_s1`. Ready-made files are in `ugs/leaderboards/` (deploy with the `ugs` CLI and a Unity service account, or create by hand). Until then those scores wait on the device and are retried. **Done 2026-12-10: all 18 boards created with ugs.**
- [x] **Create the Commanders leaderboards** (generals; same settings: sort descending, update type keep best). Ten boards, ready-made files in `ugs/leaderboards/*_cmd.lb`: `cannae_s0_cmd`, `cannae_s1_cmd`, `thermopylae_s0_cmd`, `thermopylae_s1_cmd`, `marathon_s0_cmd`, `marathon_s1_cmd`, `leuctra_s0_cmd`, `leuctra_s1_cmd`, `mohacs_s0_cmd`, `mohacs_s1_cmd`. Not needed until the generals UI ships; until then nothing is submitted to them. (Classic Mohács boards `mohacs_s0`/`mohacs_s1` are also not created yet.) **Done 2026-12-10: all 18 boards created with ugs.**
- [ ] **Play the latest TestFlight build** on the iPhone 14 Pro Max and report: landscape edges and notch, panels over hexes, ordering troops with the summary open, the new order flow, battle select, the account screen, save and resume, tutorial. Send what you see to the App dev session; it relays to the design lead.
- [x] ~~**Try Sign in with Apple on the device**~~ (works since the entitlement fix, 2026-12-02) (account screen). The Apple provider (Unity) and the capability (Apple portal) are already set. Confirm it links, and what happens if the Apple account is already used elsewhere.
- [ ] **Fact sign-off** on scenario numbers (every battle file lists them in its sources): Cannae (Roman army scaled to ~84% for balance, now about 1.3:1 instead of ~1.6:1), Thermopylae, Marathon, Leuctra. Research notes are in `docs/battles/`.

- [ ] **Rotate the Cloudflare API token** that was pasted in chat for the AI art route (Cloudflare dashboard > My Profile > API Tokens). It is stored only in `~/.refought` on this PC, not in the repo. After rotating, tell the design lead if more art is needed.
- [x] **Read Cloudflare Workers AI terms for commercial use of generated images** (owner confirmed Cloudflare's terms; model card Apache 2.0, checked 2026-12-13). Still to do: disclose AI-generated art on Steam and disclose AI-generated art on Steam. The five images and prompts are logged in `docs/design/ai-art-log.md`.

## 2. App Store and legal (owner-side)
- [ ] **Publish a privacy policy** at a public URL. Draft with checklist: `docs/legal/privacy-policy-draft.md` (fill the brackets, get a review).
- [ ] **App Store Connect > App Privacy**: declare User ID, Gameplay content (scores), Name (display name); all linked to the user, for app functionality, not tracking.
- [ ] **Unity DSA notice** for apps using Authentication: https://docs.unity.com/en-us/authentication/dsa-notifications (not built yet).
- [ ] **Trademark searches** (USPTO, EUIPO) and **buy the domain** for Refought (research: `docs/marketing/naming.md`).
- [ ] **TestFlight internal tester group** (so builds reach your phone without manual steps).
- [ ] **Published contact address** for support and reports (needed by the privacy policy and moderation).

## 3. Decisions
- [x] **Era scope (decided in chat 2026-12-04: not ancient-only).** Battles planned: Constantinople 1453, Mohács 1526, Vienna 1683, Austerlitz 1805, Waterloo 1815. This needs new unit types and terrain (musketeers, artillery, walls, squares): plan in `docs/design/era-engine-extensions.md` (being written). Approve the plan and the era packs before engine work starts. **Decided 2026-12-07:** done: Constantinople, Mohács, Vienna, Austerlitz and Waterloo are all built.
- [ ] **Pick a NEW NAME (era-neutral).** Round 2 (`docs/marketing/naming-round2.md`) was ancient-leaning; round 3 is being written (`naming-round3.md`). Then pick an **app icon** from `docs/design/icon-concepts*` (era-neutral set coming). Run the USPTO/EUIPO searches for the finalists.
- [ ] **Generals, still open** (`docs/design/generals.md` section 9; items 1-2 and the Napoleon and Kutuzov part were decided on 2026-12-07, see section 0.1 below): (a) **prices and bundles** (no prices are set anywhere); (b) **fact sign-off** on the general claims (section 4; Napoleon and Kutuzov now have a ledger, `docs/battles/ledgers/generals-napoleon-kutuzov.md`, the other three free generals and the 11 not yet written have none that is source-checked); (c) **Atatürk and Turkish storefront review** (Turkey has a law protecting his memory; also age-rating answers); (d) **the selling rule is UNDECIDED**: sell a general only once a battle of their era exists (Option A), or any time (Option B). Both are written up in `generals.md` 6.5; the recommendation is the **"Era complete" bundle** (an era's battle pack plus its generals as one product) under Option A.
- [ ] **Kutuzov's home battle.** His command at Austerlitz is disputed (nominal commander-in-chief, the Tsar and Weyrother held control), so he is offered to the player in every battle but is **not** named as the Russian general in `austerlitz.json`. If you want him named after reading the ledger, it is two lines of data (see the ledger's sign-off sheet).
- [ ] **Family Sharing is irreversible on Apple.** Apple does not let you turn it off once it is on for an in-app purchase. You decided ON for non-consumables, so double-check each product when you create it. **Google Play: your decision to switch it on cannot be carried out as stated.** Google's own Family Library help page (read 2026-12-08) says family members cannot share in-app purchases or apps downloaded at no charge; Tactia is a free download with in-app items, so every Android family member buys separately. Please confirm you accept this (making the app a paid download is the only way around it and is not recommended).
- [ ] **Saved Commanders battles from an older TestFlight build.** Adding Napoleon and Kutuzov changes which general the AI picks in some battles (the roster is part of that choice). The roster is still revision 1 because nothing with generals has shipped to the store. If a TestFlight tester has a half-finished battle with a general, it will not resume: the app discards it with its usual "that saved battle could not be resumed" notice. Classic battles are unaffected. Tell me if any build with generals went to outside testers, and I will bump the revision instead.
- [ ] **When store work starts:** accept the Paid Applications Agreement and enter banking and tax details; create the IAP products (ids in `generals.md` section 6.1) in App Store Connect and, for Android, in Play Console; Sandbox testers; update App Privacy ("Purchases"). Later: create the new `_cmd` leaderboards (two per battle side).
- [x] **New unit type for chariots/elephants?** Gaugamela and Zama need it. It is a non-MVP feature, so it needs your approval. **Decided 2026-12-07:** any new unit types are fine.
- [x] **Does Android ship?** It builds in CI but you cannot test it. If not, Google sign-in and Play Games stay out. **Decided 2026-12-07:** yes, Android ships; the owner now has a used Android phone (tell the App dev session when it is connected for install steps).
- [x] **Unity Leaderboards is "free for a limited time"** with no published end date. Accept the risk, or move to Cloudflare Workers + D1 (hard stops on the free plan, 3-5 extra days). No billing is attached today. **Decided 2026-12-07:** accepted. Boards still have to be created (section 1); an AI session cannot do it without the owner's Unity login.
- [x] **Cheating and moderation:** scores are accepted from the device. A replay verifier exists (`ReplayVerifier`) but no server runs it. How much cheating is acceptable at launch, and who handles reports? **Decided 2026-12-07:** some shortcuts are fine; not close to launch. **Remind the owner again before launch.**
- [ ] **Account deletion leaves leaderboard rows** (Unity removes the login only). Build a cleanup (needs Cloud Code or the admin API, which may add cost), or promise removal on request in the policy. **Decided 2026-12-07:** remove the rows so everyone below moves up. Needs Cloud Code or the admin API; cost check first, not built yet.
- [x] **Art:** the current look is painted board-game, code-drawn plus free assets. Any paid or AI-generated art needs your approval (policy: `docs/design/`). The AI image route hit "prepaid credits depleted" (HTTP 402). **Decided 2026-12-07:** the AI session is in charge; art is made as code-drawn SVG/procedural, zero cost. PRs #60, #63 merged; replacing the four AI briefing images and title.jpg is still open (see 0.2).
- [ ] **Steam model, prices, rank names** (open items from the plan doc).
- [x] **Videos:** OBS did not install (admin prompt was cancelled). Not needed now; the in-game recorder replaced it. Say if you want OBS anyway. **Decided 2026-12-07:** per-battle promo videos wanted, horizontal 16:9 and vertical 9:16 (tooling merged in PR #64, only Cannae rendered).

## 4. Where things are
- Plan doc: https://claude.ai/artifact/EosYdfernKBohZfytyL4jR
- Online setup and known gaps: `docs/features/online-setup.md`
- Online options research: `docs/features/online-features.md`
- Video options and tools: `docs/marketing/video-options.md`, `tools/video/`
- Design docs: `docs/design/`
