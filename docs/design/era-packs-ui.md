# Era packs: UI plan (design lead, 2026-12-04)

Status: **plan only, no code.** The game is no longer ancient-only: Constantinople 1453, Mohacs 1526, Vienna 1683, Austerlitz 1805, Waterloo 1815 and more. The engine plan (musketeers, artillery, walls, squares) is separate and still coming; this note covers presentation. Name and icon are era-neutral (`icon-concepts-neutral/`). The title backdrop is already neutral (PR "Era-neutral title backdrop"); the per-battle painted briefings stay.

## 1. Grouping battles by era

Today the battle select is one flat list and `index.json` has one `pack` string per battle (`free`, `ancient`). Proposal: keep **`pack` as the thing that is sold**, and add a separate **`era` field for grouping and the label**. A pack can span eras later and an era can be split over packs, so they should not be the same word.

| Era (shown as a header) | Years | Battles today / planned | Pack (sold) |
|---|---|---|---|
| Ancient | to 500 AD | Cannae (free), Thermopylae, Marathon, Leuctra | free + `ancient` |
| Medieval and Ottoman | 500-1500 | Constantinople 1453 | `medieval` |
| Early Modern | 1500-1789 | Mohacs 1526, Vienna 1683 | `earlymodern` |
| Napoleonic | 1789-1830 | Austerlitz 1805, Waterloo 1815 | `napoleonic` |

Battle select (landscape phone): era **chips** across the top of the panel (Ancient, Medieval, Early Modern, Napoleonic), the active era's cards underneath in the same native-scroll list as now. Chips rather than one long list because about five or six cards is the limit before a list stops feeling native, and the era is the first thing a player chooses. Portrait: the chips scroll sideways. Each chip carries a text count ("2 of 3 owned"), never colour alone. Inside an era, sort by year. The free battle is first overall and labelled **Free**. "Resume" stays on the title.

```
+--------------------------------------------------------------+
|                       Choose a battle                        |
| [Ancient 4] [Medieval 1] [Early Modern 2] [Napoleonic 2]     |
| +----------------------------------------------------------+ |
| | Battle of Mohacs  1526   [Early Modern pack]   (locked)  | |
| | Hungary against the Ottoman Empire ...                   | |
| +----------------------------------------------------------+ |
| | Siege of Vienna   1683   [Early Modern pack]   (locked)  | |
| +----------------------------------------------------------+ |
| [< Menu]                                                     |
+--------------------------------------------------------------+
```

## 2. Pack labels and locks
- Label on every card: `[Free]` or `[<Era> pack]`. Today `PackLabel` capitalises the id ("Ancient pack"); it should read a display name from the data.
- A locked card is fully visible (briefing text and picture) with a padlock and the store price; tapping opens the briefing with **Try / Buy** at the bottom, as for generals (`generals-ui.md`). Never hide the content.
- Packs are bought one by one, with **Restore purchases** in Settings (same row as `generals-ui.md`). A "complete collection" bundle is the owner's pricing call; the UI only needs a bundle row at the end of the list.
- No store text on the battlefield or after a defeat.
- A pack's unit types appear only in its own battles, so a free battle never shows a musket.

## 3. Unit token icons needed

Today `ArtKit.IconMaterial(UnitType)` draws four vector icons (shield for infantry and heavy, horseshoe, arrow) on a wooden counter with a side-colour ring. The list below is what is needed. I will draw them as vector art in the same style once the engine plan fixes the unit list. Each must read at 44 pt and 32 px, in colour-blind mode and in both side colours.

| Icon | For | Notes |
|---|---|---|
| Musket (long gun with a short stock) | Musketeers, line infantry | Must not look like the arrow. Diagonal, barrel up. |
| Pike (long staff, tip up) | Pikemen | Differs from the musket by no stock and a vertical line. |
| Pike-and-shot pair | Mixed 16th-17th c. formations | Only if the engine makes it one unit. |
| Skirmisher (scattered dots and one gun) | Skirmishers, light infantry | Also fits ancient javelin skirmishers. |
| Cannon (barrel on a wheel) | Field artillery | Plus a **range ring** on the map to show reach (not an icon). |
| Siege gun (big barrel, no wheel) | Bombards, siege artillery | 1453. |
| Square (hollow square of four dots) | Infantry in square | A **stance badge** on the infantry token, not a unit icon. |
| Lance (couched, horizontal) | Lancers, uhlans | Distinct from the horseshoe. |
| Sabre (curved) | Hussars, sipahi, light cavalry | Distinct from the ancient sword. |
| Wall, gate, tower | Fortification hexes | Terrain art on the painted map (stone, crenellations) plus a breach marker. |
| Star on the counter rim | Elite status (janissary, guard) | One shared overlay, not a new icon per unit. |
| Galley | Only if 1453 models the sea | Ask the engine plan; skip otherwise. |

Rules: one icon per tactical role, not per army (the army shows in the ring colour and the name). No icon relies on colour alone; stance and status are badges with a shape or letter. The How to play legend and colour-blind mode gain the new icons. Ancient archers and gunpowder shooters share the arrow today, so the musket icon is needed before any gunpowder battle ships.

## 4. Gunpowder smoke and fire effects budget

The game measured 4.7-6 ms average per frame on an i5-7200U with HD 620 at 932x430 (`performance.md`), and phones are not faster than that floor. This is a ceiling to be measured, not a measurement:

| Effect | Approach | Budget |
|---|---|---|
| Musket volley | One smoke puff sprite per firing formation, 0.6 s, fade and drift. No per-musket particles. | at most 12 live |
| Cannon shot | One bigger puff, a short tracer line to the target, a 3-frame muzzle flash | at most 4 live |
| Hits | The existing floating number, plus a brief dark ring on the target. No blood or body parts (age rating). | as today |
| Battlefield haze | One full-map translucent texture that thickens a little after each volley turn, capped at 25% opacity; units and arrows stay clear | 1 draw, no allocation |
| Siege fire | Two animated sprites per burning wall hex, no particles | at most 6 |
| Recoil | 0.2 s scale pulse on the token | free |

Constraints: pooled objects, no per-frame allocation (the garbage budget cut earlier must not regress); the existing **Reduce motion** setting turns puffs into a static mark on the token for a turn; smoke is drawn below the unit layer and never hides a unit, an arrow or a hex number; the order replay stays readable (the replay is the product). Pass mark before any gunpowder battle ships: p99 frame time under 12 ms at the 932x430 test window.

## 5. What this note does not decide
- Era and pack names, prices and the bundle (owner).
- The unit list and rules (the engine plan, `era-engine-extensions.md`, when it lands). A new role there adds to the icon list.
- Briefing art for the new battles: one FLUX picture each, logged in `ai-art-log.md`, same checks (no lettering, equipment sanity, no gore). Ottoman and Napoleonic dress are easy to get wrong, so check before store use.
- Nothing here was seen on a phone, and no code was written.

## 6. Built so far (2026-12-05, PR design/era-sections)
Owner decision: the Ancient era is free; later eras are paid. Battle select now shows an "Ancient era: free" section (all four battles labelled Free), then locked, non-pressable "coming soon" cards for Medieval and Ottoman and for Napoleonic, each under a header. `EraCatalog` maps the data's `pack` id to an era, and holds a `PromoBadge(packId)` slot (returns nothing yet) where a taster or promotion label will draw under the card. No purchase code, no unlock logic. Strings are in the table (`era.*`). Era chips (section 1) are not built: with one playable era there is nothing to switch between yet.
Not seen on a phone.

## 7. Gunpowder units, water, Mohacs (2026-12-05, PR design/era-ui)
Drawn: icons for musketeers, pike-and-shot, artillery and horse archers (the letter fallback is gone), a deep-water tile apart from the river, and a small smoke puff for firearm and gun shots (pooled, at most 12 live, off under Reduce motion). Battle select: Mohacs (pack medieval) sits in a "Medieval and Ottoman" section; the coming-soon card for an era disappears once it has a battle. The leaderboard screen says there is no board for a battle listed in `EraCatalog.HasOnlineBoards` (mohacs) instead of asking the service. The briefing has a scenario note ("Army sizes are scaled for play...") behind `EraCatalog.ShowScenarioNote`. Not seen on a phone.
