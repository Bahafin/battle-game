# Tactia: art direction and AI art policy

Status: decided with the owner, 2026-11-29. Supersedes section 4 of `ux-revamp.md` (the three options). Owner decisions are marked **[decided]**.

## 1. Decisions

- **[decided]** Visual direction: **painted board game** (option A in `ux-revamp.md`). A parchment battlefield, wooden-block unit counters with painted emblems, parchment UI panels, ink hex lines.
- **[decided]** **AI-generated art is approved** for illustrations and textures. All other design decisions are delegated to the design lead; the owner decides anything that costs money.
- **Hybrid pipeline.** AI is good at painted scenes, portraits and textures, and poor at consistent small game pieces, icons and exact UI. So:

| Asset | Made how | Why |
|---|---|---|
| Briefing illustrations, commander portraits, store and key art | AI, curated and retouched | One-off painted scenes; consistency across a handful of images is manageable |
| Map paper / terrain textures (parchment, grass, hills, river, forest, marsh) | AI-generated tiling textures, with procedural fallback | Painted feel; tiling and seams are checked by hand |
| Unit counters (blocks, bases, banner shapes) | Code / vector, drawn in Unity | Must be pixel-consistent and readable at 44 pt; AI cannot hold that |
| Unit emblems (per army and unit type) | Vector by hand, optionally AI-assisted sketches | Needs to be crisp and colour-blind safe |
| UI icons (orders, states, buttons) | Free CC icon sets (game-icons.net, CC BY 3.0, credit required) redrawn to match | Consistency beats novelty |
| UI panels and frames | Procedural 9-slice from AI paper texture | Scales to any screen |
| Fonts | Google Fonts (OFL): Cinzel (titles), EB Garamond (body), Inter or similar (numbers) | Free to ship |

## 2. Style guide (the look every asset is checked against)

- **Palette:** warm parchment ground, ink brown line work, muted painted greens and ochres for land, a cool slate blue for water. Side colours stay distinct and colour-blind safe: gold/ochre and Roman red now, each with a second cue (shape, emblem). Never rely on colour alone.
- **Light:** soft, even, top-left. No dramatic shadows on game pieces (readability first).
- **Detail budget:** the map is calm; units and orders are the loudest things on screen. Textures sit at low contrast under the hex grid.
- **Tone:** historical and serious, not cartoon. Abstract casualties: no gore, no corpses in any art (age rating).
- **Accuracy:** equipment and dress checked against sources before an illustration ships (Roman legionary of 216 BC is not an imperial legionary; Carthage fielded Africans, Gauls, Spaniards and Numidians). Each illustration gets a one-line "what it shows and the source" in the log below.
- **Typography:** titles in a serif with a carved feel, body in a readable serif, numbers in a clean sans. Minimum 15 pt body on phones.

## 3. AI art policy

1. **Disclosure.** Steam requires developers to disclose AI-generated content in pre-generated assets. Every AI asset is recorded in `ai-art-log.md` (what, which tool and model, date, prompt, what was changed by hand), so the store-page disclosure and any later review can be answered exactly. The store page text is drafted from that log.
2. **Licence check before use.** Only models and services whose terms allow commercial use of outputs. The model, version and licence are written in the log for every batch. Verify the current terms at the time of use, because terms change.
3. **No living people, no real-person likeness, no named artists or brands in prompts.** Historical commanders are depicted as period-appropriate figures, not likenesses (none survive).
4. **No gore.** Prompts and curation both enforce it.
5. **Human review and retouch.** Nothing ships straight from the generator. Every image is checked for artifacts (hands, weapons, text, symmetric faces), historical accuracy, and style fit, and is cleaned up where needed.
6. **No text baked into images.** All text is rendered by the game in the real font, so it can be localised.
7. **Keep the sources.** Prompts, seeds and settings are saved with each output so images can be reproduced or redone in a later style.
8. **Reversibility.** AI art goes in `Assets/Game/Art/AI/`, separate from hand-made assets, so any of it can be replaced by commissioned art later without touching code.

## 4. Generation route (needs the owner)

This machine has an Intel HD 620 integrated GPU and 8 GB RAM, so **local Stable Diffusion is not practical** (many minutes per low-quality image, and large models will not load). Routes, cheapest first:

| Route | Cost | Notes |
|---|---|---|
| A. Hosted API running an open model (for example Stable Diffusion XL or FLUX via a pay-per-image service) | roughly a few cents per image; about $10-30 for the first battle's full set | The owner creates the account and API key; the key lives in an environment variable and is never committed. I run scripted batches and keep the log. |
| B. A subscription image tool the owner uses by hand (Midjourney, Firefly, ChatGPT images, etc.) | about $10-30 per month | No code access; the owner generates from prompts I write and drops files into a folder. Check the plan's commercial-use terms. |
| C. A rented or borrowed GPU (cloud notebook) running Stable Diffusion | free to a few dollars | Fiddly, session limits, no automation. |
| D. Commissioned illustrator | about $400-1,500 for the first battle | Highest and most consistent quality; the "later" option for store art. |

**[changed, 2026-11-29]** The Gemini route is cancelled by the owner (the key was refused for billing in any case, HTTP 402). `tools/art/generate.py` and `art-prompts.md` stay in the repo as a dormant, Gemini-specific tool; the key was deleted from disk and should be revoked by the owner. Findings on NVIDIA NIM (the owner's other suggestion): the hosted catalog endpoints (FLUX.1 schnell, FLUX.1 dev, Cosmos; Stable Diffusion endpoints reported unavailable on the free tier) are a development **trial**, and NVIDIA's terms limit them to prototyping and testing, with production use needing an NVIDIA AI Enterprise licence; FLUX.1 dev is also non-commercial. Self-hosting NIM needs an NVIDIA GPU, which this PC lacks. So NIM is not a route for shipped art. At most it can be used for throwaway style experiments that never ship.

**Current route (updated 2026-12-02): Cloudflare Workers AI with FLUX.1 schnell for painted illustrations** (title backdrop and one briefing picture per battle, see `ai-art-log.md`), plus Claude-made code art for everything that must be exact (map, counters, icons, panels).

**Earlier route: Claude-made art.** Claude cannot paint raster images, but it can author vector and procedural art that is fully owned, reproducible and needs no licence or billing: procedural parchment and terrain textures generated in code (noise, ink, wash), vector unit counters, emblems and icons (SVG to textures), 9-slice parchment panels, and stylised flat-colour silhouette scenes for briefing cards. Painted scenes and portraits wait for a commissioned illustrator (route D) or a later AI route the owner picks. Anything Claude authors is still logged in `ai-art-log.md`, to be safe about the Steam disclosure.

**Recommendation (original):** A for the working art and textures, D later for the hero store art if the game sells. The model must have commercial-friendly terms (verify at the time: FLUX.1 schnell is Apache 2.0, SDXL uses the OpenRAIL++ licence; FLUX.1 dev has a non-commercial licence for the weights and needs a closer read).

## 5. First asset list (Cannae kit)

Phase 1 (visual target, no AI needed): title screen mock, battle screen mock, palette, fonts, token and panel look, icon set.
Phase 2 (AI): parchment ground texture, grass / hill / river / forest / marsh textures, title-screen illustration, 5 briefing illustrations, 2 commander portraits per side.
Phase 3: store capsule and key art, app icon (from the owner's chosen illustration).

## 5b. Status: art kit v1 (2026-11-29, code-made)

Built in `Assets/Game/Unity/ArtKit.cs`: painted parchment map generated from the battle's terrain, wooden table, ink hex lines, wooden counters with vector icons (shield, sword, horseshoe, arrow), serif UI font and parchment panels/buttons. Screenshot: `screens/art-kit-v1-battle.png`.
Known gaps: the IMGUI skin is a stopgap until the UI Toolkit rebuild; fonts are OS serifs (Georgia and fallbacks), which Android may not have, so real OFL fonts (Cinzel, EB Garamond) should be bundled once the owner approves the download; no forest or hills in Cannae so those terrain looks are untested on a real battle; icons are plain and should be tested for readability at phone size; painted scenes and portraits still need an illustrator or an AI route.

## 6. Work order

1. Safe-area fix and main menu (title, play, continue, settings, credits). Code only.
2. Style mocks for owner sign-off (title and battle screen) using free assets and fonts.
3. Rebuild the HUD in UI Toolkit with the parchment skin.
4. Generate textures and illustrations once the owner picks a generation route; log everything.
5. Replace flat hexes and discs with textured terrain and block counters; the turn replay is unchanged.

## 7. Update 2026-12-07: code-made art only, no cost

Owner decision: "artwise you are in charge", with no paid and no AI-generated images from now on. This supersedes the Cloudflare FLUX route in section 4 for **new** art. The four existing AI briefing pictures (`cannae`, `thermopylae`, `marathon`, `leuctra`) and `title.jpg` stay in the game until the owner says to replace them; replacing them with code-made art is the owner's call (the code-made scenes below could do it, but they are flatter than the AI paintings).
New art is drawn as SVG by Python scripts in `tools/art/` (standard library only, deterministic) and rendered with headless Edge or Chrome and ffmpeg:
- `make_hex_sprites.py`: hex graphics prototype (`docs/design/hex-graphics.md`).
- `make_cards.py`: era cards and battle illustrations (SVG sources in `tools/art/cards/`; rasters in `Assets/Game/Resources/Art/`): `era_ancient|medieval|earlymodern|napoleonic.png` (360x480), `thumb_<battle>.png` for all eight battles (512x240), and `<battle>.jpg` (1024x480) for the four battles that had no briefing picture (`mohacs`, `vienna`, `austerlitz`, `waterloo`). `BattleView` already loads `Art/<battle id>` on the briefing, so those four now show a picture with no code change. Era cards and thumbnails are not loaded by any code yet. Note: the pack called `medieval` contains Mohacs and Vienna, whose era in `index.json` is `earlymodern`; there is no battle with era `medieval`, so the Medieval card is the pack's card.
No text is drawn in any image (rule 6 above).
