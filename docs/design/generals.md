# Refought: Generals (design proposal)

Status: proposal, 2026-12-04. Nothing is built. Every number here is a **starting value for a balance sweep**, not a tuned value. Owner decisions are listed in section 9. Points marked **[unverified]** come from memory, not from a page checked today.

Read before this: `Core/Sim/Combat.cs`, `Morale.cs`, `TurnResolver.cs`, `Session/BattleSession.cs`, `SaveData.cs`, `Online/ReplayVerifier.cs`, `OnlineModels.cs`, `docs/features/online-features.md`, `docs/design/daily-battle.md`.

## 1. Concept and player fantasy

Before a battle the player picks who commands their side. "Refight Cannae as Hannibal" is the game's pitch already. A general makes that literal: "Refight Cannae with Scipio on the Roman side" becomes a second reason to replay.

- A general is a **style, not a stat stick**. Each has one **passive**, active all battle, and one **once-per-battle ability** that the player fires on a turn of their choice. Examples of the passive: Hannibal's flanks bite harder, Leonidas's line does not break, Fabius's men slip away.
- Every general can lead **any side in any battle**: Hannibal commanding Rome at Cannae is a valid "what if". In his **home** battle and side he gets a small extra (section 2.4), so the historical match-up feels best.
- **"No general" (Classic)** stays the default and the only competitive mode (section 4). Generals are a way to play, not a way to rank.
- In v1 only the player's side has a general. The AI side keeps its existing per-battle tuning (`aiDamagePercent`, scripts). A mirrored "enemy general" is a later option (section 9).

## 2. Bonus catalogue (engine hooks)

### 2.1 What the engine can and cannot do

The engine facts that shape this catalogue:
- **There is no order budget.** Every formation already gets one order each turn (`BattleSession.TryIssueOrder`, `TurnResolver.Resolve`). So "an extra order per turn" means nothing here, and it is not in the catalogue. Letting one formation act twice would break the initiative queue, so it is rejected too. The honest substitute is **"Seize the initiative"**: `InitiativeOrder` already picks the leading side by turn parity (`lead = Turn % 2 == 1 ? 0 : 1`), and the ability overrides that for one turn. It is a one-line, deterministic hook.
- **`Formation.Stats` returns shared static `UnitStats` objects** (`UnitRules.Inf` and the others). A general must **never** change them, or the bonus leaks to the enemy and into later battles. All bonuses are read from a per-side `ModifierSet` held on `BattleState` (section 6).
- **No range bonuses.** Going from range 2 to range 3 changes `CanStrike`, `Tactics.IsRanged` and AI targeting. It is far too strong and too wide-reaching.
- **No frontage bonuses.** Only the Roman legions at Cannae (8,400 men) exceed `Combat.Frontage` (5,000), so a frontage bonus would do nothing in three of the four battles.
- **No extra random draws.** Abilities must not call `Rng`. A replay's random stream must not depend on whether an ability fired, beyond the combat that would happen anyway.
- **Mono-type sides.** At Marathon, side 0 is 7 heavy infantry, and Persia has infantry and ranged only. At Thermopylae, side 0 is 6 heavy and 2 infantry, and Persia is 5 infantry and 1 ranged. A heavy-infantry bonus is therefore a whole-army bonus for Athens and worth nothing to Persia. Each general must pass the sweep in every cell (2.5), not only at home.

### 2.2 Hooks: current value, proposed general range

All values are integers. "Pct step" means one more `v = v * p / 100` inside `Combat.ComputeLosses` at a fixed position (section 6.3). "Yours" means formations on the general's side.

| # | Hook (code location) | Current value | General modifier | Passive range allowed |
|---|---|---|---|---|
| H1 | Damage dealt by your type T (new Pct step in `ComputeLosses`) | 100 | `dealtPct[T]` | 100-108 for one type, 100-104 for all types |
| H2 | Damage taken by your type T (new Pct step) | 100 | `takenPct[T]` | 92-100 for one type, 96-100 for all types |
| H3 | Flank / rear multiplier on your attacks (`PositionPercent`) | 150 / 200 | `flankAdd`, `rearAdd` | +0-15 / +0-20 |
| H4 | Flank / rear morale hit you inflict (`Resolve`) | 8 / 15 | `flankHitAdd`, `rearHitAdd` | +0-3 / +0-4 |
| H5 | Flank multiplier on attacks against you | 150 | `flankTakenAdd` | -10-0 |
| H6 | Charge bonus of your type T (`a.ChargeBonus`) | Inf 20, Heavy 10, Cav 60 | `chargeAdd[T]` (percentage points; the spear rule still zeroes it) | +0-15 |
| H7 | Move points of your type T (`Pathfinder.Reachable` budget) | Inf 4, Heavy 3, Cav 8, Ranged 4 | `moveAdd[T]` | abilities only, +1 to +3 for one turn |
| H8 | Starting morale of your type T (in the `BattleState` constructor) | per unit, from the battle file | `startMoraleAdd[T]` raises **both** `Morale` and `StartMorale` (cap 100), so it also raises the rally/recovery cap | +0-6 (all types), +0-8 (one type) |
| H9 | Rally gain (`Morale.Rally`) | +15 (routing: +20, floor 25) | `rallyAdd` | +0-5 |
| H10 | Out-of-contact recovery (`MoralePhase` step 3) | +5 | `recoveryAdd` | +0-3 |
| H11 | Rout spread you receive (`Morale.SpreadPanic`) | 10 | `routSpreadCut` | 0-4 |
| H12 | Encirclement morale you suffer / inflict (`MoralePhase` step 1) | 10 | `encircledCut` / `encircleAdd` | 0-4 / 0-5 |
| H13 | Morale gained when you break a foe (`Resolve`) | +5 | `breakMoraleAdd` | +0-3 |
| H14 | Hold defence / hold attack (`Combat`) | 125 / 75 | `holdDefAdd` / `holdAtkAdd` | **0-5 / 0-5, avoid** (turtle and counter risk) |
| H15 | Cut-down of your routing formations (`CutDown`) | 100 / 150 per mille | `cutDownPct` (applies to the permille) | 70-100 |
| H16 | Cut-down your cavalry inflicts on routers (`CutDown`, the cavalry-adjacent case) | 100 per mille | `cavCutDownPct` | 100-130 |
| H17 | Withdraw steps (`Execute` Withdraw) | Cav 2, others 1 | `withdrawAdd` | abilities only, +1 |
| H18 | Initiative lead (`InitiativeOrder`) | alternates by turn | `seizeInitiative` | abilities only, one turn |
| H19 | Ignore zone of control on a move (`Pathfinder.Reachable(ignoreZoc)`, already exists) | false | `ignoreZoc` | abilities only, one formation, one turn |
| H20 | Morale floor (new, checked in `Morale.Update`) | none | `moraleFloor` = 21 (just above `RoutThreshold` 20) | abilities only, one formation, 2 turns max |
| H21 | Enemy order override (new, at the start of `Resolve`) | none | target enemy's order replaced by `Hold` | abilities only, one formation |
| H22 | Face the enemy (new, at the start of `Resolve`) | none | your formations in contact turn to face their strongest adjacent enemy (ties: the battle-file unit order) | abilities only |
| H23 | Instant morale | none | +N to a scope, cap `StartMorale` + 10 and 100 | abilities only, +10 to +20 |
| H24 | Shaken strike penalty (`ComputeLosses`, `if Shaken: Pct 75`) | 75 | `ignoreShakenPenalty` | abilities only, one formation |
| H25 | First-turn bonus (`dealtPct` only while `Turn == 1`, or a turn-1 morale event through `BeginTurnEvents`) | none | `firstTurnDealtPct`, `firstTurnMorale` | 100-110 / +0-5 (no roster general uses it yet; a candidate for future generals) |

The "passive range" column applies to passives. **Abilities** last one or two turns and have their own caps, which the validator checks separately:
- dealt or taken: ±25%;
- flankAdd / rearAdd: +40;
- holdDefAdd: +25;
- moveAdd: +3;
- instant morale: +20.

Abilities never use `holdAtkAdd`.

How abilities work: every ability is a **scope** (one formation, all of one type, or all formations within R hexes of a chosen formation), a **duration** (this turn, or this turn and next), a **ModifierSet** from the table, and optionally one **instant effect** (H20-H23). It takes effect at the start of the turn's resolution, "before anyone moves", like holding. That keeps the code to one mechanism with four special cases.

### 2.3 Power budget (a guide for designers, to be replaced by sweep data)

The only sensitivity measured so far: at Cannae, the greedy proxy's win rate moved from 14% to 70% as the AI side's `aiDamagePercent` went from 110 to 135. That is roughly **2 or more win-rate points per 1% of whole-army damage**. Cadet mode (dealt 115, taken 85) is the ceiling: no general may come near it.

Rough cost per item. One "point" means about 2-3 win-rate points.

| Item | Points |
|---|---|
| +1% damage dealt, all types | 1 |
| -1% damage taken, all types | 1 |
| +1% damage dealt or -1% taken, one type | 0.5 (or 1 where that type is most of the army) |
| +10 flank / +10 rear | 1.5 / 1 |
| +2 start morale (all) | 1 |
| +5 rally, +3 recovery, -3 rout spread, cut-down 70% | about 1 each |
| Hold defence or attack +5 | 2 (it breaks the turtle and counter targets first) |

- Passive budget: **free 3-4 points, paid 5-6 points**.
- Home extra (2.4): about 2 points.
- An ability is worth roughly one turn of a 15-25% local edge. Keep every ability to one formation, or to one turn for many formations.

### 2.4 Home battle

When the general's `home` list contains this battle and side, all your formations get **+3 start morale** (H8, on top of the passive, still capped at 100). It is small and uniform, so it is easy to explain ("his men know him") and to sweep. Morale is already high in some battles (Sacred Band 98, Theban column 90), so in those battles the cap blunts the bonus. That is acceptable.

### 2.5 Balance gate (each general must pass before it ships)

Run `BalanceRunner --general <id>` with an ability-use policy (section 6.6) over 4 battles x 2 sides x 4 styles (turtle, counter, greedy, scripted), 200 runs each:
1. **Absolute targets still hold:** turtle ≤ 15%, counter ≤ 35% (the bounds `Program.cs` uses). If a cell already fails with no general (for example, Thermopylae is close on several), the general may not make it worse by more than 3 points.
2. **Delta against no general:** greedy and scripted win rate rise by **≤ 8 points away from home, ≤ 12 points at home**. No general may lower any cell by more than 5 points (no trap picks).
3. Free and paid generals sit in the same band. Paid generals get more **feel** (bigger, more visible abilities), not a larger delta.

Cost: 12 generals x 8 sides x 4 styles x 200 runs is 76,800 battles. That is minutes on the PC. Make it a non-blocking CI report, like today's proxy matrix.

## 3. Roster (12 generals: 3 free, 9 paid)

Abbreviations: Inf, Heavy, Cav, Ranged. "Home" uses battle id and side (`s0`/`s1`). All are ancient historical figures who are long dead, so there is no publicity-rights issue in practice **[unverified legal point; standard for historical games]**. Art must not copy film or TV likenesses (for example *300*-style Leonidas or Xerxes). Depictions of Persians must avoid the *300* caricature.

| General | Price | Home | Passive (sweep start values) | Ability (once per battle) |
|---|---|---|---|---|
| **Leonidas** | free | thermopylae s0 | *Spartan discipline*: Heavy takenPct 96; routSpreadCut 3 | *Stand at the pass*: one formation gets moraleFloor 21 for this turn and next (it cannot rout from morale, but can still be destroyed) |
| **Miltiades** | free | marathon s0 | *Strong wings*: chargeAdd +10 for Inf and Heavy | *At the run*: all Inf and Heavy get moveAdd +1 and chargeAdd +10 this turn |
| **Aemilius Paullus** | free | cannae s1 | *Consular legions*: startMoraleAdd +2; rallyAdd +5 | *Close the ranks*: this turn your holding formations get holdDefAdd +20 (125 to 145) |
| **Hannibal** | paid (flagship) | cannae s0 | *Envelopment*: flankAdd +10, rearAdd +10, flankHitAdd +2 | *The jaws close*: this turn your flank and rear attacks deal +20%, and encirclements you cause cost 15 morale (encircleAdd +5) |
| **Hasdrubal** (Cannae cavalry) | paid | cannae s0 | *Heavy horse*: Cav dealtPct 106; cavCutDownPct 130 | *Round the rear*: one Cav formation gets moveAdd +3 and ignoreZoc this turn |
| **Scipio Africanus** | paid | cannae s1 | *Flexible maniples*: flankTakenAdd -10 (150 to 140 against you); Inf takenPct 97 | *Reform the line*: H22 face the enemy, plus withdrawAdd +1 this turn |
| **Fabius Maximus** | paid | none of the four (Rome generally) | *The Delayer*: recoveryAdd +3; cutDownPct 70 | *Refuse battle*: this turn your withdrawing formations get withdrawAdd +1 and ignoreZoc |
| **Epaminondas** | paid | leuctra s0 | *Oblique order*: Heavy dealtPct 105; Heavy startMoraleAdd +3 | *Fifty shields deep*: one Heavy formation deals +25% this turn and gains +10 morale (H23) |
| **Pelopidas** | paid | leuctra s0 | *Sacred Band*: breakMoraleAdd +3; routSpreadCut 3 | *Charge of the Band*: one formation deals +20% this turn and ignores the Shaken strike penalty (H24) |
| **Themistocles** | paid | none on land | *Marines and archers*: Ranged dealtPct 106; Ranged takenPct 95 | *Ruse*: one enemy formation within 3 hexes of any of yours is confused this turn. Its order is dropped and it only strikes what is in its front arc (H21). Holding was declared before the ruse, so it does **not** get the 125 hold defence |
| **Cyrus the Great** | paid | thermopylae s1, marathon s1 (as "Persia") | *King of kings*: startMoraleAdd +3; Inf dealtPct 103 | *Seize the initiative*: your side leads every initiative class this turn (H18) |
| **Brasidas** | paid | leuctra s1 | *Spartiate*: Heavy takenPct 96; encircledCut 3 | *Bold sally*: one formation gets moveAdd +2 and deals +15% this turn |

Why these are the free three: one Greek defender, one Greek attacker, and one general for the Roman side of the free battle (Cannae). That covers both sides of the battle every new player meets, plus the most famous name (Leonidas) for marketing. The flagship (Hannibal) is paid.

Risks to watch in the sweep:
- Miltiades and Leonidas are whole-army bonuses at Marathon and Thermopylae (2.1).
- Ruse against the scripted AI may cancel a key historical move. That could be a large swing at Cannae, where removing one scripted order once moved greedy-Carthage from 94% to 9%.
- Close the ranks touches hold defence (turtle risk).

### 3.1 History claims that need owner fact sign-off

These are game abstractions, not claims of history. Each line still needs a check before release text is written:
1. **Hannibal's** envelopment at Cannae: Polybius and Livy. This is well attested.
2. **Hasdrubal** commanding the Carthaginian left-wing (Spanish and Celtic) cavalry at Cannae: Polybius. Livy's account differs on who commanded the wings.
3. **Scipio at Cannae** as a military tribune who survived: Livy, a single later source. His fame comes from Zama (202 BC), which is not in the game. "Home: Cannae Rome" is a stretch. Flag it in game text, or give him no home battle until Zama exists.
4. **Aemilius Paullus** as the cautious consul who died at Cannae. The tradition may be biased in his favour: Polybius was close to his descendants **[well known; still to cite]**.
5. **Fabius** was not at Cannae (he was dictator in 217 BC). He has no home battle among the four.
6. **Leonidas**: the Thermopylae research notes already cover this. The "300" figure and the allied contingents need care.
7. **Miltiades** and the running charge at Marathon (Herodotus, about 8 stades). Herodotus names Callimachus as polemarch, and the command arrangement is debated.
8. **Epaminondas**, the 50-deep column and the oblique order at Leuctra (Xenophon, Diodorus, Plutarch). "Oblique order" is a later term.
9. **Pelopidas** leading the Sacred Band at Leuctra (Plutarch).
10. **Themistocles** commanded at sea (Artemisium, Salamis), not in any of the four land battles. Plutarch says he fought at Marathon as a tribal general; that is late and uncertain.
11. **Cyrus** died in about 530 BC, before both Persian battles. His home applies to the Persian side, not to his presence. Label it "Persian tradition" in game.
12. **Brasidas** died in 422 BC, 50 years before Leuctra. His home applies to the Spartan side, not to his presence.

A cleaner historical alternative for one paid slot is Callimachus (Marathon polemarch) instead of Themistocles. Owner's call (Q8).

## 4. Fairness: leaderboards and scoring

Constraints from the code:
- `ReplayVerifier` proves a replay is **rule-legal**. It cannot prove the player **owns** a paid general. That needs receipt or entitlement checks on a server, and no server runs today. Scores are client-submitted (`online-setup.md`).
- Real scores are already on `cannae_s0`, made with no general.
- Board count limits: Game Center allows 100 boards and Play Games Services 70. The owner has created only `cannae_s0` so far, so every extra board is manual work for the owner.

Options:

| Option | Pay-to-win? | Verifiable today? | Boards (4 battles) | Comment |
|---|---|---|---|---|
| A. **Classic boards only**: generals are unranked (device board and personal bests) | No | Yes: the verifier requires `general == null` | 8 (exist or are planned) | Simplest. Generals are pure fun content. |
| B. Classic + one **"Commanders" board** per battle and side, open to any general | Yes, on that board | Rule-legal only; ownership not provable | 16 | Clearly labelled "open, includes purchased generals". Cheating there only costs revenue. |
| C. Ranked = free generals only | No | Yes (the verifier checks the free list) | 8 or 16 | Paid generals feel "second class"; free generals become mandatory meta picks. |
| D. One board per general class or per general | No | Yes | 16-104 | Exceeds Game Center limits per general; empty boards. |
| E. Score normalization (subtract a general's measured edge) | Partly | Yes | 8 | Weak: bonuses change win rate nonlinearly per battle and style. A fixed offset is wrong somewhere; the scores feel arbitrary. |

**Recommendation: A now, B later if players ask.**
- Today's `battle_sN` boards become the **Classic** boards unchanged. No migration is needed, and every existing score stays valid.
- Daily-challenge boards are Classic too.
- The result screen shows "with Hannibal" and the verdict against history as usual, saved to the device board under the general's own key, but nothing is submitted online.
- If B is added later, its board ids are `battle_sN_cmd`, and the Commanders board can never feed a ranking or reward.
- **Career rank** (`Scoring/CareerRank.cs`, local only; it sums best scores per battle and side): recommend **only Classic results count**. Otherwise a purchase buys progression. General games keep a separate personal best per general.
- Naming clash: "General" is also one of the placeholder rank names (Captain ... General ... Marshal). Rename that rank (for example "Strategos") when the owner settles rank names.

What must be recorded so scores stay verifiable:
- `SaveData` v2 stores `general` (id or null), `generalsRev` (the data revision used) and `ability` (`{turn, unit}` or null) (section 6.4).
- `ScoreSubmission` gets `GeneralId`, and `GameVersion` goes from 1 to 2.
- `ReplayVerifier.Verify` loads the general from the table for that `generalsRev`. It rejects unknown ids, a second ability use, an illegal ability target or an ability after the battle ended.
- `ReplayVerifier.Matches` adds a board-class check: a Classic board requires `general == null`; `_cmd` requires a known id.
- **Never change a shipped general's numbers in place.** Add a new revision, and keep old revisions in the data file so old replays still verify.

## 5. Monetization

### 5.1 What is sold
The battles already carry packs (`index.json`: cannae `free`, the other three `ancient`), so generals are a second product line beside battle packs.

| Product | Type | Proposed tier (owner decides) |
|---|---|---|
| Single paid general (9 of them) | Non-consumable | Tier around 1.99 USD; Hannibal could be 2.99 |
| **"Generals of Antiquity" bundle** (all 9 paid, plus future generals of the same era) | Non-consumable | Tier around 7.99-9.99 USD |
| Optional later: era packs (Punic: Hannibal, Hasdrubal, Scipio, Fabius; Greek: Epaminondas, Pelopidas, Themistocles, Brasidas; Persia: Cyrus) | Non-consumable | Around 3.99-4.99 USD each |

- The bundle name avoids "Ancient", which is already the battle pack.
- The store has no automatic "complete the bundle" discount for buyers who already own singles **[unverified for current App Store features]**. At launch, show "you own 3 of 9" and keep the bundle price fair.
- **No consumables, no currency, no random rewards.** That removes loot-box odds disclosure (App Store 3.1.1) and the consumable ledger problems.

### 5.2 Free to try
- **Paid rental for one battle (consumable).** Rejected: it is pay-per-attempt, a consumable cannot be restored, the device must keep a ledger, and it feels nickel-and-dime.
- **Recommended: one free trial battle per paid general**, played from the general card. It is unranked anyway (option A). It is stored locally as `trialUsed[id]`, and reinstalling resets it, which is acceptable. It is gameplay, not an IAP, so no product is needed **[confirm with App Review notes; low risk]**.
- **Optional: "General of the week"**: one paid general free for everyone for 7 days, picked by `hash(week)` like the daily seed. It costs no server.

### 5.3 Store rules
- **Apple 3.1.1:** unlocking digital content inside the app must use in-app purchase. A **Restore Purchases** button is required for non-consumables (Settings and the general picker). Loot-box odds rules do not apply (nothing is random).
- **3.1.2** covers auto-renewing subscriptions. It does not apply unless a subscription is added; none is proposed.
- US rules on linking to outside payment have changed since 2025 and are in flux **[unverified]**. Do not link out.
- **Family Sharing** can be enabled per non-consumable (owner choice, Q6).
- IAP metadata (name, description, review screenshot) must match what the player gets.
- **App Privacy:** add "Purchases" if purchase history is linked to the Unity player ID.
- **Paid Applications Agreement** (banking and tax) must be active in App Store Connect before any IAP works, even in a free app.
- **Steam:** Unity IAP does **not** support Steam. Use **DLC**: one DLC per general and one bundle DLC (or ship all generals in a "Deluxe" edition if the Steam game is paid up front). Check ownership with Steamworks `BIsDlcInstalled` through Steamworks.NET, which is not yet in the project (recommended in `online-features.md`). Steam's own microtransaction API needs a server Web API, so avoid it. Creating DLC has no Steam Direct fee **[unverified]**.
- **Google Play** (only if Android ships): managed products through Unity IAP, and restore is automatic.
- **Windows builds outside Steam** (CI artifacts and dev builds): all generals unlocked behind a dev flag. Never ship that flag in store builds.

### 5.4 Unity IAP 4.15.1 compared with the alternatives
- **4.15.1** is in `Packages/manifest.json` and in `Library/PackageCache`. It exposes `ConfigurationBuilder`, `IDetailedStoreListener`, `IAppleExtensions.RestoreTransactions` and `CrossPlatformValidator` (checked in the package source). It has no StoreKit 2 code, so it uses Apple's original StoreKit, which Apple has marked deprecated but which still works **[unverified timeline]**.
- **Unity IAP 5.x** adds StoreKit 2 and a new API **[unverified]**. Upgrading before launch is worth a spike (1 day). Build against an `IEntitlements` interface so the swap is local.
- **RevenueCat:** server receipts and cross-platform entitlements, free up to a revenue threshold, then a percentage **[unverified]**. Not needed while generals are unranked. Revisit if option B or cross-device entitlement sync matters.
- **Receipt checking:** device-side `CrossPlatformValidator` (Apple root certificate plus the Google key, obfuscated) is enough. Under option A, piracy loses revenue but does not damage the rankings.
- **Cross-device:** Apple restore brings purchases to a new iPhone. Purchases do not cross platforms (iOS to Steam), and that is normal.

### 5.5 Owner setup checklist (owner only)
1. Agree to the Paid Applications Agreement, and enter banking and tax details in App Store Connect.
2. Create the IAP products with ids `com.refought.game.general.<id>` and `com.refought.game.bundle.antiquity`, a price, a localized name and description, and a review screenshot. Submit them with the app version.
3. Create Sandbox tester accounts, and test on TestFlight.
4. Decide Family Sharing, and update the App Privacy answers.
5. Steam: create the DLC app ids and their store pages (when Steam ships).
6. Google Play Console in-app products (only if Android ships).

## 6. Core API design

### 6.1 Types (namespace `BattleGame.Core.Generals`)
```
sealed class ModifierSet          // all ints; Identity has every percent at 100 and every add at 0
  int[4] DealtPct, TakenPct, ChargeAdd, MoveAdd, StartMoraleAdd   // indexed by (int)UnitType
  int FlankAdd, RearAdd, FlankHitAdd, RearHitAdd, FlankTakenAdd, FirstTurnDealtPct, FirstTurnMorale
  bool IgnoreShakenPenalty
  int RallyAdd, RecoveryAdd, RoutSpreadCut, EncircledCut, EncircleAdd, BreakMoraleAdd
  int HoldDefAdd, HoldAtkAdd, CutDownPct, CavCutDownPct, WithdrawAdd
  bool SeizeInitiative, IgnoreZoc
  static ModifierSet Combine(ModifierSet a, ModifierSet b)  // percents multiply with integer truncation in a fixed order; adds add
sealed class GeneralAbility { string Id, Name; AbilityScope Scope; int Radius; UnitType? TypeFilter;
  int Turns; ModifierSet Mods; AbilityInstant Instant; int InstantValue; string AiUse; }
enum AbilityScope { Formation, AllOfType, Radius, Army, EnemyFormation }
enum AbilityInstant { None, MoraleFloor, OverrideEnemyOrder, FaceEnemy, Morale }
sealed class General { string Id, Name, Era, Blurb; bool Free; string ProductId;
  List<(string battle,int side)> Home; ModifierSet Passive; GeneralAbility Ability; }
sealed class GeneralCatalog { int Rev; Dictionary<int, List<General>> ByRev; General Find(string id, int rev); }
static class GeneralLoader    // MiniJson; integers only (a float fails); unknown key fails
static class GeneralValidator // section 6.5
```
`BattleState` gets `ModifierSet[] Mods = {Identity, Identity}`, `string GeneralId`, `int GeneralSide`, `bool AbilityUsed`, `ActiveAbility` (the scope, its remaining turns and the formations it covers). The scope is resolved to concrete unit ids when the ability fires, so a "radius" scope does not change as units move.

### 6.2 Where modifiers apply (exact sites)
- `BattleState` constructor: H8, applied once after the units are created, only on the general's side.
- `Combat.ComputeLosses`: H1/H2 as two Pct steps placed **after the Shaken/Routing steps and before `extraPercent`** (dealt by `mods[striker.Side]`, then taken by `mods[target.Side]`). Also H3/H5 inside the position percent and H6 in `bonus` before the spear rule. H14 is in the hold lines. H24 skips the Shaken step. H25 adds a dealt step gated on `s.Turn == 1`, and its morale part runs in `BeginTurnEvents`.
- `Combat.Resolve`: H4 and H13.
- `Morale.Rally`: H9. `Morale.SpreadPanic`: H11. `Morale.Update`: H20, a floor applied before the rout check and only while that ability is active.
- `TurnResolver`:
  - Start of `Resolve`, after holding is declared: fire a pending ability (H21-H23 instants).
  - `InitiativeOrder`: H18. `MoralePhase`: H10, H12, H15, H16.
  - `Execute`, the Withdraw branch: H17.
  - End of `Resolve`: count down the ability's turns.
- `Pathfinder.Reachable`: budget `+ mods.MoveAdd[type]` (H7) and H19. The AI uses the same path, so its estimates include the player's bonuses.

### 6.3 Determinism
- Integers only. One fixed Pct order, documented in code.
- An identity step (`v*100/100`) is exact, so **with no general every existing replay and fingerprint is bit-identical**. That is test G1.
- Abilities draw no random numbers.
- `Fingerprint()` appends `GeneralId`, `AbilityUsed` and the active ability's remaining turns **only when `GeneralId != null`**. Without a general it is unchanged, which is what G1 depends on.

### 6.4 Save format (SaveData version 2)
```
"version": 2, "general": "hannibal" | null, "generalsRev": 1, "ability": { "turn": 4, "unit": "c_cav1" } | null
```
- `CurrentVersion = 2`. `FromJson` accepts 1 and 2; a version-1 save reads as `general = null`.
- `ToSave` writes version 2. When `general` is null, it may still write version 1 so that older builds can read it. Recommendation: write 2 always, since the app updates as a whole.
- `BattleSession.Start(def, side, difficulty, seed, General general = null)`.
- `TryUseAbility(string targetId, out string error)` checks that the phase is Command, the ability is not used yet, the target is legal for the scope, and there is no second use. The ability is stored as pending, like an order, and `ClearAbility()` undoes it. `EndTurn` logs it with the turn. `FromSave` and `ReplayVerifier` replay it strictly.
- Cadet difficulty: generals are allowed. Cadet games never go online anyway.

### 6.5 Validation rules
- **GeneralValidator:**
  - Ids are unique, lowercase, `[a-z_]+`.
  - Every passive value is inside the section 2.2 passive range column, and every ability value is inside the ability caps listed under that table.
  - The 2.3 point budget is **not** checked in code. It is a designer guide only, because per-type costs depend on each battle's army mix. The 2.5 sweep gate is the one enforcement.
  - An ability needs a scope, `Turns` of 1 or 2, and a known `AiUse`.
  - Each `home` battle id exists in `BattleCatalog`, and each side is 0 or 1.
  - Exactly 3 generals have `Free` set. Every paid general has a `ProductId`.
  - Revisions only append (a test compares against a checked-in frozen copy of each shipped revision).
- **BattleValidator** is unchanged. No battle file references generals. Generals reference battles, so the general test suite cross-checks against the catalog.

### 6.6 BalanceRunner
- `--general <id|all|none>` and `--ability <auto|never|turn:N>`.
- `auto` follows the general's `aiUse` hint:
  - `firstContact`: the first turn any of your formations is adjacent to an enemy. The target is your strongest formation in contact, or the nearest enemy for an EnemyFormation scope.
  - `lowestMorale`: your active formation with the lowest morale.
  - `turn:N`.
- `--general all` prints the section 2.5 gate table with deltas against `none` and flags failures. CI runs it, non-blocking, like today's matrix.

### 6.7 Data file `Assets/Game/Resources/Generals/generals.json`
```
{ "rev": 1, "generals": [ { "id": "hannibal", "name": "Hannibal Barca", "free": false,
  "product": "com.refought.game.general.hannibal", "home": [["cannae", 0]],
  "passive": { "flankAdd": 10, "rearAdd": 10, "flankHitAdd": 2 },
  "ability": { "id": "jaws", "scope": "army", "turns": 1, "aiUse": "firstContact",
               "mods": { "flankAdd": 30, "rearAdd": 40, "encircleAdd": 5 } } } ] }
```
In the ability's `mods`, `flankAdd` 30 on 160 (the passive's 150 + 10) is about 1.2 times, and `rearAdd` 40 on 210 is about 1.2 times, which matches "+20%". Old revisions live in `Generals/generals_rev<N>.json`.

### 6.8 Tests (edit mode and `dotnet test`)
G1: no general gives the same fingerprints for every existing test replay and seed set. G2: the identity ModifierSet leaves `ComputeLosses` unchanged over a brute-force grid. G3: each hook changes only the general's side (an enemy formation of the same type is unchanged). G4: the shared `UnitRules` stats are unchanged after a battle with a general. G5: a save v2 round trip; a v1 save loads with general null. G6: FromSave of a game with a general and an ability gives the same fingerprint. G7: the verifier rejects a double ability use, an unknown general, an unknown revision, an illegal target, and a general on a Classic board. G8: the validator rejects out-of-range values, an over-budget passive, a bad home battle, and an edited shipped revision. G9: each instant (floor, override, face, morale) has a unit test on a hand-built small map. G10: home detection, and that the +3 respects the 100 cap. G11: the loader rejects floats and unknown keys. G12: the BalanceRunner gate runs for one general (smoke test).

## 7. UI notes (for the design lead)
- **Choose your general card:** after side selection in the briefing flow (ux-revamp 1.5), before deployment.
  - Layout: a horizontal row of portrait cards, with "No general (Classic, ranked)" first and selected by default.
  - Each card shows the name, era, a passive line and an ability line, both in plain words with numbers (for example "Flank attacks +10%").
  - A home star with "Home battle: +3 morale".
  - Locked cards show a lock badge and the price from the store (localized, never hard-coded), plus **Try free (1 battle)** if the trial is unused, and **Buy**.
  - **Restore purchases** sits at the bottom of the picker and in Settings.
- **Ranked badge:** "Ranked" shows only with No general. Picking a general shows "Unranked: personal best only" (option A).
- **Ability button in battle:** in the HUD next to End Turn. It shows the general's portrait and the ability name.
  - Tap: target highlighting by scope (a formation, an enemy within 3, a type).
  - Confirm: the ability is "ready this turn", with Undo before End Turn.
  - After use it is greyed with a "Used turn 4" label.
  - The turn summary gets a line such as "Hannibal: The jaws close".
- **Result screen:** "with Hannibal", the verdict against the real commander as usual, and the personal best per general.
- **Battle select:** a small portrait of the last-used general. No nagging: no store pop-ups during or after a battle except a single "Try free" mention on defeat (owner's call).
- **Accessibility:** ability effects stated in text, not only by colour (see `accessibility.md`).

## 8. Implementation plan

| Phase | Work | Effort | Safe before prices? |
|---|---|---|---|
| 1 | ModifierSet + every hook with identity defaults; G1-G4 | 2-3 days | Yes |
| 2 | generals.json, loader, validator, catalog; G8, G10, G11 | 1-2 days | Yes |
| 3 | Abilities, `TryUseAbility`, SaveData v2, verifier and board class, `ScoreSubmission.GeneralId`; G5-G7, G9 | 2-3 days | Yes |
| 4 | BalanceRunner flags and gate; first tuning sweep, which revises the section 3 numbers | 2-4 days | Yes |
| 5 | UI: picker, ability button, badges, result line (design lead) | 3-5 days | Yes, with prices shown as "-" until store data exists |
| 6 | `IEntitlements` interface + Unity IAP 4.15.1 implementation, restore, local trial flags; spike on IAP 5.x | 3-4 days | Code yes; store products need prices (they can change later) |
| 7 | App Store Connect products, sandbox tests on TestFlight (owner + dev) | 1-2 days dev + owner time | No |
| 8 | Steam DLC through Steamworks.NET (when Steam ships) | 1-2 days | No |

Total dev effort: roughly 15-25 days. Phases 1-5 deliver free generals end to end with no store work, so they can ship first: three free generals, unranked, with the paid ones shown as "coming soon" or simply hidden.

## 9. Open questions for the owner (decisive first)

1. **Fairness model:** accept option A (only no-general games are ranked; generals are unranked)? This decides the verifier, board and UI work.
2. **Business model:** is Refought free to download with paid battle packs and generals, or paid up front (especially on Steam)? Selling power in a paid game reads worse, and it changes whether Steam gets DLC or a Deluxe edition.
3. **Roster and free three:** approve the 12 names and Leonidas, Miltiades and Paullus as free. Swap Themistocles for Callimachus (better fit, less famous)? Give Scipio no home battle until Zama exists?
4. **Prices:** single general tier, Hannibal at a higher tier or not, the bundle tier, and whether era packs exist.
5. **Trial:** one free trial battle per paid general (recommended)? "General of the week" rotation too?
6. **Family Sharing** on the non-consumables (yes or no)?
7. **Fact sign-off** for the 12 history claims in 3.1, alongside the pending battle sign-offs.
8. **AI generals:** should the AI side ever field its historical commander? This is not in v1, and it would need a re-tune of each battle's `aiDamagePercent`.
9. **Unity IAP:** stay on 4.15.1 for the first release, or upgrade to 5.x (StoreKit 2) first?
10. **Android:** does it ship? If not, skip Google Play products.
