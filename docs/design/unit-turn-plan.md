# Unit-turn mode ("Might & Magic" style): change plan

Status: plan for the owner, 2026-12-13. Docs only, nothing built. Builds on `turn-order.md` section 5 (option b), which already costed this at 4 to 6 weeks. Code facts below were read from `TurnResolver.cs` (Resolve line 73, InitiativeOrder 151, Execute 179), `BattleSession.cs` (TryIssueOrder 125, EndTurn 195, `_turnLog` 47), `EnemyAI.cs` (DecideOne 74), `SaveData.cs` (CurrentVersion = 2).

## 1. What "this style" means here (confirm with the owner)

Heroes of Might and Magic style: **one formation acts at a time, sides interleave, you see the result before the next decision.** Concretely:

1. A round builds a queue of every active formation, sorted by initiative (today's four classes: cavalry, ranged, infantry, heavy; sides alternate inside a class).
2. When your formation's slot comes up, **you give that formation its order and it happens now** (move, attack, hold, withdraw, rally). The enemy AI does the same on its slots, against the live board.
3. **Wait** moves a formation to the end of the round. **Defend** is Hold with a defence bonus.
4. Optional later: good morale gives an extra action, bad morale can lose one.
5. The morale phase, rout moves and objectives run once at the end of each round, exactly as the morale phase runs after a turn today.
6. An **initiative bar** (portraits in act order) shows who is next. It is the same widget as `turn-order.md` Phase 1.

## 2. Decisions needed before the build

| # | Question | Recommendation |
|---|---|---|
| 1 | New mode only, or replace today's planning? | **New opt-in mode.** Today's "plan every formation, then watch" stays as **Classic**. Unit-turn is a second mode. The four ancient battles and their 576 golden runs stay Classic only. |
| 2 | Which battles get it first? | Start with **Vienna** and **Waterloo** (smaller formation counts, no ancient goldens). Cannae has dozens of formations and needs "auto the rest". |
| 3 | Leaderboards | **One board per mode** (a unit-turn score is not comparable). 18 boards exist; doubling means up to 36. Or ship unit-turn without boards at first. |
| 4 | Generals | Abilities last "1 turn". Define a turn as one **round**. Keep the same numbers, re-run the generals sweep. |
| 5 | Morale extra action | **Leave out of v1.** It is where balance breaks fastest. |
| 6 | Paid or free | Mode is free; it does not change the store plan. |

## 3. Plan, in stages (each stage is its own PR, flag off by default)

### Stage 0: show the order (3 to 4 days, no rules change)
**Update 2026-12-17:** most of this was already on main (strip, token numbers, acting highlight, tap-to-centre, manual line; `ux-revamp.md` section 10). PR 87 adds class dividers, side-by-pattern chips, a selection outline and Reduce-motion handling.
`turn-order.md` section 4.1: initiative strip, number badges, "next to act" ring. Needed by both modes, and it is the cheapest check of whether players mostly want clarity. Do this first.

### Stage 1: core rules (about 1 week)
- `BattleDefinition.TurnMode` (`"simultaneous"` default; absent in existing JSON = today's behaviour). Validator accepts only the two values.
- New `BattleState` round state: queue, position, waited set. Fingerprint appends it **only when the mode is unit-turn**, so ancient fingerprints stay identical.
- New entry points next to `Resolve` (which stays untouched): `BeginRound(state)`, `NextActor(state)`, `ResolveActivation(state, formation, order)`. They call the existing `Execute` and share the morale phase, so combat, ZoC and terrain rules are identical.
- `Wait` and `Defend` as orders. The deferral rule (a move into a hex a friend is leaving) is not needed in this mode.
- Tests: queue order equals `InitiativeOrder` for round one, wait puts a formation last, a routing formation only rallies, a full round plus morale matches the existing morale phase, ancient golden lines bit-identical.

### Stage 2: session, saves, replay (about 1 week)
- `BattleSession` gets an activation loop: `GetActor()`, `TryIssueActivation(order)`, `EndRound()`. Classic's `TryIssueOrder`/`EndTurn` untouched.
- Saves: log of (round, activation, order) instead of per-turn lists. New save **Version 3**, written only for unit-turn battles; Classic saves still write version 1 or 2.
- `ReplayVerifier` (online) must replay both modes. Add a mode field to the replay record.
- Tests: save/load round trip mid-round, replay of a unit-turn battle verifies, a Classic save still loads.

### Stage 3: AI (1 to 2 weeks including tuning)
- Use `EnemyAI.DecideOne(state, formation)` on each AI activation, against the live board.
- The AI now reacts to the player, so it plays stronger without any change. Expect to re-tune `AiDamagePercent` and difficulty tags per battle with BalanceRunner (new runner mode `--unit-turn`).
- Keep the historical script as an opening plan for the first rounds so the battle still follows its shape.

### Stage 4: UI (1.5 to 2 weeks)
- One-formation command flow: the active formation is highlighted, the player picks a target hex or order, confirm executes it immediately. Undo only inside the current activation.
- Initiative bar from Stage 0 becomes the queue view. "Auto the rest" and fast-forward controls for long rounds. A skip button for formations the player wants to hold.
- Planning-arrows screen and playback queue are not used in this mode; replay playback must still work for unit-turn battles.
- Tests: view tests for the command flow, the Unity play tests already used for the counters and breach cue.

### Stage 5: balance and content (1 week or more)
- Add BalanceRunner proxies for unit-turn play (turtle, counter, greedy) and re-run the target table (turtle at most 15%, counter at most 35%, greedy 35 to 65%) for each battle in the mode.
- Re-run the generals sweep. Decide leaderboard keys. Update the how-to-play text and store screenshots.

## 4. Schedule and cost

| Stage | Work | Gate before the next stage |
|---|---|---|
| 0 | Order strip | Owner sees it on a phone |
| 1 | Core rules | Core tests green, ancient goldens unchanged |
| 2 | Session, saves, replay | Round trip and replay tests green |
| 3 | AI and tuning | Vienna and Waterloo in the balance targets |
| 4 | UI | Owner plays one full battle |
| 5 | Balance sweep and boards | Table in `docs/design/` |

About **5 to 7 weeks** end to end, much of it AI tuning and UI. Stages 1 and 2 can run in parallel with Stage 0 in separate sessions because they touch different files; Stages 3 and 4 depend on 1 and 2.

## 5. Risks

- **Balance:** unit turns reward focus fire and kiting. The "plan the whole line like a general" identity weakens, and Classic's tuned results do not carry over.
- **Pacing:** big battles need "auto the rest", or a round takes too long on a phone.
- **Test surface doubles** (two modes). Mitigation: shared `Execute`, shared morale phase, one flag.
- **Online:** replay verification must handle both modes before any unit-turn score is posted.
- **AI strength:** unit-turn battles may feel much harder without a damage handicap; difficulty tags need a pass.

## 6. Proposed first step

Start Stage 0 now (order strip), and Stages 1 and 2 in a parallel session with the flag off. Do not touch the ancient battles or their goldens. Answer questions 1 to 3 in section 2 before Stage 3.

## 7. Status: Stages 1 and 2 built (core only, flag off by default)

Built in `Assets/Game/Core`, tested in `Assets/Game/Tests/EditMode/UnitTurnTests.cs` (fixture battle built in code; no shipped battle sets the mode). Classic and the four ancient goldens are untouched (`GoldenTests.AncientBattlesAreBitIdentical` green).

**Data.** `BattleDefinition.TurnMode`: `"simultaneous"` (default, absent in JSON) or `"unit-turn"` (`TurnModes`). `BattleValidator` rejects any other value.

**Rules (`TurnResolver`, `Resolve` untouched).** `BeginRound(state, log)`, `NextActor(state)`, `ResolveActivation(state, formation, order)` returning an `ActivationReport`, `EndRound(state)`. They reuse `Execute`, `MoralePhase` and `EndOfTurn`. Call `BeginTurn` (arrivals, scripted events) once per round first, as in Classic. Round state lives in `BattleState` (`RoundOpen`, `RoundQueue`, `RoundPos`, `Waited`, `Confused`); `Fingerprint()` appends it, plus a per-formation hold/defend flag, only in unit-turn mode.

**Orders.** `Order.Stance` (`Wait`, `Defend`) rides on a Hold order, so the `OrderType` enum, the manual and `RulesReference` are unchanged. `Order.Wait(id)` and `Order.Defend(id)` are the factories. Classic `TryIssueOrder` refuses stances.
- Queue = `InitiativeOrder` (cavalry, ranged, infantry, heavy; sides alternate; leader swaps each round; H18 still applies).
- **Wait**: the formation is appended to the end of the queue, once per round; a second Wait is a Hold. Waiters act in the order they waited.
- **Defend**: a Hold plus `Combat.DefendExtraPercent = 115` [SCENARIO], i.e. frontal damage taken is cut a further 1/1.15 on top of the hold defence (1.25). Small on purpose; tune in Stage 5.
- Hold and Defend last **until the formation next acts** (not only for the round), so an enemy acting before it meets the defence. Square is recomputed before every activation.
- A routing formation can only rally; a held-back (`LockedUntil`) formation holds; no deferral rule; no morale extra action (v1).
- The battle can only end at `EndRound` (as Classic ends only after the morale phase), not mid-round.

**Generals.** An ability fires in `BeginRound` (before the queue is built, so Seize the initiative reorders the queue) and `AbilityRules.EndTurn` runs in `EndRound`, so an ability of `"turns": N` lasts N rounds and a 1-turn ability lasts exactly one round. An enemy `dropOrder` ability marks the target (`Confused`): it holds when its slot comes. Test: `GeneralAbility_OfOneTurn_LastsExactlyOneRound`. Numbers are unchanged; the generals sweep is not re-run.

**Session (`BattleSession`).** `StartRound()`, `GetActor()` (plays the AI's activations with `EnemyAI.DecideOne` against the live board, and auto-holds held-back player formations, until the player's next slot; null = round over), `TryIssueActivation(order, out error)`, `EndRound()`, `AutoPlayRound()`, `RoundReports`, `LastActivation`, `TryReplayUnitTurn(save, out error)`. Choose the general's ability before the round starts (`TryUseAbility` is refused once it is open). In unit-turn mode `TryIssueOrder`/`EndTurn` refuse; in Classic the new methods throw.

**Saves and replay.** `SaveData.CurrentVersion = 3`, written **only** for unit-turn battles (`turnMode`, `roundsEnded`, `roundOpen`, `activations`: round, slot index, order for each *player* activation; the AI's are recomputed). Classic saves still write version 1 or 2 and load unchanged; a v3 file without `turnMode: "unit-turn"` is refused. `ReplayVerifier` checks the save's mode against the battle's and replays both modes strictly (round, slot and formation of every activation must be exactly the next one).

**Stage 4 built (UI, 2026-12-17).** The command screen is in `BattleViewUnitTurn.cs` (+ `UnitTurnUi.cs`, `UnitTurnUiTests.cs`); see `ux-revamp.md` section 22. No Core change. Exercised by an in-code demo battle (`-shot-mode unit-turn`); no shipped battle sets the mode yet. Two things the view had to respect, for anyone driving the session: `GetActor()` is not a getter (it opens the round and plays the AI), so the view stores its result; the ability can only be chosen before `StartRound`, so the screen waits at an explicit "Start round" button. Unit-turn scores are not posted to the boards.

**Still open (after Stages 1 and 2; see section 8 for what Stage 3 closed).**
- Stage 3: AI tuning. The AI uses `DecideOne` with no tuning, no historical-opening handling beyond the existing script, and no use of Wait or Defend. `AiDamagePercent` and difficulty tags are not retuned.
- BalanceRunner has no unit-turn mode (`--unit-turn`); it was not trivial, so it is left for Stage 3. `ScoreSubmission` / leaderboard boards are not keyed by mode yet (a unit-turn score must not be posted to a Classic board).
- Stage 4: built, see above (not played on a phone; the owner's "play one full battle" gate needs a shipped unit-turn battle).
- Stage 5: balance, defend value, generals sweep, pacing.
- Open design points: Wait order among several waiters (currently first-come; HoMM reverses initiative), whether the battle should be able to end mid-round, and whether Hold should keep today's hold bonus for a formation that has not yet acted in round 1.

## 8. Status: Stage 3 built (AI and balance)

Details and before/after tables: `docs/design/balance-unit-turn.md`.

- **AI.** `EnemyAI.DecideOne` picks Wait (a charging horse formation lets the foot hit the same target first; one per side per round) and Defend (a holding formation under threat on strong ground, on an objective, or outnumbered). Scripted orders are untouched, so the historical script is still the opening plan. Classic orders are unchanged (a test checks it; goldens green).
- **BalanceRunner.** `--unit-turn`, per-activation turtle/counter/greedy/scripted proxies, AI vs AI, `--sweep --unit-turn`; A/B knobs `--no-stances` and `--stances <mask>`.
- **Variants.** `vienna_unit.json` and `waterloo_unit.json` (copies with `turnMode: "unit-turn"`, scenario levers only), listed in `index.json` with `mode` and `base`. `BattleCatalog.FromJson(json, includeUnitTurn: true)` returns them; the default leaves them out so the current select screen is unchanged. Both are inside every target (turtle <=15, counter <=35, greedy 35-65, AI vs AI 35-65).
- **Boards.** Variants have no online boards (`EraCatalog.HasOnlineBoards`); `ScoreSubmission.TurnMode`, `OnlineService.Report` keeps unit-turn results on the device, `ReplayVerifier.Matches` refuses them.

**Still open.**
- Stage 4: UI (command flow, initiative bar from the session queue, auto the rest; the select screen must show the variant as a mode of its base battle via `CatalogEntry.BaseId`, ask the catalog with `includeUnitTurn: true`, and set `ScoreSubmission.TurnMode` from the definition). No Unity code beyond `EraCatalog.HasOnlineBoards` was touched in Stage 3.
- Stage 5: generals sweep for the variants (only a smoke run was done), the other battles in unit-turn mode, defend value, pacing, how-to-play text. Unit-turn leaderboards (keys, replay posting) are a design decision still to take.
- Balance is sensitive to the AI: the Waterloo French percent has a cliff (58 to 64) and Wait moves cells by 20 to 30 points; re-run the table after any change to the AI or the stance rules.
- Open design points from Stage 2 still stand: Wait order among several waiters, battle ending mid-round, Hold bonus before a formation's first activation. "Defend on a general's turn" is not modelled.

## 9. Status 2026-12-23: unit turn for every battle, default mode

All nine battles have a unit-turn variant (`<id>_unit.json`, copies of the Classic file with `"turnMode": "unit-turn"`; listed in `index.json` with `mode` and `base`). The battle view starts in unit turn (`_playUnitTurn = true` in `BattleViewUnitTurn.cs`); the Classic / Unit turn switch on the briefing still offers Classic. Added in PR #107: cannae, marathon, thermopylae, leuctra, mohacs, constantinople, austerlitz (vienna and waterloo existed). Scenario levers only (aiDamagePercent, quality, aiScript); no army, map, objective or text change; Classic files and goldens untouched. Results and fragile cells: `balance-unit-turn.md` section "All battles". Still open: owner phone test (the "play one full battle" gate), leaderboards for unit turn (none; boards are not keyed by mode), Stage 5 generals sweep, the Defend value, open design points in section 7, how-to-play text and store screenshots for the mode.
