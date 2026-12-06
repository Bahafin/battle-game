# Tactia: Generals (design proposal, v2)

Status: proposal v2, 2026-12-05. Nothing is built. Supersedes v1 (git `046aa45`, which was ancient-focused, had 12 generals and made general games unranked). Every number is a **starting value for a balance sweep**, not a tuned value.

**Tags.** Historical claims use the tags of `.claude/skills/battle-fact-check/SKILL.md`: [ATTESTED], [DEBATED], [INFERENCE], [UNVERIFIED]; game mechanics and numbers are [SCENARIO]. **Nothing about a person's life in this file was read from a source today**: it is from memory, so it is tagged [UNVERIFIED] until a ledger exists in `docs/battles/ledgers/` (section 4). Facts about stores and packages were read today and are cited.

Read with: `Core/Sim/Combat.cs`, `Morale.cs`, `TurnResolver.cs`, `Rules/UnitType.cs` (profiles), `Session/BattleSession.cs`, `SaveData.cs`, `Online/*`, `docs/design/era-engine-extensions.md`, `era-packs-ui.md`, `generals-ui.md`.

## 0. Owner decisions this version implements (2026-12-05)
1. Roster is era-neutral: 16 commanders from ancient to modern, including Genghis Khan and Mustafa Kemal Atatürk. Three are free, from three different eras.
2. Each general has an **era bonus**: stronger in a battle of their own era. Small and capped, so paid and free generals can rank together.
3. The AI side may also field a general, chosen deterministically (section 3.3).
4. Free download; eras and generals are sold in the app, with many tasters: one free trial battle per paid general, a "general of the week", bundles. Family Sharing on non-consumables. Apple first; Android ships too.
5. Unity IAP recommendation: section 6.2.
6. Mechanics first, monetization later: build steps 1-7 (section 8) need no store.

## 1. Concept (unchanged from v1)
Before a battle the player may pick a commander. A general is a style, not a stat stick: one **passive** (all battle), one **once-per-battle ability**, plus two small situational bonuses (era, home). Any general can lead either side in any battle. **Classic (no general) stays the default and keeps today's boards bit-identical.**

## 2. Bonus system

### 2.1 What the engine now offers
The engine has grown since v1 (`UnitProfile` with traits). Bonuses therefore need a **scope**, not just the four `UnitType` classes. Profiles today (`Core/Rules/UnitType.cs`): infantry, heavy, cavalry, ranged (the four ancient classes); musketeers (class Infantry, `Firearm`), pike_shot (class Heavy), artillery (class Ranged, `Guns`), horse_archers (class Cavalry, `CanChargeFromRange`).

`ModifierSet` scopes: `Infantry, Heavy, Cavalry, Ranged` (by `Class`) plus trait scopes `Firearm` and `Guns`. A formation gets every scope it matches, and matching percent steps multiply (musketeers match Infantry and Firearm). The validator checks the **worst-case profile** against the caps below.

Rules carried over from v1 [SCENARIO]:
- Never mutate shared `UnitStats` or `UnitProfile` objects; all bonuses live in per-side `ModifierSet`s on `BattleState`.
- No range bonuses, no frontage bonuses, no extra orders, no extra `Rng` draws. Abilities draw no random numbers.
- Integers only; an identity step (`v*100/100`) is exact.

### 2.2 Hook list
The v1 hook table (H1-H25, in git history) still applies. Short form: **H1/H2** dealt/taken percent per scope; **H3/H5** flank and rear multipliers (150/200 today); **H4/H13** flank/rear morale hit, break morale; **H6** charge bonus; **H7** move points (abilities only); **H8** start morale; **H9/H10** rally, recovery; **H11/H12** rout spread, encirclement morale; **H15/H16** cut-down of routers; **H17-H24** ability-only effects (withdraw, initiative, ignore ZoC, morale floor, enemy order override, face enemy, instant morale, ignore Shaken penalty). Hold bonuses (H14) stay banned for passives.

Optional for gunpowder, **phase 2** after the base system: `closingVolleyAdd`, `gunMoraleHitAdd` (+0-1), `squareTakenCut`.

Placement in `Combat.ComputeLosses` (checked against the code today): the dealt step for the striker's scopes, then the taken step for the target's scopes, **after** the `Routing` x150 step and **before** `extraPercent`. `aiDamagePercent` stays where it is, after Cadet and before the random roll. `EstimateExchange` calls `ComputeLosses`, so the AI's estimates include general bonuses automatically.

### 2.3 Uniform power budget (fixes v1's pay-to-win slope)
v1 gave free generals 3-4 points and paid ones 5-6. **v2: every general has exactly the same budget**, free or paid. Paid generals differ in *feel*, never in size. One "point" is about 2-3 win-rate points for a human-proxy player [SCENARIO, from v1's measurement that Cannae's greedy proxy moved from 14% to 70% while `aiDamagePercent` moved from 110 to 135].

| Source | Budget |
|---|---|
| Passive | **3 points**, every general |
| **Era bonus** (battle era equals the general's era) | **2 points**: +2 start morale and +1% dealt, all scopes |
| Home bonus (battle and side match) | **1 point**: +2 start morale (v1 was +3) |
| Ability | one formation or one turn: a 15-25% local edge for 1-2 turns; v1 ability caps |

**Total cap on passive + era + home**, checked by `GeneralValidator` on the `Combine`d set, per scope: dealt ≤ 108 and taken ≥ 92 (one scope); dealt ≤ 104 and taken ≥ 96 (all scopes); start morale add ≤ +8; flank add ≤ +20; rear add ≤ +20; rally ≤ +8; recovery ≤ +5. A full in-era stack at home is 6 points; the gate below, not the cap, is what really binds. Cadet (115/85) stays far above.

**Era bonus details.** `era` is a field on each battle (section 5), separate from the sold `pack`. Values: `ancient` (to 500), `medieval` (500-1500), `earlymodern` (1500-1789), `napoleonic` (1789-1830), `modern` (1830 on). The first four are the boundaries of `era-packs-ui.md`; `modern` is new and no battle uses it yet. A general's era is the era of the campaigns they are known for [INFERENCE, section 4]. The bonus applies when `general.era == battle.era`; an adjacent era gets nothing (simple, sweepable). **Era and home stack, inside the total cap.** The era bonus of modern generals is inert until a modern battle exists.

### 2.4 Balance gate (each general, before it ships)
`BalanceRunner --general <id>` over every battle x side x 4 proxy styles (turtle, counter, greedy, scripted), 200 runs each, the AI side using its section 3.3 general:
1. Turtle ≤ 15% and counter ≤ 35% (the bounds `Program.cs` uses); if a cell already fails without a general, the general may not worsen it by more than 3 points.
2. Greedy and scripted win rate against the Classic run: **at most +8 points away from home and era; at most +12 with both**; no cell more than 5 points *worse* (no trap picks).
3. **Free and paid generals sit in the same band.** This is what makes shared boards fair.
4. For each (player general, AI general) pair, the player's win-rate delta against Classic stays inside -8/+12. `aiDamagePercentWithGeneral` (3.3) is the tuning lever.

Cost: 16 generals x about 10 battle-sides x 4 styles x 200 runs is about 130,000 battles, minutes on the PC. Make it a non-blocking CI report.

## 3. Roster, free three, AI generals

### 3.1 Sixteen generals (4 ancient, 3 medieval, 4 early modern, 3 napoleonic, 2 modern)
"Home" means the battle file names this person as that side's commander (section 5). Passives are 3 points each; abilities are one use [SCENARIO, all numbers].

| General | Era | Price | Home (today or planned) | Passive | Ability |
|---|---|---|---|---|---|
| **Hannibal** | ancient | **free** | cannae s0 | Flank +10, rear +10, flank morale hit +1 | *The jaws close*: this turn flank and rear attacks +20%; encirclement costs 15 |
| **Alexander** | ancient | paid | none yet | Cavalry dealt 106 | *Companion charge*: one Cavalry formation, charge +25, ignores ZoC, this turn |
| **Caesar** | ancient | paid | none yet | Recovery +3, rally +5, Heavy taken 98 | *Reform the line*: formations in contact face their strongest enemy; +10 morale within 2 hexes |
| **Leonidas** | ancient | paid | thermopylae s0 | Heavy taken 96, rout spread -3 | *Hold the pass*: one formation cannot rout from morale for 2 turns |
| **Saladin** | medieval | paid | none yet | Recovery +3, Cavalry taken 96 | *Ambush*: one enemy formation within 3 hexes has its order dropped this turn |
| **Genghis Khan** | medieval | paid | none yet | Cavalry dealt 105, your cavalry cut-down of routers 115 | *Feigned flight*: one Cavalry formation +3 move, withdraw +1, ignores ZoC, this turn |
| **Mehmed II** | medieval | paid | constantinople s0 (planned) | Guns dealt 106 | *The great guns*: all Guns +25% dealt this turn |
| **Suleiman I** | earlymodern | **free** | mohacs s0 | Firearm dealt 105, break morale +1 | *Volley of the Janissaries*: one Firearm formation +25% dealt this turn |
| **Gustavus Adolphus** | earlymodern | paid | none yet | Firearm dealt 104, rally +3 | *Combined arms*: Guns and Firearm within 2 hexes of a chosen formation +15% this turn |
| **Frederick II** | earlymodern | paid | none yet | Flank +10, start morale +3 | *Oblique attack*: one formation flank +40 and +1 move this turn |
| **Jan III Sobieski** | earlymodern | paid | vienna s1 (planned) | Cavalry dealt 104, Cavalry charge +10 | *Winged hussars*: one Cavalry formation +25% dealt, charge +15 this turn |
| **Napoleon** | napoleonic | paid (flagship) | austerlitz s0, waterloo s0 (planned) | All dealt 102, recovery +3 | *Seize the initiative*: your side acts first in every class this turn |
| **Wellington** | napoleonic | **free** | waterloo s1 (planned) | All taken 98, rout spread -3 | *Reverse slope*: one formation takes -20% this turn |
| **Kutuzov** | napoleonic | paid | austerlitz s1 only after sign-off (section 4, row 7) | Recovery +3, cut-down of your routers 70, encirclement -3 | *Refuse battle*: all withdraw +1 and ignore ZoC this turn |
| **Atatürk** | modern | paid | none | Start morale +3, rally +5, rout spread -1 | *Rally the line*: formations within 2 hexes of a chosen one gain +15 morale |
| **Moltke the Elder** | modern | paid | none yet | Flank +10, Firearm dealt 103 | *Converging columns*: one formation +2 move and flank +30 this turn |

Ability names are plain descriptions of a tactic, never jokes.

**The free three, from three eras:** Hannibal (ancient; his home battle Cannae is the free battle, so a new player meets the general and the battle together), Suleiman (early modern; Mohács is the first gunpowder battle, a taster for that pack), Wellington (napoleonic; a defensive style that suits new players). Napoleon is the paid flagship. The owner may swap (Q2). This reverses v1, where Hannibal was the paid flagship.

**Selling reality.** Only some eras have battles. Today: ancient (4 battles) and early modern (Mohács). Planned: Constantinople, Vienna, Austerlitz, Waterloo. Alexander, Caesar, Saladin, Genghis Khan, Gustavus, Frederick, Moltke and Atatürk have **no battle of their own era yet**, so their era bonus does nothing today. **Recommendation: do not sell a general before a battle of their era exists** (build step 9). Show them in the shop as "coming with the <era> pack".

### 3.2 Data rules
- Ids are lowercase `[a-z_]+`. Each general has `era`, `free`, `product`, `home`, `passive`, `ability`, `aiUse`.
- Old revisions are kept (`generals_rev<N>.json`); a shipped general's numbers never change in place. A replay carries `generalsRev`.

### 3.3 The AI side may use a general

**Rule 0.** Classic means no general on either side. **The AI fields a general only if the player picked one.** Every existing leaderboard score stays valid and bit-identical.

**Choice, in order** (a pure function, no `Rng`):
1. If the battle file names a `general` for the AI's side, it exists in this `generalsRev` and it is not the player's pick: use it (for example Suleiman at Mohács s0 when the player is Hungary).
2. Otherwise build a **pool**: the whole roster, minus the player's pick, minus any general whose `home` lists this battle for the **opposite** side (so Wellington is never the French general at Waterloo).
3. Prefer generals whose `era` equals the battle's era; if none, use the whole pool.
4. Sort by id (ordinal). Pick `pool[FNV1a32(battleId + ":" + side + ":" + rev) % pool.Count]`. FNV-1a is implemented in Core. Never `string.GetHashCode`, which is randomised per process on .NET Core.

Notes:
- The choice does not depend on the seed. One battle has one AI opponent per player pick. The briefing shows it ("The Ottomans are led by Suleiman I").
- Paid generals are available to the AI; ownership does not matter for the AI.
- The AI general is stored in `SaveData` (`aiGeneral`). The verifier recomputes it and rejects a mismatch.
- The AI uses its ability through `aiUse` hints (first contact, lowest morale, a fixed turn), with no randomness, one use per battle.

**Interaction with `aiDamagePercent`.** The AI's damage today is `... Cadet ... x aiDamagePercent x random`. The AI general's dealt percent is a step *before* that, so the two **multiply**. Thermopylae already has 180, so a 105 general would make it 189. To leave the tuned Classic numbers alone:
- Add an optional per-side `aiDamagePercentWithGeneral`. If absent, `aiDamagePercent` is used.
- When the AI side has a general, `Combat` uses `aiDamagePercentWithGeneral` instead. The sweep sets it so the gate (2.4, check 4) holds. Typically it is a few points below the Classic value.
- Validator: within ±15 of `aiDamagePercent`; and the AI side's worst case (`aiDamagePercent` times the all-scope dealt after the 2.3 cap) ≤ 200.
- Cadet is applied first, as today. Cadet games never go online.

## 4. History claims (for the owner's fact sign-off)

**Method.** The skill needs a ledger row with two independent sources per claim. This session read **none** of them, so rows are tagged [UNVERIFIED] unless stated. The game never states a bonus as history: cards say "style inspired by ..." and bonuses are [SCENARIO].

**Living-memory and legal sensitivity.** History stays as is; wording stays factual. Atatürk is protected in Turkey by a law against insulting his memory (Law No. 5816, from memory [UNVERIFIED]). For him and for every figure: plain command facts only, a dignified portrait, no humorous names or lines, no joke store text, and a defeat screen that says "the battle was lost" rather than anything about the person. **Owner review item: the Turkish storefront and age-rating answers.** Genghis Khan: neutral wording about campaigns, no casualty claims on the card. No film or TV likeness (no *300*-style Leonidas), no caricature of Persians. No WWII-era figure is in the roster, on purpose.

| # | Claim the game relies on | Tag | What to check |
|---|---|---|---|
| 1 | Hannibal commanded the Carthaginian army at Cannae, 216 BC | [UNVERIFIED] | Polybius book 3, Livy book 22; the repo's Cannae sheet |
| 2 | Leonidas commanded the Greek force at Thermopylae, 480 BC | [UNVERIFIED] | Herodotus book 7. The "300" figure and the allied contingents are a known simplification [DEBATED] |
| 3 | Suleiman I commanded the Ottomans at Mohács, 1526 | [UNVERIFIED] | the Mohács ledger |
| 4 | Mehmed II led the 1453 siege of Constantinople | [UNVERIFIED] | the 1453 sheet says "in person" |
| 5 | Napoleon commanded the French at Austerlitz and Waterloo | [UNVERIFIED] | Ney led the main assault at Waterloo in practice, per the repo's sheet |
| 6 | Wellington commanded the allied army at Waterloo | [UNVERIFIED] | his despatch of 19 June 1815 is the primary source; not read |
| 7 | Kutuzov as Russian commander-in-chief at Austerlitz | [DEBATED] | the repo's sheet says the Tsar and the chief of staff held effective control; no home battle until signed off |
| 8 | Sobieski led the relief army at Vienna, 1683 | [DEBATED] | the sheet marks his overall role as nominal in places |
| 9 | Alexander, Caesar, Saladin, Genghis Khan, Gustavus Adolphus, Frederick II, Moltke the Elder and Atatürk are known for field command in their eras | [UNVERIFIED] | No battle of theirs is in the game. When one is added (candidates: Gaugamela, Alesia, Hattin, Breitenfeld, Leuthen, Königgrätz, Gallipoli, Sakarya), fact-check that battle first |
| 10 | Each general's era (table in 3.1) | [INFERENCE] | Rule: the era in which most of their well-known campaigns fall, against the boundaries 500, 1500, 1789, 1830. Suleiman 1526 is ≥ 1500 and < 1789; Napoleon's 1796-1815 is inside 1789-1830; Moltke's 1864-71 and Atatürk's 1915-22 are ≥ 1830; Mehmed II's 1453 is < 1500. Dates are from memory [UNVERIFIED] |
| 11 | Which commander led which side (home sides) | [UNVERIFIED] | each battle's ledger |

**Debated by nature:** several tactical signatures (Hannibal's envelopment as deliberate design, the Mongol feigned retreat as a standard drill, Frederick's oblique order) are historians' interpretations. Game text says "style", never "invented".

## 5. Data changes in battle files and the catalog
- `index.json` and `BattleCatalog.CatalogEntry`: add `era` next to `pack`. Mohács must read `"era": "earlymodern"`; its `pack` is `"medieval"` today, and the pack is only the sold item (`era-packs-ui.md`).
- Battle side: optional `general` (an id) and optional `aiDamagePercentWithGeneral`.
- Both are optional, so old battle files load unchanged.

## 6. Monetization

### 6.1 Products (non-consumable only)
No consumables, currencies or random rewards. That means no loot-box disclosure and a simple restore.

| Product | Starting price tier (owner decides) |
|---|---|
| One paid general (13 of them) | about 1.99 USD; Napoleon 2.99 |
| **Era generals bundle** (that era's paid generals) | about 2.99-3.99 |
| **All generals** | about 9.99, below the sum of the era bundles |
| Era battle pack (battles only, separate): ancient, medieval, earlymodern, napoleonic | owner decides |
| Optional **Era complete** (that era's battles and generals) | a small discount to the sum |

- Ids: `com.refought.game.general.<id>`, `.generals.<era>`, `.generals.all`, `.pack.<era>`. The app id `com.refought.game` stays.
- The App Store has no automatic "pay the difference" bundle for owners of singles [UNVERIFIED for current features]. At launch show "you own 3 of 9" and keep the bundle fair.
- Only generals whose era has a shipped battle are listed (3.1).

### 6.2 Unity IAP: stay on 4.15.1 for the first release, plan 5.x
Read today:
- **4.15.1 (2026-04-20) ships Google Play Billing Library 8.3.0** (the package's own `CHANGELOG.md` in `Library/PackageCache`) [ATTESTED]. Google's deprecation FAQ lists version 7 as last accepted for new apps and updates on 2026-08-31, version 8 on 2027-08-31 and version 9 on 2028-08-31 [ATTESTED by Google's FAQ; a secondary blog agrees]. So 4.15.1 satisfies Play until **August 2027**. After 2026-08-31 an older package (billing 7.x) would have been refused.
- 4.15.1 uses Apple's StoreKit 1. Unity's docs say IAP 5 moves Apple to StoreKit 2 (iOS 15 or later) and is a major rework: a new event-driven `StoreController` replaces the 4.x listener interfaces [ATTESTED, docs.unity.com upgrade page and migration guide; both Unity].
- Forum reports mention 5.0.x iOS sandbox receipt problems and that 5.0.2 does not validate StoreKit 2 JWS signatures for you [DEBATED: forum posts, not release notes].
- Unity's pages disagree on which Billing Library v5 uses (9.0.0 on one, 7.1.1 on another) [DEBATED]; read the 5.x changelog before moving.

**Recommendation:** ship the first purchases on **4.15.1** behind an `IEntitlements` interface, so only one file changes later. Reasons: it is installed, it meets Play's requirement until August 2027, it avoids rework risk while mechanics are the priority, and no consumables are used, so most StoreKit 1 pain points do not apply. **Schedule a 1-2 day spike on 5.x** well before August 2027, or sooner if Apple announces StoreKit 1 removal for the app's minimum OS (timing [UNVERIFIED]). Validate receipts on the device with `CrossPlatformValidator`. RevenueCat is not needed: with local entitlements and no server, nothing needs cross-device sync.

### 6.3 Tasters
- **Trial battle:** one free trial battle per paid general, from the general card, in any battle the player can play. Stored locally as `trialUsed[generalId]`. **Trial games are unranked** (personal best only): ownership is not checked.
- **General of the week:** one paid general is free for everybody for 7 days. `week = floor((utcDays - epochDay) / 7)`; general = `weeklyList[week % weeklyList.Count]`, an **explicit ordered list** in the data file. No server. Games with the weekly general **are ranked** on the Commanders board (every player had access). The submission carries `weekId`; the verifier checks it against the same rule. The date is reported by the client, which is acceptable because the pick only grants what the 2.3 cap already bounds.
- **Era taster:** at most one line about an era's pack when the player finishes that era's free battle; never during a battle (as `era-packs-ui.md`).
- Bundles and "you own N of M" counters (6.1).

### 6.4 Store rules and setup
- **Family Sharing is ON for the non-consumables** (owner decision). Apple's help says that once it is turned on for an in-app purchase, you **cannot turn it off** [ATTESTED, App Store Connect Help and StoreKit docs]. So set it correctly when each product is created. If it is turned on after someone bought, family members get a *restored* transaction and must use Restore. Google Play: I did not verify that in-app items are shared through Family Library; treat Android as not shared [UNVERIFIED].
- **Apple first.** A Restore Purchases button is required (Settings and the general picker). The Paid Applications Agreement (banking, tax) must be active before any product works. App Privacy: add "Purchases" if linked to the player id. **Android also ships:** managed products through Unity IAP, same ids in Play Console.
- **Steam** (later): Unity IAP does not support Steam; use DLC per general or era bundle, checked with Steamworks.NET (not in the project yet).
- **Windows dev builds:** all generals unlocked behind a dev flag that never ships in store builds.
- Owner-side setup: `docs/OWNER-TODO.md`.

## 7. Ranking and fairness (changed from v1)
`ReplayVerifier` proves a replay is rule-legal; it cannot prove the player owns a paid general. v2 accepts that. The damage is bounded by the 2.3 cap, and paid generals are no stronger than free ones by design.

**Recommendation (owner confirms, Q1): two board classes per battle side.**
- **Classic**: today's `battle_sN` boards, no general on either side, unchanged.
- **Commanders**: new boards `battle_sN_cmd`, any general, **free and paid together**, the AI general per 3.3. Never merged with Classic (different games).
- Rejected: one merged board (compares different games); per-general boards (16x boards; Game Center caps at 100 and Play Games at 70 [UNVERIFIED limits]); ranking free generals only (makes the free three mandatory).
- Board count: 2 per battle side, 40 at ten battles. The owner still creates them in the Unity dashboard (ready-made files go in `ugs/leaderboards/`).
- Unranked: trial games and Cadet. Both keep a device personal best.
- **Career rank** (local) counts Classic only, so a purchase cannot buy progression. Per-general personal bests are kept separately.
- Commanders rows show the general's name next to the player name.
- `generals-ui.md` section 4 (UNRANKED wording, no leaderboard button) is **superseded** by this section; a Commanders result is ranked. The design lead updates that file; this PR does not.
- "General" is also a placeholder rank name; rename the rank.

## 8. Exact Core changes to build generals now

New namespace `BattleGame.Core.Generals`: `ModifierSet` (all-int; scopes Infantry, Heavy, Cavalry, Ranged, Firearm, Guns; fields as v1 plus 2.2), `GeneralAbility`, `General` (with `Era`), `GeneralCatalog` (by revision), `GeneralLoader` (MiniJson, ints only, unknown key fails), `GeneralValidator`, `GeneralPicker` (FNV-1a, 3.3). Data: `Assets/Game/Resources/Generals/generals.json` and `generals_rev<N>.json`.

| File | Change |
|---|---|
| `Data/BattleDefinition.cs`, `BattleLoader.cs` | `Era` on the battle; per-side `General` and `AiDamagePercentWithGeneral` (-1 means "use `AiDamagePercent`") |
| `Data/BattleCatalog.cs` | `CatalogEntry.Era` read from `index.json` |
| `Data/BattleValidator.cs` | era is known; new per-side fields in range |
| `Sim/BattleState.cs` | `ModifierSet[2] Mods`, `GeneralId[2]`, `AbilityUsed[2]`, `ActiveAbility`; the constructor adds start morale (H8) once (passive + era + home) |
| `Sim/Combat.cs` | `ComputeLosses`: dealt then taken steps after the `Routing` x150 step and before `extraPercent` (H1/H2); `PositionPercent` adds (H3/H5); charge add before the spear rule (H6); the AI-damage line uses `AiDamagePercentWithGeneral` when the AI side has a general; `Resolve`: H4, H13 |
| `Sim/Morale.cs` | H9, H11; `Update`: floor H20 |
| `Sim/TurnResolver.cs` | fire a pending ability after holding is declared; `InitiativeOrder` H18; `MoralePhase` H10/H12/H15/H16; Withdraw H17; count down active abilities at the end |
| `Sim/Pathfinder.cs` | `Reachable`: move budget add (H7) and ignore-ZoC (H19) |
| `AI/EnemyAI.cs` | decide an ability use from `aiUse` (deterministic) |
| `Session/BattleSession.cs` | `Start(def, side, difficulty, seed, general = null)`; `TryUseAbility`, `ClearAbility`; the AI general comes from `GeneralPicker` only when the player has a general; `FromSave` replays strictly |
| `Session/SaveData.cs` | `CurrentVersion` 2; `general`, `aiGeneral`, `generalsRev`, `ability {turn, unit}`; v1 saves load with `general = null` |
| Fingerprint (`BattleState`) | append general ids and ability state **only when a general is present**, so Classic fingerprints are unchanged |
| `Online/OnlineModels.cs` | `BoardKey` gains a class (Classic/Commanders): `Id` appends `_cmd` for Commanders; `ScoreSubmission` gains `GeneralId`, `AiGeneralId`, `WeekId`; `GameVersion` goes 1 to 2 |
| `Online/LocalScoreBoard.cs` | the pending queue today rebuilds each submission with only battle, side, score, turns, seed; **write and read the new fields**, or a retry would drop the general and submit as Classic. Personal bests are keyed per board class |
| `Online/ReplayVerifier.cs` | `Verify` passes the general and `generalsRev` into `BattleSession.Start` and rejects: unknown general or revision, a second ability use, an illegal target, an ability after the end, an AI general differing from the recomputed one. `Matches` checks the board class against `save.general` (Classic needs null, Commanders needs a known id or a trial-free weekly general) |
| `Online/OnlineService.cs` | board ids for the Commanders class; `ugs/leaderboards/*_cmd.json` |
| `tools/dotnet/BalanceRunner` | `--general <id\|all\|none>`, `--ai-general <auto\|id\|none>`, `--ability <auto\|never\|turn:N>`, and the 2.4 gate table |

**Tests.** G1 Classic fingerprints and replays are bit-identical for every battle, side and seed. G2 an identity `ModifierSet` leaves `ComputeLosses` unchanged. G3 a bonus affects only its own side. G4 shared `UnitProfile` objects are unchanged after a battle. G5 save v2 round trip and v1 load. G6 `FromSave` with an ability. G7 verifier rejections. G8 validator caps and the combined cap. G9 each instant effect on a small map. G10 era, home and cap arithmetic. G11 loader strictness. G12 `GeneralPicker` gives the same result in separate processes, excludes the player's pick and opposite-side homes. G13 `aiDamagePercentWithGeneral` substitution. G14 the pending queue round trip keeps the general.

**Build order** (mechanics first; no store code before step 8):
1. `ModifierSet` and all hooks with identity defaults; G1-G4 (2-3 days).
2. Data file, loader, validator, catalog, `era` on battles and the catalog; G8, G10, G11 (1-2 days).
3. `GeneralPicker` and `aiDamagePercentWithGeneral`; G12, G13 (1 day).
4. Abilities, `TryUseAbility`, SaveData v2, `EnemyAI` ability use; G5, G6, G9 (2-3 days).
5. Online: board class, `ScoreSubmission`, `LocalScoreBoard` queue, verifier; G7, G14 (2 days).
6. BalanceRunner flags and the first sweep; revise the 3.1 numbers (2-4 days).
7. UI: picker, ability button, ranked wording, AI general line in the briefing (design lead, 3-5 days).
8. `IEntitlements` with Unity IAP 4.15.1, restore, local trial flags, weekly general (3-4 days). The only step that needs store products.
9. Battles for the unserved eras (medieval, modern, more ancient) so those generals can be sold; Steam DLC when Steam ships.

Steps 1-7 deliver the three free generals end to end with no store work.

## 9. Open questions for the owner
1. **Board classes** (section 7): Classic plus Commanders (recommended)?
2. **Free three:** Hannibal, Suleiman, Wellington (recommended), or a swap?
3. **Roster:** approve the 16, or swap any (for example Kutuzov, Moltke).
4. **Prices and bundles** (6.1), and whether "Era complete" exists.
5. **Fact sign-off** of section 4, and the **Atatürk / Turkish storefront review**.
6. **Do not sell generals before a battle of their era exists** (recommended).
7. **Unity IAP:** stay on 4.15.1 and spike 5.x before August 2027 (recommended).
8. **Play Console** products, and whether Android shares in-app items with a family.
