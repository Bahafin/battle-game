# Era engine, Phase C: build notes (walls, gate, breach; Constantinople)

Status: built on branch `battle/constantinople`, 2026-12-08. Implements the Core part of Phase C of `era-engine-extensions.md` and the Constantinople battle. Unity: three terrain colours in `ArtKit` and one `EraCatalog` line, nothing else.

## 1. Ancient battles unchanged; the others unchanged by construction

`GoldenTests` (576 seeded runs, the four ancient battles) pass bit-identical; no golden data was re-recorded. Mohács, Vienna, Austerlitz and Waterloo have no golden test and were not re-run against main: they are unchanged by construction (no wall terrain, no `holdsPosition`, no event `units`). Every new rule is gated on a terrain no old battle has (`#`, `G`, `X`), a field they do not set (`holdsPosition`, event `units`), or a wall under gun fire. The fingerprint only grows (`|M...`) once a wall hex has been hit.

## 2. What was built, and what was left out

| Area | Change |
|---|---|
| Terrain | `Wall` (`#`), `Gate` (`G`), `Breach` (`X`). Foot pays `TerrainRules.Escalade` (99), more than any unit's movement points, so the existing "one free first step" rule in `Pathfinder` gives an escalade with no pathfinder change; horse and guns cannot enter (`Impassable`). Melee/fire defence: Wall 200/175, Gate 150/150, Breach 125/125; Breach costs 4/8/6 like works. |
| Map state | `BattleMap` copies the terrain array (the design doc's trap: a breach must not edit the `BattleDefinition`), counts gun hits per wall hex, and appends changes to `BattleState.Fingerprint` only after one has happened. |
| Breaches | A gun strike on a unit standing on a wall hex is one hit; 6 hits on a wall, 4 on a gate, leave rubble (`BattleMap.WallBreachHits`, `GateBreachHits`). Arrows and volleys do not count, works (a stockade) do not break. This replaced the doc's scripted `setTerrain` events: the guns are the player's lever, and nothing is scripted to fall. |
| Events | `events[].units` (list of unit ids): the morale change applies only to them (Giustiniani). Validator: ids must exist, units need a morale change. |
| AI | `units[].holdsPosition`: the computer never moves the unit, but it still fights from where it stands (proxies and auto-orders go through the same code). Without it the AI's "move toward the nearest enemy" fallback walks defenders off a wall. |
| Reserves | `ArrivalHex` never puts a reinforcement on a wall or gate hex; the validator rejects a reserve whose entry hex is within 2 of one. |
| Manual | `RulesReference` says "Cannot enter wall." for horse and guns, adds the escalade and breach rules to the terrain table, `manual-tables.json` regenerated. |
| Not built | `setTerrain` events, the Kerkoporta, naval and boom rules, a separate bombard profile (Urban's gun is an `artillery` unit with quality 125 and few men), a siege mini-system. |

## 3. Balance (Constantinople, 200 runs per cell, seeds 1-200)

See the PR description for the table. Levers used, in order: strengths (defenders 7,350 kept inside the sources' range; Ottomans scaled down to 10,000), the mobile reserve (holding units are a stockade trio plus the wall and gun units; refilling needs Move orders, which turtle and counter never give), Giustiniani's morale event, `aiDamagePercent` (Ottoman 110, defenders 85). The window is narrow: a 2 per cent change in the defenders' strength moves the greedy defender result by about 10 points.

## 4. For the design lead (nothing here was touched beyond three colours)

1. Wall, gate and breach need tile art and a tower or gate overlay. `ArtKit.TerrainColor` has placeholder colours (`WallC`, `GateC`, `BreachC`).
2. The map texture is painted once from the definition. A breach changes terrain mid-battle, so the hex must be repainted (or an overlay drawn) when a `Message` event "opens a breach at <hex>" arrives; `state.Map.TerrainAt` has the live value.
3. `holdsPosition` is not shown anywhere; a "holds its ground" badge on those tokens would help a player who takes the defenders and sees nothing march out.
4. Strings: the briefing, history and event texts come from the battle file; side names are "Defenders of the city" and "Ottoman army".

## 5. Open points for the owner

- `holdsPosition` also applies to the balance proxies and to a human player's auto-orders (not to a player's own orders). Defender proxy numbers for Constantinople are measured with the held units pinned, which is not how Vienna and Waterloo were measured.
- Any gun strike on a unit standing on a wall or gate hex counts as a breach hit, including the defenders' own guns shooting Ottomans who climbed a wall. Limiting it to the besiegers' guns is a one-line change.
- Unity EditMode and UnityView tests were not run locally (only `dotnet test`); Phase B added terrain ids the same way and its UnityView tests passed.

## 6. Unity art pass (branch `ui/phase-c-art`)

Done in the view only; Core rules and battle JSON are untouched.

- **Tiles.** `ArtKitWalls.cs` paints wall, gate and breach hexes into the map texture with the hex-graphics autotile rule: a stone bar from the centre to each connected wall, gate or breach neighbour (`ArtKit.WallMask`), a square tower at the centre, a timber door on the gate, rubble on the breach. Joins are drawn in three passes (outlines, fills, centres) so neighbouring bars meet cleanly. A counter covers the middle 0.6 of the hex and a wall hex is nearly always occupied, so each type also differs in the ring a counter leaves visible: grey bars with a battlement dash, brown timber bars on a gate, short broken bars among scattered blocks on a breach. The stockade (`Works`) is now a brown earth bank with two rows of pointed stakes, so it does not read as the grey wall.
- **Breach cue.** `BattleViewPhaseC.cs`. The replay holds the log's "opens a breach" event until the shot that did it (the breach message comes just before the `Attacked` event), then moves the camera to the hex and paints a hex-shaped overlay made by `ArtKit.BuildHexTile` (no texture read-back, the map is not rebuilt) with a dust puff, a "Breach!" float and a short pop. `SyncBreaches` draws any breach the live map has that the replay did not show (a resumed save, a skipped replay).
- **Holds position.** A "HOLDS" badge (`badge.holds`) on units with `holdsPosition`, in the same slot as SQUARE and Held. Held and SQUARE win over it, and a player's own pending move order hides it, because the flag binds the computer only.
- **Select screens.** Era cards (`era_<era>.png`) beside the section headers and battle thumbnails (`thumb_<id>.png`) on the battle cards, loaded with `Resources.Load` through the existing art loader. A missing image gives the old text card (Constantinople has no thumbnail yet). There is no separate era-select screen; the era sections of the battle-select screen are it.
- **Screenshots.** `-shot-mode select` and `-shot-mode breach` (ShotOptions) save the select screen at four scroll positions, and a wall hex before, during and after a forced breach.
