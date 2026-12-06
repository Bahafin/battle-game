# Turn order: make it obvious, or go Heroes-style?

Status: recommendation for the owner. Docs only, no code changed. Written against `TurnResolver.cs` as on `main` (another session is changing attack-order paths in it; nothing here depends on those internals).

## 1. The recommendation in one paragraph

**Do option (a) now, and do not build option (b) yet.** Show the act order in the UI (an ordered strip plus a number badge on every formation, and a "next to act" highlight while the turn plays). That is a view-only change, touches no rules, leaves every golden test and every leaderboard score untouched, and costs about 3 to 4 days. Then watch whether players still complain. Only if they do, add a **separate, opt-in `turnMode`** for new battles (never the ancient four). Option (b) is a second game mode, not a tweak: it changes the AI, the save format and the balance of every battle that uses it.

## 2. How turns work today (from the code)

- Both sides give orders for all formations first (`BattleSession.TryIssueOrder`). The enemy AI decides at `EndTurn` without seeing the player's orders (`EnemyAI.Decide`).
- `TurnResolver.Resolve` then runs formations one at a time in `InitiativeOrder`: **class 0 cavalry, 1 ranged, 2 infantry, 3 heavy infantry** (`UnitStats.Initiative`). Inside a class the two sides alternate, and the side that leads swaps every turn (odd turns side 0 leads).
- A move into a hex a friend is about to leave is deferred until that friend has acted (up to 4 times). So the real order can differ slightly from the nominal one.
- Routing formations take their slot but only rally. Then the morale phase runs (encirclement, rout movement, recovery, objectives), then the turn counter advances.
- Important: **the order is already fixed and learnable by unit type.** It is not hidden, just not shown. The design lever the owner suggests in (a) is mostly a UI problem today, and only becomes a real strategy lever if we add a rule to influence it (section 4).
- Generals pack already has one influence lever: H18 "Seize the initiative" (your side leads every class for one turn), see `docs/design/generals.md`.

## 3. What Heroes of Might and Magic does (research)

Sources are listed at the end. Confidence is medium: wiki-level, not the original manuals.

**HoMM III.** Combat is rounds. Every creature stack acts once per round, ordered by **speed** (fastest first), alternating between sides on ties. A stack can **Wait** (act later in the round, in reverse speed order, so slowest-waiter goes first) or **Defend** (skip action for a defence bonus). **Good morale** can give a stack a second action right after its first; bad morale can make it lose its action. Each hero casts at most one spell per round. The turn queue is not shown as a bar in III; players read it from the highlighted stack.

**HoMM V.** Replaced rounds with an **initiative bar**: a timeline of portraits showing exactly who acts next and after whom. Higher-initiative creatures act more often, so speed is a real stat. Effects that slow or haste a stack move its portrait on the bar. The bar is what makes the system readable, and it is the part worth copying.

**Why it feels clear:** one unit acts, you see the result, then you decide the next action with full knowledge. The cost is that every decision is made against the live board, so there is no "plan then watch" moment.

## 4. Option (a): show the order as part of the strategy

### 4.1 Phase 1, display only (works with today's rules)
- **Order strip** across the top of the battle screen during the planning phase: small portraits left to right in exact `InitiativeOrder` sequence, tinted by side. Tap a portrait to select and centre that formation; tap a formation to highlight its slot.
- **Number badge** on each formation token (1, 2, 3...) = its position in the strip. Routing/held units are shown dimmed.
- **During resolution:** the active formation gets a pulsing ring and its strip slot enlarges ("next to act"); finished slots tick off. The playback queue already plays `TurnReport.Events` in resolution order (`BattleView.PlayTurn`, `ux-revamp.md` section 3.1), so this is "highlight whichever event's `UnitId` is acting".
- **Core work:** one small pure function that returns the nominal order for display, reusing `InitiativeOrder` (currently `public static`, so no Core edit is needed to read it). It ignores the friendly-column deferral, which only reorders a few units; if exactness matters, a later change can have `TurnReport` carry an `ActionOrder` list. That is an additive field and cannot change simulation results.
- **Also add to the manual:** one line "cavalry, then archers, then infantry, then heavy infantry; sides alternate; leader swaps each turn."

### 4.2 Phase 2, optional: make order a decision (needs rules work)
Candidates, cheapest first. Each one changes results, so each must be behind a flag:
1. **Delay order** (HoMM "Wait"): a formation acts last in its class. Easy to explain, small AI change.
2. **Pick who leads each turn** instead of alternating (a once-per-battle or per-N-turns token). This is basically the existing H18 ability turned into a general rule.
3. Per-unit initiative values instead of 4 classes. Bigger balance change, not recommended.

### 4.3 Effects
| Area | Phase 1 | Phase 2 (with flag) |
|---|---|---|
| Core | read-only helper (optionally `TurnReport.ActionOrder`) | new order type or battle field, resolver branch |
| AI | none | must use Delay sensibly; retune |
| UI | strip, badges, highlight (about 2.5 d; icons from the art session) | order picker, tooltip (about 2 d more) |
| Golden tests | untouched | untouched while flag is off; new golden lines for flagged battles |
| Leaderboard | untouched | untouched for ancient four |
| Balance risk | none | low to medium, only battles that opt in |
| Effort | **about 3 to 4 days** incl. tests and manual line | about 4 to 6 days more |

## 5. Option (b): Heroes-style alternating unit turns

### 5.1 How it would work in Tactia
- Replace "all orders, then resolve" with a **queue**: each round, every active formation gets one activation, sorted by an initiative number (could reuse the four classes, or per-unit speed as in HoMM V). On your formation's activation you give **its** order (move, attack, hold, withdraw, rally) and it executes immediately; then the next formation in the queue activates, either side.
- **Wait / Defend**: Wait moves the unit later in the round (HoMM III). Defend equals today's Hold with a defence bonus.
- **Morale extra turn**: a formation at high morale may act a second time (HoMM III). Tactia already has morale states, so this is a natural hook, but it is also where balance goes wrong fastest.
- Morale phase and objectives run at end of round, like today's morale phase.

### 5.2 What changes
| Area | Change |
|---|---|
| Core | New `TurnMode` on `BattleDefinition` (default `Simultaneous` = today). New `ActivateNext`/`ResolveActivation(order)` entry point sharing `Execute` and the morale phase. `Resolve` stays as is. Round state (queue position, waits) added to `BattleState`. About 4 to 6 days. |
| Session / saves | Saves are "seed plus actions per turn" (`BattleSession`, `_turnLog`). Need a per-activation action log and a new save version. About 2 days. |
| AI | Today `EnemyAI.Decide` plans all formations at once with no knowledge of the player's orders. Under (b) the AI must choose one order per activation against the live board (`DecideOne` exists, which helps). But the AI now reacts to your move, so it plays **stronger** for free; `AiDamagePercent` and Difficulty tags need retuning. About 4 to 6 days plus tuning. |
| UI | One-formation command flow instead of planning all formations; initiative bar (the HoMM V view, same asset as option (a) Phase 1); undo only within an activation; remove or rework the planning-arrows screen and the playback queue (`ux-revamp.md`). About 8 to 12 days. |
| Pacing | A turn becomes about N small decisions on a large field (Cannae: dozens of formations). Mobile sessions get longer; needs "auto the rest" and a fast-forward option. |
| Golden tests / leaderboard | Safe **only** if `turnMode` defaults to simultaneous and the ancient four never set it. Leaderboard must be keyed by mode (a score from unit-turn mode is not comparable to a simultaneous score) and replay verification (planned, see `docs/features/online-features.md`) must know both modes. New golden set needed for any (b) battle. |
| Balance | **High.** Cavalry-first charge power, ZoC, and "deferred column move" were all tuned for simultaneous planning. Unit turns reward focus-fire and kiting (the defender can respond mid-round), which is what makes HoMM tactical but would erase the "outplay the real commander's plan" feel the game sells. The historical-balance results (e.g. Cannae balanced against human-proxy players, per memory) would not carry over. |
| Total effort | **about 4 to 6 weeks** including AI tuning and a re-run of every battle's balance. |

### 5.3 Pros and cons for Tactia
- Pro: very readable order, familiar to strategy fans, deeper moment-to-moment play.
- Con: changes the product identity (plan the whole line like a general, vs. micromanage), heavy AI and balance cost, doubles the test surface, and risks the ancient leaderboard comparability if mishandled.

## 6. Comparison

| | (a) Show order (+optional Delay) | (b) Unit-turn mode |
|---|---|---|
| Fixes "not obvious" | Yes (Phase 1) | Yes |
| Golden tests | Untouched | Untouched only if flag-gated |
| Leaderboard | Untouched | Separate board per mode |
| AI | None / small | Rewrite and retune |
| Balance risk | None / low | High |
| Effort | 3 to 4 days (+4 to 6 optional) | 4 to 6 weeks |
| Reversible | Fully | Costly |

## 7. Recommended path
1. **Now: Phase 1 of (a)**, as a single PR after the attack-order work lands (no overlap with `TurnResolver`). Ship the strip, badges, "next to act" highlight and the manual line.
2. **Check feedback** after a release or two. If players now say "I understand the order but want to influence it", add **Delay** behind a per-battle flag (Phase 2).
3. **Only if** players want HoMM-style play itself, build `turnMode: "unit"` as an **opt-in mode for new, non-ancient battles** (or a separate "Skirmish" mode), with its own leaderboard and its own golden data. Never retrofit ancient battles.
4. Whichever happens, the order strip from step 1 is reused as the HoMM V style initiative bar, so step 1 is not wasted.

Rule for any new flag: the field is absent in existing battle JSON, absent means today's behaviour, and the four ancient golden lines must stay bit-identical (`GoldenTests.AncientBattlesAreBitIdentical`).

## 8. Mockup description for the design lead

**Planning screen (phone, portrait).**
- Top bar under the status line: a horizontal strip of **small round portraits (about 28 dp)**, one per formation, in act order. Own side ringed in the side colour, enemy in theirs. A thin divider with a label between classes: "Cavalry | Archers | Infantry | Heavy". Strip scrolls horizontally; at 1.5x large text, it shows fewer portraits and scrolls rather than shrinking.
- Current turn leader shown at the strip's left: "You lead this turn" or "Enemy leads" (it swaps every turn).
- On the map, each formation token carries a **small numeric badge** (top-left, 16 dp, white number on dark pill) matching its strip slot. Selecting a token highlights its portrait in the strip with a bounce; tapping a portrait selects the token and centres the camera.
- Routing or held formations: portrait dimmed, badge struck through.
- Colour-blind safe: side is shown by ring pattern (solid vs dashed) as well as colour, per `docs/design/accessibility.md`.

**Resolution (playback).**
- The acting formation's token gets a **pulsing ring** and the camera follows (existing playback). Its strip portrait scales up 1.4x and gets a "NOW" caret above it; finished portraits get a small tick and fade to 50%.
- A "Next: Cohort II" caption under the strip names the next actor.
- Pause/step controls from `ux-revamp.md` stay where they are.

**PC / landscape.** The same strip as a vertical column at the left edge (HoMM V style), with the badge on tokens unchanged.

**Optional later (Phase 2):** a "Delay" button in the order panel that moves the selected portrait to the end of its class in the strip with a short slide animation.

**Assets needed:** side-coloured portrait ring (2 patterns), badge pill, pulsing ring, caret, tick. All vector or simple sprites.

## 9. Open questions for the owner
1. Is "I cannot tell who acts first" the main pain, or "I cannot influence who acts first"? (Phase 1 solves the first only.)
2. Should the strip show the enemy order, which reveals the enemy's unit classes but not its orders? (Recommended: yes, since the order is fixed by type and already learnable.)

## Sources
- HoMM III combat rounds, speed order, wait, defend, morale extra turn: [Combat (Heroes wiki)](https://heroes.shoutwiki.com/wiki/Combat), [Wait](https://heroes.shoutwiki.com/wiki/Wait), [Speed](https://heroes.thelazy.net/index.php/Speed), [HD Edition combat guide](https://www.gamepressure.com/heroes3hd/combat/z97369)
- HoMM V initiative bar and stack queue: [Giant Bomb entry](https://www.giantbomb.com/games/3030-1915/), [VCMI game mechanics](https://vcmi.eu/players/Game_Mechanics) (low-detail sources; exact tie-break rules not verified)
- Code and docs read: `Assets/Game/Core/Sim/TurnResolver.cs`, `Assets/Game/Core/Session/BattleSession.cs`, `Assets/Game/Core/AI/EnemyAI.cs`, `Assets/Game/Tests/EditMode/GoldenTests.cs`, `docs/design/ux-revamp.md`, `docs/design/generals.md`, `docs/features/online-features.md`
