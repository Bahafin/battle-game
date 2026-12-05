# Era-neutral app icon concepts (2026-12-04)

The game now spans ancient to Napoleonic battles, so these have no helmet, hoplite, laurel or any period cue, and no text. Symbol brief: history + tactics + hex board. Code-drawn (`tools/art/make_icon_concepts_neutral.ps1`, GDI+), no image model. Nothing is wired into PlayerSettings. 1024x1024 full-bleed; `contact-sheet.png` shows 180, 120 and 60 px with an iOS-style mask. (The earlier ancient set is in `../icon-concepts/`.)

| Concept | File | Idea | At 60 px |
|---|---|---|---|
| D. Board, standard and orders | `concept-d-board-standard-orders.png` | Seven hexes (one water, one hill), a banner pole with a red pennant on the middle one, a red arrow of orders. Says "hex tactics" most literally. | Hexes and the red flag survive; the arrow and the pole are lost. Busiest of the three. |
| E. Before and after | `concept-e-before-after-hex.png` | Two overlapping hexes: a ghosted dashed one (what really happened) behind a solid gold one (your version) with a red path that departs from the ghost's. It is the game's pitch ("refight history, beat the real commander") as a mark. | Clean: a gold hex with a ghost behind it. The two paths merge into a squiggle. |
| F. Map pin on a hex map | `concept-f-map-pin-hex.png` | A parchment hex campaign map with a faint grid and compass star, and a red map pin with a hex hole. Reads as "a place in history" and works for any era. | Reads as a pin on a hex tile; the grid disappears. Most generic of the three, closest to a maps app. |

Recommendation: **E** is the most ownable and carries the game's idea; **D** is the most "tactics game" but is the weakest small. F is the safest but looks like a navigation app. Whatever the name becomes, none of the three depends on it.

To use one: run the BrandTool (`../brand.md`) with the chosen PNG; the Android adaptive layers need the figure on its own layer, which is easy for E and F (one solid shape) and harder for D.
