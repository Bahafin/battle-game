# Tactia: UX revamp proposal (after playtest 1)

Status (updated 2026-11-29): approved by the owner; design decisions delegated to the design lead. Cost items still need owner approval (marked **[cost: owner approval]**).

Progress:
- Built and in PR 1: items 1, 2, 4, 5 of the backlog in section 5 (turn replay, distinct exits and state labels, full-screen map with pan/zoom, enemy orders shown in the replay's orders beat; "Clear order" from item 7). Also built (PR 1): the end-of-turn summary card (item 6: men lost per side, ranked highlights with Show, "Enemy's move" line, running casualty ledger, Replay turn), faint last-turn enemy arrows with a "Foe moves" toggle, and "Last turn" text on a selected or inspected unit. Screen layout contract (safe area, bands, map viewport): `ui-layout.md`.
Battle select (PR 4): Play opens a list built from `Resources/Battles/index.json` (BattleCatalog): name, year, pack tag, the first sentences of the briefing, both sides and their difficulty, turns. Choosing a battle loads its definition and paints its map in the background (about 2 to 5 seconds on a PC; a "Painting the battlefield" note shows and nothing freezes). The briefing screen is now two side cards (commander, difficulty, every objective, score to beat) beside the briefing text, which suits asymmetric battles such as Thermopylae. `-battle <id>` still works for recordings. Pack tags are labels only: nothing is locked or sold in the game yet.
Share and review (PR 15): the result screen has a Share button. On iPhone and iPad it opens the system share sheet (`Assets/Plugins/iOS/RefoughtPlatform.mm`, UIActivityViewController); everywhere else it copies "I scored 67 on Battle of Marathon as Athens and Plataea. That beats Miltiades (60). Tactia: refight history, beat the real commander." to the clipboard and says so. A store review prompt is requested through `IPlatformServices.RequestReview` (StoreKit on iOS, nothing elsewhere) about 2.5 seconds after the result of a normal-difficulty win, from the third win on, at most once per app version (`ReviewPolicy`, tested); never in recordings or screenshot runs. The native plugin compiles only in the iOS build and has not been run on a device.
Painted art (PR 20): the title screen has a painted backdrop (the menu sits at the right so the armies show), and each briefing has a painted illustration above its text. FLUX.1 schnell on Cloudflare Workers AI made them; logged in `ai-art-log.md` (AI-generated content, to disclose on Steam). Files: `Assets/Game/Resources/Art/*.jpg` (1024x480, 50 to 125 KB each), prompts and seeds in `Assets/Game/Art/AI/briefings/`.
Scroll fade (PR 19): a fade at the bottom of a scroll view that has more below.
Touch fixes after the first device test (PR 18): every scroll view scrolls by dragging the content with a finger (`BattleViewScroll.cs`: events read before the view begins, the view's rectangle taken after it ends, the release swallowed after a drag so a card under the finger is not pressed; a tap still presses). Order buttons follow `OrderAdvice` (tested): Hold, Charge and Withdraw are off for a routing formation, Rally is off only when an enemy is adjacent, and a routing formation in contact reads "Routing and in contact: it cannot rally; it will break away on its own." The Apple sign-in failure message now ends with the service's short reason code, for example (apple:1000).
Interface text table (PR 17): all interface sentences moved into `Resources/Strings/en.txt` and read with `S.T` / `S.F`; tests check that no key is missing or unused. See `localisation.md` for how to add a language and what is not covered (sentences made by the rules code, battle texts, score labels).
Performance pass (PR 16): measured with `-perf` at phone size, frame work averages 5 to 6 ms and p99 at most 8.5 ms on a laptop CPU; the remaining cost is interface garbage (IMGUI), cut by 25 to 40% by caching text and layout options and running menus at 30 fps. See `performance.md`, including what could not be measured on a phone.
How to play and sound hooks (PR 12): a How to play page from the title (goal and scoring, the turn, orders, flanks and rear, morale and breaking, seeing the battle; written against the rules code and kept in step with the tips). `GameAudio.cs`: an `IGameAudio` interface, 19 `SoundCue`s, and the calls in the view (select, order, undo, move, clash, charge, volley, flank, shaken, rout, rally, surrounded, destroyed, escaped, message, turn begins, victory, defeat, button taps). No audio assets exist, so the game runs on `NullAudio`; assign a back end to `GameAudio.Current` when sounds arrive. The Sound setting switches it on and off. Android adaptive icon layers are filled (see `brand.md`, which also corrects what the first icon tool did).
Store screenshots, title polish, replay zoom (PR 11): `tools/store/make-screenshots.ps1` plays each battle on a fixed seed and saves briefing, fight, summary and result pictures at 2868x1320 (iPhone 6.9-inch) and 2752x2064 (iPad 13-inch), see `docs/store/README.md`. Title screen: the app emblem (same art as the icon) on the left with the name and promise, the buttons on the right, and the version at the foot. Result screen: "Victory" or "Defeat" as the headline and the verdict as a sentence ("Worse than history: you scored 67, Hannibal scored 78 in history"), so a win that scored below history no longer reads as a contradiction. Replay: after the whole-field orders view the camera goes back to the player's zoom for the action (before, the whole turn played at whole-field zoom, with tiny hexes on a phone). Fix: ending a turn before the camera had finished returning from the last replay kept the zoomed-out view. "Battle of the day" is a design note only: `daily-battle.md`.
Map and token art upgrade (PR 11): `ArtKitProps.cs` stamps terrain marks onto the painted map: trees in forests, shaded humps with hatching on hills, reeds and puddles in marsh, ripples on rivers (deterministic per hex). Counters get a soft shadow under them. All code-made, so it stays within the free-assets policy (`art-direction.md`). Known: hills read as a cluster of rounded humps, not a ridge; there is no road art beyond the colour; sea and river share the same water look.
App icon and launch screen (PR 10): see `brand.md`. Made in code (hexagon, river, gold and red counters on the wood), 1024 px no-alpha icon, launch images, wired by `BrandTool`.
Settings extras (PR 9): the starting difficulty (Normal or Cadet) is remembered from Settings or the briefing screen; a Sound on/off placeholder (there is no sound yet); Account, name and delete account link; a Privacy policy button that says it is not published yet until `PrivacyPolicyUrl` in `BattleViewSettings.cs` is filled in (then it opens the URL; the App Store needs a published policy URL, see `docs/legal/privacy-policy-draft.md`).
Accessibility and Settings (PR 8): Settings is a scrolling page with Playing and Accessibility sections (large text, colour-blind friendly colours, reduce motion; see `accessibility.md`). Larger base text sizes, taller HUD bands when text is large, a 44 pt Skip tips button, and a battle-card height that follows its text.
First-battle tips (PR 7): a gold tip strip above the info bar for the first three turns, chosen from what the player is doing (deployment; nothing selected; a unit selected; a preview open; an order given; the replay; the summary; the broken percentages on turn 3). It ends by itself after turn 3, has Skip tips, and can be switched on again in Settings. The map viewport shrinks by the strip's height while it shows. The tips are written in code, not in the battle files, so they are the same for every battle; per-battle coaching (`coachHints` in the battle JSON) is still open.
Result screen (PR 7): "Victory or Defeat: verdict", the score large with a bar and a tick for the real commander's score, a bar per category against its weight, "New personal best" when the device board says so, casualties and what really happened on the right, then Play again, Leaderboard, Main menu.
Save and resume (PR 6): the core's SaveData (battle, side, difficulty, seed, deployments, every turn's orders) is written to `battle-save.json` in the app's data folder when the battle begins and each time a turn is ended, and deleted when the battle ends; recording runs never save. The title shows "Resume: <battle> as <side>, turn N" above "New battle" when a save exists; resuming replays the save (exact, because the core is deterministic) and lands in the order phase of that turn. A damaged or outdated save is removed with a notice. Orders given in the turn in progress are not saved; Leave says so. Deployment is not saved.
Online screens (PR 5): Title has Leaderboards and Account. Leaderboard: pick the battle (tap to cycle) and the side; rows show rank, player, score, turns, with your own row in bold; the service's message (offline, could not reach the board) shows above the list; the result screen has a Leaderboard button that opens that battle and side. Account: current account kind, a name field checked live with `NameRules` and saved with Save, a Sign in with Apple button only when `OnlineHost.Account.AppleAvailable` and the account is a guest (an Apple ID that already has an account asks "Switch?" and then calls `SwitchToApple`), and Delete account with a two-choice confirmation. Open items: the Apple button is a plain button, and Apple's sign-in button guidelines may require their official style; the delete text deliberately says only that the name and sign-in are removed, because leaderboard rows are not removed yet (see `docs/features/online-setup.md`).
Order flow (PR 2): tapping a destination or enemy previews the order (ghost token, arrow, plain-words text with attack position and both strengths); Confirm or a second tap gives it. "Confirm each order" defaults on when a touchscreen is present and can be switched in Settings; Undo (Ctrl+Z) steps back through orders; each ordered unit shows a badge (arrow move, sword attack, chevrons charge, shield hold, back arrow withdraw, flag rally); "N formations without orders" with a Next unit button; End turn warns about idle formations (can be switched off); buttons that cannot work are greyed with the reason in words. Enter confirms, Esc cancels. Video mode (`-record`) hides all controls and shows only a caption and the result. Not yet built: confirm/undo order flow beyond "Clear order", UI Toolkit HUD, 5-card briefing sequence, tutorial hints, threat preview.
- Art: section 4 is superseded by `art-direction.md` (painted board game chosen, AI-generated art approved, hybrid pipeline, AI art policy). Every AI asset is logged in `ai-art-log.md`.
- Playtest 1 follow-ups added after this proposal: no main menu exists (add title screen), and UI on the left edge is truncated on iPhone because the UI ignores the screen safe area (notch). Both are in the work order in `art-direction.md` section 6.

Inputs:
- Owner playtest 1 notes: briefing liked but badly laid out, art weak, pace too fast to follow, map too small to tap, could not tell what the enemy was doing or whether enemy units died or ran.
- Plan doc (Developer Handover Plan): 10-15 minute battles, 8-12 turns, tap-only, "pinch zoom and pan are optional helpers, never required", 44 pt minimum tap size, combat animation under 2 seconds per exchange, tap-to-expand log, colorblind-safe markers, abstract casualties (no gore) for the age rating.
- Code read: `Assets/Game/Unity/BattleView.cs`, `UnitToken.cs`, `HexLayout.cs`, `Core/Sim/BattleEvent.cs`, `TurnResolver.cs`, `Morale.cs`, `Session/BattleSession.cs`, `Resources/Battles/cannae.json`.

---

## 0. Why the playtest went the way it did (diagnosis from the code)

Each complaint has a concrete cause in the current prototype. Fixing these causes matters more than any art.

| Complaint | Cause in the code |
|---|---|
| "Played so fast I did not understand" | `EndTurn()` resolves the whole turn, then `SyncTokens(snap:false)` lerps every token from its start to its **final** position in one go, in `AnimSeconds = 0.4f`. A turn with 19 formations, a dozen attacks and morale checks plays in 0.4 seconds with no ordering. Attacks, losses and routs are not animated at all. |
| "Did not know if I was killing units or they were escaping" | `UnitToken.Sync` does `Root.SetActive(f.OnField)`. `Destroyed` and `Fled` both just make the token vanish. Routing only lightens the colour and swaps the letter to "!". The log keeps 3 lines and drops all `Moved` events. |
| "Could not understand what the opponent was doing" | Enemy orders are chosen inside `BattleSession.EndTurn()` (`EnemyAI.Decide`) and never exposed to the view. Only the player's own orders get lines. |
| "Map small, hard to select" | `FitCamera()` fits the whole 13x11 map into 70% of the screen height. On an iPhone in landscape (about 844x390 pt) one world unit is about 13 pt, so a hex is about **22 pt tall and a token about 16 pt wide: half the plan's 44 pt minimum**. On iPad (1024x768 pt) a hex is about 43 pt, on the Windows 1280x720 window about 40 px. The phone is where it fails. The top and bottom IMGUI bars take the rest of the height. |
| "Briefing needs a better design" | `DrawSideSelect` prints the one-paragraph `briefing`, then each side's name, commander, objectives and "Score to beat" as a single run-on label, in the default IMGUI skin. No map, no plan, no explanation of grading, and the briefing is merged with side selection. |
| "Art needs a lot of work" | Everything is vertex-coloured flat meshes: plain terrain hexes, coloured discs with H/I/C/R letters, LegacyRuntime font, default IMGUI boxes. There is no art yet, so any direction is an improvement. |

Good news: the core already emits most of what a readable playback needs. `BattleEvent` carries `Kind`, `UnitId`, `OtherId`, `From`, `To`, `Position` (Front/Flank/Rear), `Charge`, `Ranged`, `DefenderLosses`, `AttackerLosses`, and events arrive in resolution order (initiative: cavalry, ranged, infantry, heavy; sides alternating; then the morale phase). The fix is mostly in the view, plus three small core additions (section 3.6).

---

## 1. Briefing screen redesign

### 1.1 Principles
- Split it from side selection. Today one screen does four jobs. Make it a short sequence: **Story -> Choose side -> Your orders (plan + objective + grading) -> Deploy**.
- One idea per card, readable in about 15 seconds. The plan doc budgets 1 minute for the whole briefing.
- Show, then tell: every card has a map or illustration, and the text points at it.
- Always skippable ("Skip to deployment"), and always re-openable in battle from a "Briefing" button.

### 1.2 Story beats (content per card)

| # | Card | Content for Cannae (draft, fact-check before shipping) | Visual |
|---|---|---|---|
| 1 | **The situation** | Apulia, summer 216 BC (traditionally 2 August). Hannibal has beaten Rome twice in two years. Rome raises the largest army it has ever fielded to finish him on the plain by the Aufidus river. | Wide illustration: two armies on a dusty plain, river at the left. |
| 2 | **The forces** | Rome: about 80,000 infantry and 6,000 cavalry (Polybius), consuls Varro and Paullus. Carthage: about 40,000 infantry and 10,000 cavalry: Africans, Gauls, Spaniards, Numidians. "You are outnumbered almost two to one" / "You outnumber him almost two to one". | Two columns of unit cards with type icon, name, strength bar. Bars to scale so the imbalance is visible. |
| 3 | **The real commander's plan** | Hannibal's plan as 3 animated steps on the battle map: (a) the Gauls and Spaniards bulge forward in a crescent; (b) the legions push it back and walk into a pocket; (c) the Africans turn inward and Hasdrubal's cavalry hits the Roman rear. For Rome: the consuls' plan (break the centre by weight; the Roman cavalry holds the flanks). | Top-down map using the actual game hexes and tokens, with animated arrows. This also teaches the map language before turn 1. |
| 4 | **Your objective** | Taken from `objectives[].description` for the chosen side: "Break the Roman army" or "Keep the army in the field for 10 turns" and "Break half of Hannibal's army". Show the break threshold as a bar ("Rome breaks at 70% broken"). | Objective icon plus the same bar that appears in the HUD, so the player recognises it later. |
| 5 | **How you are graded** | Score out of 100 from the five weighted categories (Objective, Casualties, Tempo, Survival, Flair) with this side's weights as a stacked bar, then "Hannibal scored 74. Beat it." (`Scorer.Benchmark`). One line each on what earns points ("Flair: flank and rear attacks, surrounding enemies"). | Horizontal stacked bar, the benchmark as a marker on a 0-100 scale. |

Card 3 is the most important one: the playtest showed the player did not know what "good" looks like at Cannae. Showing Hannibal's plan on the game map is both history lesson and tutorial.

Content rules:
- Mark uncertain facts as such ("Polybius says...", "Livy says..."). The sources are already in `sources[]`; show them in a small "Sources" footer on card 1.
- Keep figures consistent with the data file note ("scaled to 10 formations per side").
- Abstract casualties, no gore (age rating).

### 1.3 Phone layout (landscape, about 844x390 pt)

```
+--------------------------------------------------------------------------------+
| < Back            BATTLE OF CANNAE · 216 BC                    Skip to deploy > |
+---------------------------------------+----------------------------------------+
|                                       |  2 / 5   THE FORCES                    |
|                                       |                                        |
|      [ illustration or animated       |  ROME  ~86,000          Varro, Paullus |
|        map, 55% of width ]            |  ##########################  legions   |
|                                       |  CARTHAGE ~50,000            Hannibal  |
|                                       |  ###############  Africans, Gauls...   |
|                                       |                                        |
|                                       |  Rome outnumbers Hannibal almost       |
|                                       |  two to one.                           |
+---------------------------------------+----------------------------------------+
|   o  O  o  o  o                                              [  Next  >  ]     |
+--------------------------------------------------------------------------------+
```

- Swipe left/right or tap Next. Progress dots show the 5 beats.
- Text column max about 45 characters per line, 17-18 pt body, 24 pt headings.
- Next button bottom-right (thumb zone), at least 44x44 pt, ideally 56 pt tall.
- Portrait (if supported later): illustration on top 45%, text below, Next pinned to the bottom.

### 1.4 PC layout (1280x720 and up)

```
+----------------------------------------------------------------------------------------------+
|  TACTIA                                  BATTLE OF CANNAE · APULIA · 216 BC                |
+----------------------------------------------------------------------------------------------+
|  1 Situation   2 Forces   [3 The plan]   4 Objective   5 Grading        (tabs, keys 1-5)     |
+--------------------------------------------------------+-------------------------------------+
|                                                        |  HANNIBAL'S PLAN                    |
|        [ battle map, animated arrows, 65% ]            |                                     |
|                                                        |  1. The Gauls and Spaniards bulge   |
|     ~ river      R R R R R  (legions)                  |     forward in a crescent.          |
|                   \  \ | /  /                          |  2. The legions push it back and    |
|                    ( G S G S G )  crescent             |     march into a pocket.            |
|              A                        A                |  3. The Africans turn inward, the   |
|       HC                                    N          |     cavalry strikes from behind.    |
|                                                        |                                     |
|                                                        |  [ Replay ]                         |
+--------------------------------------------------------+-------------------------------------+
|  Sources: Polybius 3.107-117 · Livy 22.44-50 · Goldsworthy 2001       [ < Prev ] [ Next > ]  |
+----------------------------------------------------------------------------------------------+
```

- Arrow keys / Enter / Esc work; controller left/right and A/B (plan: d-pad navigable).
- Same content, same order; only the layout changes.

### 1.5 Side selection (after card 2)

Two large cards side by side, each with: banner/emblem, commander portrait, difficulty tag ("Normal" / "Hard"), one-line fantasy ("Spring the trap" / "Survive the trap"), objective summary, score to beat. Cadet/Normal as a segmented control under both, not a toggle button. Cards 3-5 then show the chosen side's plan, objective and grading.

### 1.6 Data needed (all data, no code per battle)

Add to the battle JSON, so future battles need no code:
```json
"briefingCards": [
  { "id": "situation", "title": "The situation", "text": "...", "image": "cannae_situation" },
  { "id": "forces", "title": "The forces", "text": "..." }
],
"historicalPlan": {
  "0": { "title": "Hannibal's plan", "steps": [
    { "text": "The Gauls and Spaniards bulge forward in a crescent.", "arrows": [ { "unit": "c_gaul3", "to": [5, 4] } ] },
    { "text": "...", "arrows": [ ... ] } ] },
  "1": { "title": "The consuls' plan", "steps": [ ... ] }
}
```
Validator: every arrow's unit exists and its hex is on the map.

---

## 2. Battle screen and orders revamp

### 2.1 Fill the screen with the map
- **Map uses the whole screen.** HUD elements float over it as small translucent panels in the corners, not full-width bars. Camera fit uses 100% of the height, not 70%.
- **Default framing is the action, not the whole map.** On phones the camera starts zoomed so a hex is at least 40 pt tall and frames both front lines (for Cannae, rows 1-8). At about 19 pt per world unit with a full-height fit, Cannae still only gives a 31 pt hex on a phone, so a phone needs about 1.4-1.6x zoom on top of the full-height fit to reach 44 pt; tablet and PC can show the whole map.
- **Pan:** one-finger drag on empty map (and right-drag or WASD/edge-scroll on PC). The current tap logic already rejects drags over 40 px; reuse that threshold to switch to pan.
- **Zoom:** pinch on touch, scroll wheel on PC, plus on-screen `+` / `-` buttons and double-tap to zoom on a point. Because the plan says pinch must never be required, the defaults must work with no zoom at all: the auto-framing (below) and the forgiving hit-test do that.
- **Auto-camera:** selecting a unit gently centres it if it is near an edge; during playback the camera follows the action (section 3). A "Fit" button resets to the whole field.
- **Clamp** the camera to the map bounds plus one hex so the player cannot get lost.
- **Hit-testing:** tap selects the nearest friendly token within 26 pt of the finger, even if the hex math says a neighbour hex. The token hit circle is at least 44 pt across, regardless of zoom. Destination taps snap to the nearest highlighted (reachable) hex within one hex.
- **Map orientation:** keep the current rule (player at the bottom). Add a north arrow and the river name to the map edge so the history stays legible when the map is flipped for Rome.

### 2.2 Unit selection and the order flow

Today: tap unit -> tap hex/enemy issues the order instantly; Hold/Charge/Withdraw/Rally/Cancel buttons in the bottom bar. Problems: no confirmation, no undo, charge is a hidden mode, and it is not obvious which units still need orders.

Proposed flow (each step at most one tap):

1. **Tap a friendly unit.** It lifts (scale 1.1, yellow ring), the camera nudges it into view, the info card opens, reachable hexes tint, attackable enemies get a red ring with a crossed-swords badge. Enemies you would hit in the **flank or rear** get an orange "Flank" / "Rear" badge, because flanking is the core lever at Cannae.
2. **Tap a destination or an enemy.** This creates a **preview, not an order**: a ghost token at the destination and an arrow along the actual path (`Pathfinder` already gives reach). For an attack, the badge shows the expected odds in words ("Favourable", "Even", "Risky") and the attack position.
3. **Confirm:** tap the same hex again, or the large "Confirm" button on the radial/action bar. On PC a single click plus Enter, or a setting "Confirm orders: on/off" for experienced players (default on for touch, off for mouse).
4. The order is stored, the arrow becomes solid, and the unit gets a small **order badge** (arrow, swords, shield, flag) so the player can see at a glance who has orders.
5. **Undo:** an "Undo" button in the action bar undoes the last order (stack of pending orders, view-side only). Tapping a unit with an order and choosing "Clear order" removes it. `BattleSession` already overwrites pending orders by unit, so "clear" needs a small `ClearOrder(unitId)` addition (or re-issuing Hold).

Action bar for the selected unit (bottom-centre, contextual, 56 pt buttons, icon plus word):
```
[ Move/Attack (default) ]  [ Charge ]  [ Hold ]  [ Withdraw ]  [ Rally ]  [ Undo ]
```
- Charge becomes an explicit verb: tap Charge, then the enemy; preview shows an orange arrow. Hide it for ranged units (as now). Disable Rally with a reason ("Only shaken units can rally") rather than letting it fail with an error message.
- Short help line above the bar in plain words: "Tap a highlighted hex to move, or an enemy to attack."

**Units waiting for orders:** a "3 units without orders" chip next to End Turn; tapping it cycles through them. End Turn asks once "3 units have no orders and will hold. End turn?" (with "Don't ask again").

### 2.3 Order previews on the map
- Move: white arrow following the path, ghost token at the end with its new facing.
- Attack: red arrow ending in a crossed-swords marker at the target.
- Charge: thicker orange arrow with a chevron pattern.
- Withdraw: blue arrow pointing back, dashed.
- Hold: shield icon on the token, no arrow. Rally: flag icon.
- All pending arrows stay visible until End Turn (today they stay too, but as plain 2-point lines; replace `LineRenderer` straight lines with path polylines and an arrowhead mesh).
- Colour is never the only cue (colorblind rule): each order type has its own icon and line style.

### 2.4 HUD

```
+----------------------------------------------------------------------------------------------+
| TURN 4 / 12 · YOUR ORDERS          ROME  [######----] 58% broken (breaks at 70%)     [ ≡ ]  |
| Carthage                           CARTHAGE [##--------] 21% broken                          |
|                                                                                              |
|                                                                                              |
|                                  ( map fills the screen )                                    |
|                                                                                              |
|                                                                                  [ + ]       |
|                                                                                  [ - ]       |
| +-------------------------------+                                               [Fit]       |
| | [C] HASDRUBAL'S HEAVY CAVALRY |                                                            |
| | Cavalry · 5,900 / 6,500       |                                                            |
| | Morale ######-- 72  Ready     |   [Move] [Charge] [Hold] [Withdraw] [Rally] [Undo]  [END   ]|
| | Order: charge Roman Cavalry   |                                       3 without orders [TURN]|
| +-------------------------------+                                                            |
+----------------------------------------------------------------------------------------------+
```

- **Top-left:** turn counter and **phase name** ("Deployment", "Your orders", "Resolving 3/14", "Turn summary"). The phase name is new and important: the player always knows whether they are expected to act.
- **Top-centre:** both armies' broken bars, with the break threshold drawn as a notch. This is the morale contest the whole game turns on, so it should be the most prominent number on screen.
- **Top-right:** menu (briefing, log, settings, speed, quit).
- **Bottom-left: unit info card.** Type icon, name, strength `current / start` with bar, morale bar with number, state chip (Ready / Shaken / Routing), terrain under it, current order. Tap an enemy to show its card in red trim, including **what it did last turn** (section 3.5).
- **Bottom-right:** End Turn, large (at least 56x120 pt), with the "N without orders" chip.
- Log moves into the menu or a pull-up drawer; the per-turn summary (3.4) replaces the 3-line log overlay.
- Text: replace LegacyRuntime with a real font pair (see 4). Body at least 15 pt on phones.

### 2.5 Tech note
The IMGUI HUD was right for M0 but makes all of this hard (no layout, styling, safe areas, animation). Recommend moving the HUD to **UI Toolkit** (built into Unity 6, free, supports USS styling, safe areas and data binding) or uGUI with TextMeshPro. Keep `BattleView` as the controller and keep all rules in Core, as now. This is a one-time cost of roughly 4-6 days and pays back on every later screen.

---

## 3. Battle readability

### 3.1 Pacing: step-by-step turn playback
Replace the single 0.4 s lerp with a **playback queue** built from `TurnReport.Events`, in the order the resolver produced them:

1. **"Orders" beat (about 1 s):** all orders for this turn, both sides, shown as arrows at once (player arrows solid, enemy arrows in the enemy colour). Banner: "Turn 4: Rome advances in the centre; its cavalry attacks on the river flank." (auto-written from enemy orders, see 3.5).
2. **Event beats**, one per event (or a small group), each with a camera move and an animation:
   - `Moved`: the token slides hex-by-hex along the path (0.25 s per hex, max 0.8 s).
   - `Attacked`: attacker lunges toward the target and back (0.3 s), a clash spark, both tokens shake; floating loss numbers ("-600" in red over the defender, "-150" over the attacker); a FLANK or REAR badge pops if `Position` is not Front; charges get a dust trail.
   - `Shaken` / `Routed` / `Rallied` / `Surrounded`: a state chip pops over the token with a short label.
   - `Fled` / `Destroyed` / `CutDown`: distinct exits (3.3).
   - `Message` (scripted historical events, e.g. the Volturnus wind): a parchment banner with the text, held until tapped or 3 s.
3. **Morale phase beat:** a "Morale" divider banner so the player understands why units break after the fighting.
4. **Turn summary card** (3.4).

Camera: each beat centres on the hex of `From`/`To`/the defender, zooming slightly in for attacks if the player is zoomed out. Skip camera moves if the next event is already on screen (avoids nausea).

Controls (bottom-centre during playback):
```
[ || Pause ]  [ > Next ]  [ Speed: 1x / 2x / 4x ]  [ >> Skip to summary ]
```
- Default speed on the first battle: **1x, about 0.6-0.9 s per beat**, which puts a typical turn (10-20 beats) at 10-15 s. That fits the 10-15 minute battle budget at 12 turns while giving time to read. The plan doc's "under 2 seconds per exchange" holds.
- "Step mode" setting: each beat waits for a tap on Next. Turn it on by default for the tutorial turns (the plan's guided first 3 turns).
- Remember the speed choice between sessions.
- Minor beats (a move with no contact far from the action) can play in parallel within the same initiative class to save time; contact events always play alone.

### 3.2 Visual language

| Thing | Shape / motion | Colour (plus non-colour cue) | Text |
|---|---|---|---|
| Your units | Token with your banner, facing pip | Side colour (gold now) | type icon, not a letter |
| Enemy units | Same token, enemy banner | Side colour (red now), plus a different token outline shape (e.g. square vs round) | |
| Attack | Lunge and clash spark | Red arrow | floating "-600" |
| Flank attack | Lunge from the side, larger spark | Orange badge | "FLANK" |
| Rear attack | Lunge from behind, largest spark, short screen shake | Deep orange badge | "REAR" |
| Charge | Faster lunge with dust trail | Orange chevron arrow | "CHARGE" |
| Shaken | Token wobbles once, then stays slightly desaturated with a cracked-shield chip | Yellow chip | "Shaken" |
| Routing | Token turns to face its home edge, jitters, chip with a running-figure icon | White/pale chip, flashing border | "Routing" |
| Surrounded | Ring of small inward arrows around the token | Red | "Surrounded" |
| Rallied | Banner raise, chip disappears | Green flash | "Rallied" |
| Strength | Bar under the token, plus a stack-of-pips count (1 pip = 10%) for colorblind and small screens | Green -> yellow -> red | number on the info card |

### 3.3 Routing / escaping vs destroyed (the owner's specific confusion)
Three different exits, never just "disappear":
- **Fled the field** (`Fled`): the token runs to the map edge and slides off it, leaving a dotted retreat trail for that turn. A small marker stays at the edge: "Escaped: Allied Cavalry (2,100 men)". Counts as *saved* for its own side's survival score, so the player learns the difference matters for grading.
- **Destroyed** (`Destroyed`): the token cracks, fades to a grey "fallen standard" marker that stays on the hex for the rest of the turn and then remains as a small faded marker on the map (the battlefield fills up with the record of what happened). Text: "Legion III destroyed".
- **Cut down while fleeing** (`CutDown`): the routing token is caught; show the loss number and the destroyed animation if it reaches zero.

A **casualty ledger** in the menu and on the result screen: per side, men lost, men escaped, formations destroyed vs fled. This matches the history summary, which talks about killed vs captured vs escaped.

Note: today `Fled` units are kept with `OnField == false`; the view needs the `To`/edge hex for the slide-off (3.6).

### 3.4 End-of-turn summary: "What happened this turn"
A half-height card (bottom sheet on phone, right panel on PC) after the playback, dismissed with one tap or auto-hidden at 4x speed:

```
TURN 4: WHAT HAPPENED
Rome     -4,800 men   1 formation routing   broken 58% -> breaks at 70%
Carthage -1,200 men   no formations lost    broken 21%

* Hasdrubal's Heavy Cavalry hit the Roman Cavalry in the FLANK by the river. They rout.   [show]
* Legions I-III pushed the Gallic centre back one hex.                                     [show]
* Velites were cut down as they fled.                                                       [show]

ENEMY'S MOVE: Rome is pushing hard in the centre with all five legions.
NEXT: The legions are now deep in your crescent. Your Africans can strike their flanks.  (Cadet/tutorial only)

[ Replay turn ]                                               [ Continue to orders ]
```
- 3-5 bullets, the most important first, ranked by losses, state changes, and flank/rear attacks. Each "show" re-plays that event and moves the camera there.
- "Replay turn" re-runs the playback queue (the events are kept; no re-simulation needed).
- The "NEXT" hint line is the historical coaching voice, shown in Cadet and tutorial; it can be data-driven per battle and turn (`coachHints` in JSON, matched to conditions such as "Roman legions in rows 5-7").

### 3.5 Showing what the enemy did (and is about to do)
- **During playback:** enemy order arrows in the "Orders" beat (needs enemy orders exposed, 3.6).
- **In the summary:** an "Enemy's move" sentence built from the enemy's orders by simple rules (most common order type by region: left/centre/right relative to the player, e.g. "Rome attacks in the centre and holds its right"). Optionally per-battle authored lines from `aiScript` turns ("The consuls order the legions forward.").
- **During the next order phase:** faint ghost arrows of each enemy unit's last-turn move ("last seen moving here"), toggled by a "Show enemy moves" eye icon. Tapping an enemy shows "Last turn: attacked Gallic Centre (frontal)" on its card.
- **Threat preview (later, optional):** when a friendly unit is selected, highlight enemy units that can reach it next turn (reachability is already computable with `Pathfinder` for the enemy unit). This gives Into the Breach-style legibility without revealing AI intent. Not needed for the first fix.

### 3.6 Small core changes the view needs
All keep the core deterministic and Unity-free:
1. `TurnReport.EnemyOrders` (and `PlayerOrders`): the order list `EndTurn` already builds, returned instead of thrown away.
2. Post-event snapshots on `BattleEvent`: `StrengthAfter`, `MoraleAfter`, `StateAfter` for `UnitId` (and `OtherStrengthAfter` for `OtherId`), so bars and chips can update beat by beat instead of jumping to the end state.
3. Path for `Moved` (list of hexes, or at least From/To as now plus the view re-runs `Pathfinder` on the pre-turn state), and the exit hex for `Fled`. Also emit a `Moved` event for routing flight steps if it does not already.
4. `BattleSession.ClearOrder(unitId)` for undo.
Each needs a matching edit-mode test (same seed, same events).

---

## 4. Art direction options

Constraints for all three: top-down readability first (tokens must read at 40 pt on a phone), abstract casualties, colorblind-safe, cheap to extend to Thermopylae, Gaugamela and Zama with the same kit, and a small asset list (about 4 unit types x 2 sides x a few cultures).

### Option A: Painted board game (recommended for the free battle)
- **Look:** a hand-painted parchment map with soft terrain (wheat-coloured plain, painted river, hatched hills), hex grid drawn as thin ink lines that fade when not needed. Units as **square wooden blocks or counters** with a painted emblem and type icon, like a premium wargame. Briefing illustrations in a matching watercolour/ink style.
- **References:** *Commands & Colors: Ancients* (block wargame), *Unity of Command II* (map readability), *Field of Glory II* counters mode, the classic West Point Military Academy history atlas maps of Cannae (the briefing plan map).
- **Why:** it matches the "refight history on a table" fantasy, reads well at small sizes, and hides the low unit count (blocks are expected to be abstract). It is also the most forgiving for AI-assisted or stock art.
- **Asset needs:** 1 map painting per battle (or a painted terrain tile set: plain, river, hill, forest, marsh, road, about 6 tiles x 3 variants), 8-12 unit emblems (Roman legion, Roman/allied cavalry, velites, triarii; African, Gallic, Spanish infantry, Numidian and heavy cavalry, Balearic slingers), 4 type icons, 5 state chips, 10 order/UI icons, 5 briefing illustrations, 2 commander portraits per battle, parchment UI panels.
- **Cheap path:** type and order icons from game-icons.net (CC BY 3.0, attribution required, free); Kenney hex/board-game packs (CC0, free) as placeholder tiles; a parchment texture made in-engine with noise; fonts from Google Fonts (e.g. Cinzel for titles, EB Garamond or Alegreya for body, Inter for numbers; all OFL, free). The briefing plan map can be the game's own map with animated arrows, so no illustration is required for card 3.
- **Costs [cost: owner approval]:** commissioned illustrator for 5 briefing illustrations + 1 map painting + 2 portraits: roughly $400-$1,500 depending on the artist; Unity Asset Store painted terrain/UI packs: roughly $15-$60 each. Zero-cost route exists (icons + generated textures + in-game map only), at lower polish.

### Option B: Clean modern miniatures
- **Look:** a slightly tilted 3/4 camera over a crisp low-poly diorama table; units are small groups of 3-5 stylised low-poly figures on a coloured base (the base carries the side colour, strength pips and facing). Soft shadows, a tilt-shift feel.
- **References:** *Into the Breach* (readability, telegraphing), *Polytopia* (low-poly, cheap to produce), *Total War Battles: Kingdom* (mobile tabletop look), tabletop miniature games on felt mats.
- **Why:** most "game-like" and attractive in trailers and store screenshots; animations (lunge, rout) read naturally with figures.
- **Asset needs:** a 3D low-poly figure set per culture (about 8-10 figure types), bases, terrain meshes, lighting, URP setup. Animation per figure type (idle, advance, fight, flee), or fake it by moving bases.
- **Cheap path:** Kenney and Quaternius low-poly packs (CC0, free) as a base, recoloured; Synty POLYGON-style packs on the Asset Store are faster but paid.
- **Costs [cost: owner approval]:** asset packs roughly $20-$150; custom figures $1,000+ if commissioned. More effort: it changes the camera (perspective, tilted) and the tap-to-hex math, roughly +2-3 weeks over Option A. It also stresses mid-range phones more.

### Option C: Ancient pottery / fresco
- **Look:** terracotta and black, Greek black-figure and red-figure pottery style for units and illustrations (silhouettes with incised detail), with a Pompeian fresco palette (ochre, Pompeian red, lapis) and meander-pattern borders for UI.
- **References:** *Apotheon* (a whole game in black-figure style), Attic vase painting, Pompeii frescoes, the Alexander Mosaic for battle scenes.
- **Why:** the most distinctive look in the genre and great for the brand and store page; silhouettes are very readable at small sizes.
- **Caveats:** stylistically Greek more than Carthaginian, and Roman frescoes are later than Cannae. It suits Thermopylae and Gaugamela better than Cannae or Zama, so it is a series choice, not a per-battle one. Hard to keep consistent with stock assets, so it practically needs one artist.
- **Costs [cost: owner approval]:** one illustrator for the full style kit: roughly $1,000-$3,000 for the first battle; fewer free assets exist in this style.

**Recommendation:** Option A for the Cannae revamp now. It solves readability, fits the brand ("Tactia", the board-game-of-history feel), works on all target platforms with the current 2D orthographic camera and math, and has a zero-cost route. Option C is a strong candidate for the brand and store art (icon, capsule, briefing illustrations) layered on top of A later. Use the `founder-brand` skill to lock the palette and type with the brand.

Any AI-generated art: note that Steam requires disclosure of AI-generated content, and generated historical imagery must still be checked for accuracy (equipment, dress). Decide this with the owner before using it.

---

## 5. Prioritised backlog ("M2.5 Readability")

Ordered by impact on *understanding the battle*. Effort is for one developer agent, in working days, rough.

| # | Task | Why first | Effort |
|---|---|---|---|
| 1 | **Turn playback queue**: play `TurnReport.Events` one by one with camera focus; Pause / Next / Speed (1x, 2x, 4x) / Skip; step mode for tutorial turns | Directly fixes "too fast to understand" | 4-5 d |
| 2 | **Distinct exits and state chips**: fled (slide off edge + edge marker), destroyed (fallen-standard marker), cut down; shaken/routing/surrounded/rallied chips; floating loss numbers; FLANK/REAR badges | Fixes "killing or escaping?" | 3-4 d |
| 3 | **Core additions**: expose enemy and player orders on `TurnReport`, post-event snapshots on `BattleEvent`, fled exit hex, `ClearOrder`; tests | Enables 1, 2 and 5 | 2 d |
| 4 | **Map fills screen + camera**: full-height fit, phone default zoom so hexes are at least 40 pt, pan, pinch/wheel zoom, +/-/Fit buttons, clamp, forgiving 44 pt hit-test | Fixes "map small, hard to select" | 3-4 d |
| 5 | **Enemy orders shown**: enemy arrows in the Orders beat, "Enemy's move" sentence, last-turn ghost arrows, "last turn" on enemy cards | Fixes "what was the opponent doing" | 2-3 d |
| 6 | **End-of-turn summary card** with ranked bullets, show/replay, casualty ledger | Turns events into understanding | 2-3 d |
| 7 | **Order flow**: preview, confirm, undo, order badges, path arrows with styles, "N without orders" chip, Charge as a verb, disabled-with-reason buttons | Fewer mistakes, more control | 3-4 d |
| 8 | **HUD rebuild in UI Toolkit**: phase name, broken bars with threshold notch, unit info card, action bar, safe areas, real fonts | Clarity + base for all screens | 4-6 d |
| 9 | **Briefing sequence**: 5 cards, side select cards, animated historical plan on the game map, grading bar; data fields + validator | The part the owner liked, made good | 4-5 d |
| 10 | **Tutorial / coaching hints** for the first 3 turns (plan MVP item), data-driven `coachHints` | First-time understanding | 2-3 d |
| 11 | **Art pass, Option A, zero-cost tier**: parchment map shader/texture, terrain tiles, block tokens with emblems, icon set, fonts | Looks like a game | 5-8 d |
| 12 | **Art pass, paid tier** (illustrations, portraits, painted map) **[cost: owner approval]** | Store-ready polish | external, 2-4 weeks lead time |
| 13 | Audio cues for clash, rout, banner (free CC0 packs, e.g. Kenney/freesound CC0) | Reinforces events cheaply | 1-2 d |
| 14 | Threat preview (enemy reach) | Advanced legibility | 2 d |

Items 1-6 (about 16-21 days) answer every playtest complaint except art and the briefing, and should be the next playtest build. Items 7-10 make the next playtest. Items 11-13 run in parallel once the owner picks an art direction.

Playtest 2 checks (pass/fail, owner plays without help):
- After each turn the owner can say what the enemy did, in one sentence.
- The owner can say which enemy formations were destroyed and which escaped.
- The owner can select any unit on an iPhone first time, 10 out of 10 taps.
- The owner can explain Hannibal's plan after the briefing.
- Battle length stays within 10-15 minutes at 1x speed.

---

## 6. History fact-check list for the briefing text (before shipping)

Draft facts used above, to be verified against the listed sources (the plan's open item "who signs off on the facts" applies):
- Date "2 August 216 BC" is the traditional date from the Roman calendar; the Roman calendar was out of step with the seasons, so say "summer 216 BC (traditionally 2 August)".
- Army sizes: Polybius about 80,000 Roman infantry and over 6,000 cavalry; Hannibal about 40,000 infantry and 10,000 cavalry. Livy gives other figures. Present as "about" and name the source.
- Command: the consuls alternated daily command; Varro is said to have had command that day (Polybius, Livy). Paullus commanded the Roman cavalry on the right by the river; Varro the allied cavalry on the left (Polybius). The data file places Roman cavalry at the river (col 1), consistent with this.
- Hasdrubal commanded the Carthaginian left-wing heavy cavalry by the river. Who led the Numidians differs by source (Hanno in Polybius, Maharbal in Livy); avoid naming, or name both.
- The Volturnus wind and dust is from Livy; Polybius does not mention it. The scripted event already attributes it implicitly; add "(Livy)" in the banner text.
- Hannibal and Mago in the centre with the Gauls (Polybius); fine as is.
- Casualty ranges are already handled in the data file notes.

Tools for this: the `deep-research` skill (already enabled) to check each claim against multiple sources with links.

---

## 7. Native-feel scrolling (PR design/native-scroll, 2026-12-02)

Device feedback: scrolling was "very hard". `BattleViewScroll.cs` was rewritten; every scroll view (battle select, briefing, summary, help, settings, leaderboard, account, result) uses it.
- Content follows the finger 1:1. The drag may start anywhere in the view, on a button or card too. Under 8 points of movement it is a tap and presses the button; past that it is a scroll, the button is released without firing, and the release is swallowed.
- Flick: velocity is sampled over the drag; a release at speed glides and slows (about 0.2 s half-life); touching stops it. A pause before release means no glide.
- Mouse wheel scrolls 54 points per notch. The position is clamped to the content height.
- Unity's thin scroll bar is gone (so there is nothing to aim at). A 7-point rounded indicator shows while the view moves and fades out after about a second. The bottom parchment fade stays.
- Each scroll view registers its rectangle as UI, so a drag that starts on a panel never pans the map under it.
- No overscroll rubber band (clamped hard).
- Checked on Windows with real mouse press-drag-release and wheel events (battle select, tap-through to the briefing). Not checked on a phone: real multi-finger input, how the glide feels under a thumb (decay constants in the file are the knobs), touch starting at the screen edge.

## 8. Menu screens: no map, full-bleed backdrop (PR design/title-clean, 2026-12-04)

TestFlight build 15 showed hex outlines under the title art and the art boxed inside the safe area. Now, on Title (with Settings, Credits, How to play), Battle select, Side select, Leaderboard and Account, the map camera is switched off (nothing of the board, table or units is drawn) and the painted backdrop is drawn across the whole window, under the notch and home bar; panels stay inside the safe area. Checked on a 932x430 Windows window with `-safe-insets=47,0,47,21`. The result screen still shows the board behind its panel, on purpose. Not checked on a real notched phone.

## 9. In-game Manual (PR design/manual, 2026-12-05)
A paged overlay (8 pages: goal and turn, map and units, orders, combat, what beats what, terrain, morale, scoring) opened from the title (How to play), Settings (Manual) and a "?" button in battle. Previous / Contents / Next / Close, native-feel scrolling per page, Escape closes, modal (nothing underneath reacts). Text comes from `ManualContent` and the string table (`manual.*`); pages 5 and 6 are placeholders until the rules-generated content lands, and only `ManualContent` needs to change to bind it. The old How-to-play page was removed. The Foe button moved down one slot to make room for "?". No swipe between pages yet. Not seen on a phone.

## 11. Choosing the attack hex (PR design/attack-path, 2026-12-06)
Tapping an enemy that can be struck from more than one hex now lights those hexes (blue; the usual one brighter and marked "(usual)"), each labelled Front, Flank or Rear with its movement cost (`Tactics.AttackApproaches`). Tap a lit hex to attack from there; tap the enemy again for the usual way; tap anything else to cancel. An enemy with one approach is attacked at once, as before. The preview text names the chosen approach. `SameOrder` compares the chosen hex so a second tap confirms. Facing is judged now, as the Core note warns. Checked on Windows at 932x430 (Cannae, Numidian cavalry); not checked: label readability at phone zoom, rear and flank cases, Charge, and a phone.
## 10. Turn-order strip (PR design/turn-order, 2026-12-06)
Per `turn-order.md` phase 1: a strip of chips across the top of the battle screen (icon, side tint, number; own side thick border, enemy thin, so side is not by colour alone), a number on every token, routing units dimmed, and during the replay the acting formation gets an enlarged yellow-bordered chip and a pulsing token number while finished ones fade. Tap a chip to select (own) or inspect (enemy) and centre; drag or wheel to scroll the strip. Core: `TurnOrder.Nominal` (read-only, wraps `InitiativeOrder`; golden tests unchanged). The nominal order ignores the friendly-column deferral. Manual page 1 says the sides alternate "as the top strip shows". Not seen on a phone; the large-text and portrait layouts are checked below in the PR.

## 12. Generals UI, step 7 (PR design/generals-ui-build, 2026-12-06)
Built on the generals Core: a General button on the side-select row opens a "Choose your general" overlay (Classic first, RANKED; each general with era, home battle, Always / Once effect lines built from the ModifierSet by `GeneralText`; a general that is not free shows locked, coming soon, and cannot be picked; shop, trials and prices are not built). The choice is remembered. The briefing says Ranked or Unranked and the enemy general for each side (`GeneralPicker.PickAi`). In battle a General button in the top row (only with a general) opens the ability panel: passive, ability text, Ready / Queued / Used; Use this turn, Choose a formation (own or enemy as the ability needs), Take back. Queued shows "General*" on the button, used is greyed. Games with a general are not submitted to the online boards (they would count as Classic); the result screen says unranked, personal best only. Save and resume pass the catalog. Checked on Windows at 932x430 with Hannibal at Cannae (pick, ranked wording, AI line, panel, queue); not checked: targeted abilities, Used state, the result line, large text, a phone.

## 14. Generals shop, MOCK ONLY (PR design/generals-shop-mock, 2026-12-06)
Fake-data screens for the generals shop: general of the week (explicit list, 7-day rule from generals.md 6.3), era bundles and an all-generals bundle with "you own N of M", per-general Try free (1 battle) and Buy, Restore purchases, Reset mock. The roster is the era-neutral 16 of generals.md v2 3.1; generals whose era has no battle yet show "Coming with the <era> pack" (the selling rule). Everything is in `ShopMock` / `BattleViewShop` behind `ShopMock.Enabled` (editor, development builds, or the command-line flag -shop-mock; off in release builds), a red banner says it is fake on every screen, and prices, owned and trial flags live only in PlayerPrefs "mock.*". Entry: "Shop (mock)" in the general picker, and a Restore purchases row in Settings. A trial does not start a real battle (paid generals are not in generals.json yet). No store code. Checked on Windows at 932x430 with -shop-mock; not checked: Buy, Try free and Restore presses, portrait, large text, a phone.
## 13. Large-text and phone-size recheck (PR design/a11y-recheck, 2026-12-06)
Checked the turn-order strip, the attack-hex picker code paths, the general picker and a Mohacs fight at 844x390 and 390x844 with text 1.25x, and colour-blind mode (orange and blue chips, thick own-side border). Fixed: the portrait side-select screen was a two-column layout that clipped the side cards and hid the difficulty and Back buttons, now one column; the status line wrapped to three clipped lines in portrait (shorter text and the full width during the replay); Speed and Skip were clipped in a narrow replay bar (short labels); the zoom column lost the "?" button on a short landscape screen (buttons shrink to fit); the strip label overlapped the first chip at large text; battle select uses more of the width in portrait. Still tight: at large text in portrait the briefing text on side select shows two lines in a scroll box; the title version label is clipped by a few pixels. Not seen on a phone.

## 16. Phase B map UI (PR design/phase-b-map, 2026-12-06)
Reserve (reinforcement) tokens are hidden until their arrival event, which shows them with a short pause; an "Arrives T4" marker sits on the hex they will enter. A locked unit says "Held to T3" under its counter; a line unit that is, or would be, in square says SQUARE (planning: holding with enemy horse within 3). Town (grey-brown blocks with houses), Works (earth banks with stakes) and Slope (olive hatch) have map art and tint. With Austerlitz in the napoleonic pack the Napoleonic section shows the battle under a "Napoleonic pack" label and the coming-soon card steps aside. Checked on Windows at 932x430 (Austerlitz fight); not checked: the arrival marker on screen, large text, a phone.
## 15. Phase B in the UI (PR design/phase-b-ui, 2026-12-06)
Manual: the matchup tables now include the line profile (9 x 9; narrow screens show letters, 2-letter heads without wrapping, and a key); new page 11 "Napoleonic: line and square" with live tokens (volley strength, the square trait text, town fire defence). A vector icon for line infantry (musket over a rank of men). Battle select: the Napoleonic locked "coming soon" card already existed; its blurb now mentions square and fortified towns. Not done: tiles and colours for Town, Works and Slope, reserve tokens and arrival markers, the square and locked-unit badges (listed in era-phase-b-notes.md section 4). No battle data added. Not seen on a phone.

## 17. Counters v2 (PR design/counters-v2, 2026-12-10)
Every counter now carries a light painted plate with an ink rim under a dark ink unit icon (no white glyph), so the icon reads on any side colour and in colour-blind mode. The turn-order strip keeps the white icons on side-coloured chips. Screenshot: `screens/counters-v2-mohacs.png`. Not done from the plan: class stripe, bevel and shadow depth, terrain silhouettes, motion. Not seen on a phone.

## 18. Cavalry dust (PR design/dust, 2026-12-10)
Mounted units kick up a small tan dust cloud behind them while they move in the replay (same pooled puffs as the gunsmoke, at most 12 live, off under Reduce motion). Built on counters v2. Compiled and tests pass; not seen live in a replay frame, and not on a phone.

## 20. Bundled fonts (PR design/fonts, 2026-12-12)
Cinzel (titles) and EB Garamond (body), both SIL Open Font License 1.1, from the Google Fonts repository, in `Assets/Game/Resources/Fonts` with their licence texts (`OFL-*.txt.bytes`). Variable fonts at their default weight (Unity does not use the weight axis), bold is synthesised. If a file is missing the old operating-system serif is used. Credits text names both fonts. Garamond has a smaller x-height than Georgia, so body text looks about a tenth smaller at the same size; revisit sizes if it reads small on a phone. Not seen on a phone or on Android/iOS (the fonts are bundled, so they should match).

## 21. General portraits (PR design/portraits, 2026-12-12)
Sixteen painted bust portraits (generals.md v2 roster, era-neutral) in `Resources/Generals/Portraits`, shown in the general picker beside each general (72 pt, ink border). Style: hand-painted gouache bust on parchment, invented faces, period dress only. The shop mock and the ability panel do not show them yet. Not seen on a phone; dress and accuracy review pending (see ai-art-log.md).

## 19. Painted ground (PR design/terrain-paint, 2026-12-12)
The battle map keeps its code-made colours but now takes its brush texture from six FLUX-painted gouache textures (plain, forest, hill, water, marsh, parchment), seamless by mirroring, luminance only, strengths in `ArtKitPaint.cs`. Checked on Windows at 932x430 (Mohacs, Austerlitz, Cannae). Not checked: low-end phone memory (6 x 256 KB), phone.

## 22. Overflow fixes from phone screenshots (PR design/overflow-fixes, 2026-12-17)
- Manual matchup tables: compact mode is now decided by measuring each heading and rating word against its column, and the compact font shrinks until every heading and row label fits (no wrapping or overlap at 1.0x or 1.5x); the long table scrolls above the pinned Prev/Contents/Next/Close row; the manual title is smaller on narrow screens.
- Battle briefing: everything scrolls (briefing text, picture, side cards, general note) and the controls (General, difficulty, Back) are pinned at the bottom; on a narrow screen they take two rows so nothing is cut at large text; the title is smaller in portrait.
- Battle select: cards use the klein briefing paintings (wide; stacked above the text on narrow screens, left of it otherwise), a larger bold title, year and a Free or pack tag; era sections are a plain banner bar instead of the tiny era card; Menu stays pinned.
- Checked at 390x844 (1.0x and 1.5x) and 844x390: screens in `screens/ov_*.png`. Not checked on a real phone; other screens were not scanned beyond these.

## 11. Turn-order strip, second pass (design/turn-strip-v2, 2026-12-17)
Stage 0 of `unit-turn-plan.md` (phase 1 of `turn-order.md`) was already on main from section 10; this pass closes the gaps against the section 8 mockup. Added: a divider label before each initiative class (Cavalry, Archers, Infantry, Heavy; keys `turnorder.class.0` to `.3` in `en.txt`, the only locale file today, via `TurnOrder.ClassLabelKey`); enemy chips now have a dashed border and own chips a solid thick one, so side is told by pattern as well as colour (`accessibility.md`); the selected or inspected formation's chip gets a white outline; the acting-chip and token-number pulses stop when Reduce motion is on (they stay lit instead). At large text the divider width grows with the text scale and the strip scrolls, it does not shrink. Core change is one pure string helper; `Resolve`, golden tests, saves and leaderboards are untouched. New screenshot mode `-shot-mode order`. Tests: `TurnOrderTests` (Core) and `TurnStripTests` (Unity edit mode). Not seen on a phone.

## 22. Unit-turn command screen (PR design/unit-turn-ui, 2026-12-17)
Stage 4 of `unit-turn-plan.md`: the battle screen for a `turnMode: "unit-turn"` battle (core: `BattleSession.StartRound / GetActor / TryIssueActivation / EndRound / AutoPlayRound`). Classic is untouched: every new path starts with `if (UnitTurn)`, and the new code lives in `BattleViewUnitTurn.cs`, `BattleViewUnitTurnShots.cs` and `UnitTurnUi.cs` (the pure parts, tested in `UnitTurnUiTests.cs`). No battle ships with the mode yet, so it is exercised by an in-code demo battle (`UnitTurnUi.DemoBattle()`, 9 formations a side, hill and wood) behind `-shots out -shot-mode unit-turn`. No Core rules were changed; no Core accessor was added (`State.RoundQueue/RoundPos/Waited` are already public).

**The round, as the player sees it.**
1. After Begin battle (and after each round summary) nothing acts yet: the top-right button says **Start round**, the general's ability button is live, the strip shows the nominal order. Pressing Start round opens the round; from then on the ability button is greyed (tapping it says why). This is the only way the ability can be chosen in time: `TryUseAbility` is refused once the round is open, and `GetActor()` opens the round.
2. The computer's formations that come first play back (the existing replay: pause, next, 1x/2x/4x, skip), then the camera centres on **the formation to act**: it has a pulsing ring (steady under Reduce motion), its reach is lit and enemies it can hit are ringed red, as for a selected formation in Classic.
3. The player taps a hex or an enemy, or uses the order row: **Skip** (hold), **Wait**, **Defend**, **Charge**, **Withdraw**, **Rally**. Every order is previewed first (arrow, ghost, a sentence), because it happens at once; Confirm, or tapping the same spot again, executes it. Cancel / Esc / Ctrl+Z clear the preview: that is the whole of undo, and it ends at Confirm.
4. The order plays back, then the computer's activations up to the next player slot, then the next formation is ringed. A friendly formation that is not up cannot be selected (a tap says when it acts).
5. When the queue is empty the round ends (morale, objectives), the "Round N: what happened" card opens (same card as Classic, same Show buttons, **Replay round** instead of Replay turn) and the next round waits for Start round.

**Controls.** *Auto the rest* (top right while a round is open, asks first) lets the computer order every remaining player formation, plays it back and ends the round. *Fast* (right column, labelled "Fast ON" when on, so not colour alone) skips the animations of every playback; the replay bar still has Skip. The status line is "Round 3 of 8: S Guard to act"; the round counter replaces the turn counter everywhere in this mode. The first-battle tips are off in this mode (they teach Classic planning). Scores of unit-turn battles are not posted (boards are not keyed by mode yet).

**Queue strip = live queue.** Same widget as the Classic initiative strip, fed from `State.RoundQueue` instead of the nominal order: finished chips are dimmed and carry a drawn **tick**; a formation that waited shows once, at its new place, with a drawn **pause mark**; the one to act has a white bracket and the pulsing frame; numbers on the chips and the tokens count what is left. During a playback the chip of the activation being played is the current one. Tapping a chip only centres the map on it.

**Save and resume.** A unit-turn battle saves after the round opens and after every player activation (SaveData v3, the player's activations only; the computer's are recomputed). Resuming mid-round rebuilds the session, does not replay anything on screen, and rings the formation to act; resuming between rounds waits at Start round (the ability is still to choose). The menu's Resume line says "round N". `ScreenShot` file 7 is a resume made in memory (`ToSave().ToJson()` then `FromSave`).

**Reduce motion and large text.** Under Reduce motion the ring, the strip frame and the token number are steady; shaking, lunging and dust are off as before; the camera still eases (as in Classic). With `-text-scale=1.25` the order row, status line and strip fit at 932x430 (see the screens). Details in `accessibility.md`.

**Screens** (Windows build, 932x430, demo battle): `screens/unit-turn-1-ready.png` (Start round, ability button, nominal queue), `-2-your-move` (ring, reach, order row), `-3-preview`, `-4-playback` (a hit mid-playback), `-5-next-actor` (ticks, next formation), `-6-waited` (waiter moved, marked), `-7-resumed` (mid-round, from a v3 save), `-8-summary`; and the same eight with `unit-turn-large-text-` (`-text-scale=1.25`) and `unit-turn-reduce-motion-` (`-reduce-motion`) prefixes, all in `docs/design/screens/`. Command: `Refought.exe -screen-fullscreen 0 -screen-width 932 -screen-height 430 -shots out -shot-mode unit-turn -side 0 -seed 7`.

**One card, two modes.** The view loads the catalog with `includeUnitTurn: true` and keeps the unit-turn entries (`CatalogEntry.IsUnitTurn`, `BaseId`; today `vienna_unit` and `waterloo_unit`) out of the battle-select list and the leaderboard picker: one card per battle. The briefing of a battle that has a variant shows a switch at the top of the side column, "Mode: Classic (tap for Unit turn)" / "Mode: Unit turn (tap for Classic)"; the choice is kept while the player picks other cards, and a unit-turn save resumes by its own battle id. Score submissions carry `TurnMode` from the battle definition and a unit-turn result is not posted (`ScoreSubmission.CanPostOnline`). Screens: `vienna-s0-briefing-classic.png`, `vienna-s0-briefing-unit-turn.png` (`-shot-mode mode-toggle -battle vienna`).

**Not tested:** a real phone (touch targets are 44 pt buttons as elsewhere, nothing was tapped on a device), a screen reader, a full 40-formation battle (Cannae-size rounds: the queue strip scrolls as in Classic; the pacing of a long round is only as good as Auto the rest and Fast), and the shipped Vienna/Waterloo unit variants (another agent is adding them).

## 23. Painted unit art in the info bar (PR design/unit-art, 2026-12-18)
Per `unit-art-plan.md` recommendation: one painted picture per unit type (nine: infantry, heavy, cavalry, archers, musketeers, pike and shot, artillery, horse archers, line) shown beside the selected unit details in the bottom bar, shared by both sides; counters and the turn strip keep the vector icons. Checked at 932x430 (Thermopylae infantry). Not yet in the Manual or briefing; not seen on a phone.

## 24. Portraits in the ability panel and shop mock (PR design/art-more, 2026-12-19)
The general portraits now also show in the in-battle ability panel (beside the name) and on the shop mock cards. Checked the ability panel (Hannibal) at 932x430; the shop mock cards were not looked at. Still open for art: era-specific unit pictures, unit pictures in the Manual and briefing, a better Frederick portrait.

## 25. Unit pictures in the Manual
The "What beats what" page opens with a grid of the nine painted unit pictures and their names (built from `RulesReference.Units()`, so new profiles appear). Rows balance (5+4 at 932x430). Checked on Windows at 932x430 only (`screens/manual-unit-gallery.png`); not on a phone, not at 1.5x text.

## 26. Era-specific unit pictures
Eight new pictures (medieval infantry, heavy, cavalry, ranged; Napoleonic cavalry, artillery; early-modern cavalry, janissary infantry). `UnitArt(id, class, era)` looks for `Units/<era>_<id>` first, then the general picture; the info bar passes the battle era. Seen: Waterloo cuirassiers in the info bar. Not looked at: medieval and early-modern battles. The Manual grid stays generic.

## 26a. Per-side sets (follow-up to 26)
Early-modern pictures were Ottoman, but used for all of Vienna. They are now `ottoman_*` (used for any side whose name contains "Ottoman") and new European `earlymodern_*` (winged hussar-style cavalry, halberdiers) for other sides. `BattleView.ArtSet(side)`.

## 27. More era pictures
Napoleonic skirmishers (`napoleonic_ranged`), medieval bombard (`medieval_artillery`), 16th-century culverin (`earlymodern_artillery`). Picked up by the existing era lookup; not yet seen in the game.

## 28. Elephants, Parthians and an elephant icon
Pictures: `elephants` (general, ancient), `parthian_horse_archers`, `parthian_cavalry` (cataphracts), the last two used for any side whose name contains "Parthia" (`ArtSet`). New counter icon index 9 (`ArtKit`, id "elephants": body, head with raised trunk and tusk, four legs, tower), checked as a flat render only, not on a counter in the game because the elephants profile is in a different PR. The token glyph "E" for colour-blind mode is in the elephants branch.

## 31. Unit pictures on the briefing
Under each side card on the briefing: a wrapped row of the painted pictures for the kinds of formation that side fields (era and faction sets apply), with names. Seen on Windows at 932x430 for Waterloo (`screens/briefing-unit-pictures.png`; the name capitalisation was fixed after that screenshot). Not seen on a phone or at 1.5x text, or for the second side card (scrolled below).

## 30. Frederick portrait redo
`Resources/Generals/Portraits/frederick.jpg` replaced: middle-aged, tricorn, blue coat with red facings and star. Epaulettes likely anachronistic for the 1750s; flag for the owner dress review.
## 29. Zama and Carrhae briefing paintings
`Resources/Art/zama.jpg`, `carrhae.jpg` (klein, same crop as the other briefings). The select screen and briefing pick them up by battle id; `_unit` variants have no own picture (same as the other unit-turn entries).
