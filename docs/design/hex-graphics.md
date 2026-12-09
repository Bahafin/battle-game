# Tactia: how things look on the hex grid (units, terrain, walls, facing, morale, state)

Status: proposal v1, 2026-12-07, by the design lead. Art is made in code (SVG or procedural), no paid or AI-generated images, cost zero (owner decision, 2026-12-07: "artwise you are in charge"). Nothing here changes Core rules; it tells the Unity view what to draw and gives the battle sessions a vocabulary for units that are coming (siege weapons, ships, walls, cannon, squares).

Prototype: `tools/art/make_hex_sprites.py` writes `docs/design/hex-graphics/sprite-sheet.svg` (and `.png`) and `phone-size-test.svg` (and `.png`). Run `python tools/art/make_hex_sprites.py --png` to regenerate (the PNG step needs Edge or Chrome installed). The sheet is the visual spec; the C# in `ArtKit.cs` and `UnitToken.cs` should be brought toward it, not the other way round.

## 1. Ground rules (what every graphic is checked against)

1. **Read at 44 px.** A token is 0.6 hex radii across (`UnitToken.BodyRadius`), so at the phone zoom where a hex is about 70 px wide a token is about 44 px. Anything that matters must be legible at that size, one glance, no zooming. `phone-size-test.png` is the test: if a glyph is mush there, it is redrawn, not explained in text.
2. **Two cues for every meaning, and colour is never the only one** (`accessibility.md`). Side = colour **and** rim shape. Unit class = glyph **and** (where it matters) token behaviour. State = shape change **and** tone.
3. **One loud thing per hex.** Terrain is calm (low contrast, painted marks kept inside 80% of the hex); counters and orders are the loudest layer. A terrain mark never uses the side colours, and never sits darker than the counter outline.
4. **Era changes the glyph, not the counter.** The wooden counter, rim shape, strength arc, facing pip and state marks stay constant from 216 BC to 1815, so a player never relearns the board. Only the emblem inside changes (round shield, kite shield, musket, crossed bayonets).
5. **No gore, no text on the board** except the strength number and tiny state words that already exist. Anything that needs a word to be understood gets a better shape first.
6. **Everything is vector or procedural**, so one definition serves any resolution and the colour-blind palette is a parameter, not a second asset set.

## 2. The counter (the unit on a hex)

Geometry (flat-top hex of radius 1.0; the sheet uses 50 so multiply by 50):

| Part | Spec | Why |
|---|---|---|
| Body | radius 0.60. Side 0 round, side 1 hexagonal rim (flat-top hexagon of radius 0.63) | The second cue besides colour (already in `UnitToken`). Round vs six-sided survives greyscale (checked in sheet section 4) |
| Outline | ink 0.05, soft shadow offset bottom-right | Wooden-block weight, always readable on any terrain |
| Glyph | 0.78 of a 52-unit box, one colour, thick strokes (at least 4 of 52 units, so at least 2 px at 44 px) | Survives 44 px. No thin hatching, no fine detail |
| Glyph colour | chosen per side for contrast: ink on gold (7.3:1), parchment cream on red (4.9:1); colour-blind palette: ink on orange (7.7:1), cream on blue (4.7:1) | Computed by the script (printed on every run), target at least 4.5:1 |
| Strength arc | ring at radius 0.72, 0.07 thick, cream on a dark track, clockwise from north, proportion = current / starting strength | Reads "how much is left" without a number; the number pill stays for exact values (existing badge) |
| Facing pip | triangle on the rim, ink with cream edge, points at the edge the unit faces (6 directions) | Existing idea; sprite adds the cream edge so it shows on ink-dark terrain |
| Number pill | ink pill, cream digits, bottom of the token | Existing; keep at 15 pt minimum equivalent |

Side colours are the existing gold and red (`UnitToken.SideColors`) and the orange and blue colour-blind pair. The two side bodies differ by only 2.6:1 in luminance, so **shape is the real separator**; do not rely on the colour gap.

### 2.1 Glyph set (era-neutral counters, era-specific emblems)

Sprite sheet section 2. One glyph per role; era is expressed by swapping the emblem for the same role.

| Role (profile) | Ancient | Medieval | Early modern | Napoleonic |
|---|---|---|---|---|
| Infantry | round shield (`shield`) | kite shield (`kite`) | musket (`musket`) | crossed bayonets (`bayonets`) |
| Heavy infantry / pike | three pikes (`pike`) | `pike` | `pike` (pike-and-shot keeps pikes; a tiny flash dot is a later option) | n/a |
| Cavalry | horseshoe | horseshoe | horseshoe | horseshoe |
| Ranged / skirmishers | bow | bow | bow or musket | bow glyph reskinned as a single musket |
| Horse archers | bow over horseshoe | same | same | n/a |
| Artillery | n/a | bombard (cannon glyph) | `cannon` | `cannon` |
| Siege engine (future) | `trebuchet` | `trebuchet` | `cannon` | n/a |
| Ship (future) | `ship` | `ship` | `ship` | `ship` |
| Commander (future) | `banner` | `banner` | `banner` | `banner` |

Rules for adding a glyph: one idea, silhouette distinct from every existing glyph at 44 px (squint test against `phone-size-test.png`), no more than three strokes, no text. Existing code maps `UnitProfile.Id` to a glyph (`ProfileGlyph` letters M, P, A, K are fallbacks); the proposal is to replace the letters with these vector glyphs.

### 2.2 Squares, lines, columns

The engine has one unit per hex, so formation is a *state of the token*, not a different token.

- **Square** (`Square` trait, forms square when holding with enemy horse within 3 hexes): the counter gets eight short ink spikes around the rim ("hedgehog") and **loses its facing pip**, because a square has no front, no flank and no rear (and the rules give it exactly that: no flank, rear or charge bonus against it). It is drawn only while the engine reports the square is formed (`Combat.WouldSquare`), so the player sees the stance change when horse closes. Sprite sheet section 3 and the mini scene show it.
- **Line / column:** not shown as a different shape. Facing pip plus the strength arc carry it. If a later rule gives line vs column, use a pip width (wide pip = line, narrow = column), not a new token.
- **Pike block, phalanx:** the `pike` glyph already shows a block of three. No extra state.

### 2.3 Siege weapons, cannon, ships (future units)

- **Cannon (artillery):** the same counter with the cannon glyph, plus a faint **range fan**: when selected, hexes at range 1 to 3 get a tint that fades with distance (matches the "range 1-3 with falloff" rule). Firing is an event in the replay (smoke puff, one-hex flash), never a permanent mark.
- **Siege engine (trebuchet, ram, tower):** same counter, siege glyph. Because these are slow and fragile, a 2-pixel dark **ground bar** under the counter marks "cannot move and attack in the same turn" if the engine adds that trait (the artillery trait already has it). A ram or tower that must reach a wall uses a small wooden-hurdle strip along the edge it faces: only if the rules ever need to show "in contact with the wall".
- **Ships:** the engine has `Water` impassable and no ships ("naval action stays in the epilogue text"). If ships arrive, a ship is a normal counter with the `ship` glyph standing on a `Water` hex with a short white wake behind it, so it reads as "on water" even if the player ignores the glyph. A fleet that spans hexes is several counters, never a stretched sprite.
- **Commander:** the banner glyph on a counter, with a thin cream outer ring (one extra ring, no colour) so the leader can be found in a crowd.

## 3. State, morale, strength, selection

Morale and state are **the same dimension to the player**: how close is this unit to breaking. The engine has `Ready, Shaken, Routing, Destroyed, Fled, Reserve`. The board shows:

| What | How it looks | Notes |
|---|---|---|
| Healthy (morale high) | full-colour body | default |
| Wavering (morale falling, still Ready) | body desaturates **continuously** toward grey as morale drops (sheet: "Morale 70%") | analog cue, no extra symbol, so the board does not fill with marks |
| Shaken | body at 45% saturation **plus** a yellow "!" badge at upper left | two cues: tone and a shape. The badge is a fixed-size 19 px disc, so it is readable at 44 px. It replaces the tiny "SHAKEN" word as the primary cue; the word can stay as a tooltip |
| Routing | body at about 50% saturation, drawn at a 13 degree tilt, **dashed** rim, two chevrons trailing opposite to its old facing, pip removed | Tilt plus dashed rim reads as "not in formation". Chevrons show which way it flees |
| Reserve (off the map until a timed entry) | dashed empty ring with a ghosted glyph | Sits on the entry edge; no strength arc |
| Destroyed / Fled | no token; a one-turn dark X scorch on a dimmed hex, then nothing | Abstract casualties, no bodies (age rating) |
| Selected | yellow ring at 1.1x, token lifts | existing |
| Can be attacked | red dashed ring | dashed so it is not confused with the solid yellow ring in greyscale |
| Acting in the replay | number pulses yellow | existing |

Strength: arc plus number. Surrounded (a flag the engine already has): draw a small ink triangle ring of "pincers" on the open sides; not in the prototype, flagged for the first sprite pass after the owner approves.

Phone rule: no state may rely on text smaller than 15 pt. The prototype uses none for state.

## 4. Facing

Six facing directions = the six hex edges (N, NE, SE, S, SW, NW for flat-top). The **pip** sits on the rim at the facing edge. Rules:
- The pip is the only pointed thing on the counter, so it is read as "this way".
- On routing tokens it is replaced by trailing chevrons (it has no front).
- When a unit is attacked from its flank or rear, the replay can briefly tint the pip's opposite rim: the existing attack-position cue (Front, Flank, Rear) shown as a short arc on the struck side, not text.
- Flat-top hexes were chosen already (`HexLayout`); the six pip angles in the sheet are exact edge directions.

## 5. Terrain

All terrain is a painted hex with one calm motif; colours come from `ArtKit.cs` so the look does not change. Sheet section 1. The rule is **one motif, drawn in the middle 80%**, so the hex ink line stays the grid and a counter on top never loses its outline.

| Terrain | Motif | Era note |
|---|---|---|
| Open | grass ticks | none |
| Road | tan band with dashed edge, runs hex to hex | a Road hex across a River row reads as a bridge (the engine already treats it so) |
| Forest | clumps of round-topped trees | none |
| Hill | stacked contour arcs with short hatching | none |
| Slope (reverse slope) | down-slope hatching, crest line at the top, an arrowhead pointing downhill | the crest side is the top of the hex |
| River / ford | blue band across the hex with ripple marks | |
| Marsh | reeds and puddles | |
| Water | deeper blue, wave marks, no motif that looks walkable | impassable |
| Town | little houses with red roofs | the same houses in every era; church spire is a later variation |
| Works | row of stakes on a mound, ditch dotted underneath | trenches, palisades, the Constantinople moat line |

### 5.1 Walls, gates and breaches

The engine plan (`era-engine-extensions.md` 2.1) makes `Wall`, `Gate` and `Breach` whole-hex terrains, so they are drawn as **autotiled hexes**:
- A wall hex draws a stone bar from the hex centre to **each connected neighbour edge** (the neighbour mask is the bit set of directions whose neighbour is also a wall, gate or breach), with a square tower at the centre and a dashed crenellation line down the bar. A straight wall is two opposite bars; a corner is two adjacent ones; a free end is one bar. The sheet shows a straight vertical wall with a gate and a breach, and the mini scene a full wall line.
- **Gate:** the same bars, with a larger tower square and a wooden arch door. It reads "weak point" because it is the only brown thing on a grey wall.
- **Breach:** the tower is replaced by a ring of rubble blocks; bars remain on both sides so the wall's line is still readable. A breach created mid-battle is a **map state change**, so the view must redraw that hex on the turn it happens and play a short dust puff.
- Because a wall is a hex, units stand "on" it (escalade) and cannot be drawn to either side of it. For that reason the wall tile keeps the bar centred and leaves 20% of the hex free either side, so a counter on it is still readable.
- Mounted units and guns cannot enter a wall: the reachable-hex overlay (already a tint) simply skips it; no extra mark.
- If the engine later gets true **hex-edge walls** (the wall is between hexes, not in one), the same bar art is reused along the shared edge; that is why the bar is drawn centre to edge-midpoint.

### 5.2 Weather and smoke

Fog (Austerlitz) and powder smoke are screen effects only (a soft white veil at 0.25 alpha over the whole map, thicker near the fighting for smoke). They never change the counters' contrast: counters render above the veil.

## 6. Phone-size rules (summary of the checks)

1. Counter at 44 px minimum on screen (the 44 pt tap-target rule; tokens count as 52 pt targets via the 26 pt tap radius).
2. Glyph strokes at least 2 px at 44 px; no glyph with gaps under 2 px.
3. Body-to-glyph contrast 4.5:1 or better, computed by the script (not by eye).
4. Every state differs in **shape** as well as tone from "ready": badge, dashed rim, tilt, ring, spikes.
5. Text on the board is limited to the strength number (15 pt equivalent minimum); labels are tooltips or the info card.
6. Greyscale check (sheet section 4): round vs hexagonal rim and the glyph still separate the two sides and the roles.
7. No more than **three** marks on a counter at once (for example: glyph, strength arc, pip), plus at most one state mark (badge, tilt, or dashed rim). Selected and target rings are outside the counter and do not count.
8. Terrain marks stay inside the central 80% of the hex and below the counters' contrast.

## 7. What was verified, and what was not

Verified (2026-12-07): the script runs with the standard library only; the sheet and the phone-size test were rasterised and looked at. At 44 px the glyphs are distinct, with one exception to watch: horse archers (bow over horseshoe) is the busiest glyph and is the first to redraw if it reads poorly on a real phone. Greyscale shows both side shapes and all glyphs separable. Contrast ratios are printed by the script.

Not verified: any of this in Unity (nothing here is wired), on a real phone, or in the colour-blind simulator beyond the contrast numbers and the greyscale view. The glyphs are original shapes, not copied from any icon set (the earlier policy allowed redrawn game-icons.net marks, which are not used).

## 8. Next steps (code, for a view session)

1. Port the glyphs and the tile motifs to `ArtKit` (the glyph paths are plain SVG path data, so they can be rasterised once to textures with the same approach as the brand icon, or drawn from the path commands).
2. Add the state marks (badge, tilt, dashed rim, square spikes, strength arc) to `UnitToken`.
3. Autotile wall hexes in the map painter when `Wall`, `Gate`, `Breach` exist in Core.
4. Look at it on a real phone and revise the glyph set after that check, not before.
