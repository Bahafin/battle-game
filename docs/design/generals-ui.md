# Generals: UI mockups (design lead, 2026-12-04)

Status: **mockups only, nothing built.** The owner has not approved the feature, the prices or the roster. Source: `generals.md` section 7. Prices, names and numbers in the pictures are samples. Portraits are placeholder silhouettes. Pictures are drawn by `tools/art/make_generals_mockups.ps1` at 932x430 (a landscape phone) and live in `generals-ui/`.

## 1. Choose your general  (`generals-ui/1-choose-general.png`)
Where: after the side is chosen, before Deploy (briefing flow). A row of cards that scrolls sideways (native-feel scroll from PR 20; this one scrolls horizontally, so `TouchScroll` needs a horizontal twin before it can be built).
- First card is always **No general (Classic)**, selected by default, with a green **RANKED** badge. Picking any general changes the footer to the amber **UNRANKED** wording (section 4).
- Card: portrait, name, side and "Home: Cannae" line, **Always:** (the passive) and **Once:** (the ability), both in plain words with numbers. Home star bonus line ("Home battle: +3 morale") on the card of a general whose home is this battle and side.
- States: **Free** (green badge), **Locked** (dimmed portrait, padlock, store price in an amber pill, then **Try free** and **Buy** buttons), **Trial used** (same, without Try free), **Owned** (no badge). The price is the store's localised string, never hard-coded.
- Footer: Restore purchases (left), Back, Deploy (primary). Deploy is enabled for a locked general only when the trial is armed.
- Layout rules: card 196 pt wide, 4 visible on a 932 pt screen, 3 on 667 pt; the next card is always partly visible so the row reads as scrollable. Buttons keep the 44 pt minimum on a phone (the picture is drawn smaller than that for room: `Try free` / `Buy` become full-width stacked buttons when the card is under 190 pt).

```
+--------------------------------------------------------------+
|                    Choose your general                       |
|        Battle of Cannae, Rome  -  scrolls sideways           |
| [SELECTED]                                                   |
| +---------+ +---------+ +---------+ +---------+  >           |
| | portrait| | portrait| | portrait| | portrait|              |
| | No      | | Aemilius| | Hannibal| | Scipio  |              |
| | general | | Paullus | |  (lock) | |  (lock) |              |
| | Classic | | always..| | always..| | always..|              |
| | [RANKED]| | [FREE]  | | $2.99   | | $1.99   |              |
| |         | |         | |Try  Buy | |Try  Buy |              |
| +---------+ +---------+ +---------+ +---------+              |
| [Restore purchases]  Classic: ranked   [< Back]  [Deploy]   |
+--------------------------------------------------------------+
```

## 2. Ability button in battle  (`generals-ui/2-ability-button.png`)
A fixed button in the right-hand HUD column, under End turn: a 34 pt portrait chip, the ability name, a status line. It exists only when a general is chosen. Four states, each readable without colour (text changes too):
1. **Ready**: gold. "tap to use". Once per battle.
2. **Aiming** (abilities that need a target): orange outline, "pick a formation". Valid targets get the same blue ring as order targets; Cancel shown. Tapping elsewhere does nothing.
3. **Queued**: green. "Undo before End Turn". Tapping the button takes it back; it is part of the turn's orders and shows in the order list.
4. **Used**: grey, "Used turn 4". Never hidden, so nobody wonders where it went.
The effect text sits in the unit/summary area in words ("Flank and rear attacks +20% this turn"). After the turn resolves, the summary gets one line: "Hannibal: The jaws close". On the narrow summary layout the button collapses to the portrait chip with the name under it (44 pt square minimum).

## 3. Restore purchases in Settings  (`generals-ui/3-settings-restore.png`)
A "Purchases" group at the bottom of Settings with one full-width **Restore purchases** row and two small explanation lines. Result is a toast and a line under the row: "Restored 3 purchases" or "Nothing to restore for this account." A second copy sits at the bottom of the general picker (section 1). Apple requires a visible restore control for non-consumables.

## 4. Ranked and unranked wording  (`generals-ui/4-labels-prebattle-result.png`)
- Pre-battle: two rows of equal size. **Classic: RANKED** "Your score counts on the leaderboard and your rank." **With a general: Hannibal  UNRANKED** "Personal best only, no leaderboard." Neither is styled as the better choice; the default is Classic, tapping the second row opens the picker.
- Result: Classic shows the existing result with a green RANKED badge and the leaderboard button. A general result shows "with Hannibal", an amber **UNRANKED: personal best** badge, "Your best with Hannibal: 74", a line pointing at Classic ("play with no general to rank"), and **no leaderboard or share-to-board button** (Share text stays).
- Career rank counts Classic results only (section 4 of `generals.md`); the result screen says so once, in the small print, the first time.
- Words to use everywhere: "Classic" and "With a general", never "Standard" or "Pro". "General" as a rank name collides with this feature; rename the rank (generals.md) before building.

## 5. Other screens
- Battle select: a small portrait of the last-used general in the corner of the briefing's Start button. No store prompts there.
- After a defeat with a locked general available: at most one quiet line, "Try Scipio free next time", once per session. The owner decides (Q in `generals.md` section 9).
- Accessibility: every badge is text, locks have a text label ("Locked"), ability effects are text, targets use a ring plus an arrow at the target and not colour alone (`accessibility.md`).

## 6. What I could not decide or check
- Portraits: not made. They need an owner-approved art route (the Cloudflare FLUX route is already approved for painted art); historical figures with no film likenesses, Persians without the *300* caricature (as `generals.md` warns).
- The horizontal scroll for the card row is new work on top of the PR 20 scroll helper.
- Nothing here was tested on a phone, and nothing exists in the game yet.
