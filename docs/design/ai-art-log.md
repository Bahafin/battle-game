# AI art log

Every AI-generated or AI-assisted asset that ships in Refought is recorded here. This is the source for the Steam AI-content disclosure and for any later licence question. Policy: `art-direction.md` section 3.

No image-model output is in the game yet. Rows below are for AI-model-generated images; the code-made art kit has its own section.

## Code-made art (no image model)

Authored by Claude as C# code in `Assets/Game/Unity/ArtKit.cs`, 2026-11-29. Procedural and deterministic, no external model, no licence terms, nothing downloaded:
- painted map texture generated from each battle's terrain (washes, brush streaks, tree clumps, hill hatching, river ripples, marsh stipple, aged parchment edge)
- wooden counter texture, four vector unit icons (shield, sword, horseshoe, arrow), ink hex lines, wooden table texture, parchment UI panels and buttons
- fonts: the operating system's serif (Georgia and similar fallbacks), not shipped with the game

Although no image model was used, the code was written by an AI assistant, so it is listed here and should be mentioned in the Steam disclosure if the store form asks about AI-assisted content.
- 2026-12-07 additions (same method, no image model): `tools/art/make_cards.py` draws era cards, battle thumbnails and four briefing illustrations as SVG (see `art-direction.md` section 7); `tools/art/make_hex_sprites.py` draws the hex-graphics sprite sheet. Procedural, deterministic, nothing downloaded. The code was written by an AI assistant, so mention it under AI-assisted content like the art kit.

## Image-model assets

Add one row per asset (or per batch of near-identical assets).

| Date | Asset (file) | Used for | Tool / service | Model and version | Licence terms checked (link, date) | Prompt and seed | Hand edits |
|---|---|---|---|---|---|---|---|
| 2026-12-04 | `Assets/Game/Resources/Art/title.jpg` | Title screen backdrop, era-neutral (replaces the 2026-12-01 hoplite picture, still in git history) | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm (2026-12-02) | `tools/art/manifest-title-neutral.json` (id title_b), exact prompt and seed in `Assets/Game/Art/AI/title/title_b_v2.json` | cropped from 1024x1024 to 1024x480 (rows 300-780); no lettering visible in the crop |
| 2026-12-01 | `Assets/Game/Resources/Art/cannae.jpg` | Briefing illustration: Cannae | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm (2026-12-02) | `Assets/Game/Art/AI/briefings/cannae.json` | cropped to 1024x480 to remove stray lettering at the edge |
| 2026-12-01 | `Assets/Game/Resources/Art/thermopylae.jpg` | Briefing illustration: Thermopylae | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm (2026-12-02) | `Assets/Game/Art/AI/briefings/thermopylae.json` | cropped to 1024x480 to remove stray lettering at the edge |
| 2026-12-01 | `Assets/Game/Resources/Art/marathon.jpg` | Briefing illustration: Marathon | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm (2026-12-02) | `Assets/Game/Art/AI/briefings/marathon.json` | cropped to 1024x480 to remove stray lettering at the edge |
| 2026-12-01 | `Assets/Game/Resources/Art/leuctra.jpg` | Briefing illustration: Leuctra | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm (2026-12-02) | `Assets/Game/Art/AI/briefings/leuctra.json` | cropped to 1024x480 to remove stray lettering at the edge |
| 2026-12-13 | `Assets/Game/Resources/Art/{cannae,thermopylae,marathon,leuctra,mohacs,austerlitz,waterloo,vienna,constantinople}.jpg` | Briefing illustrations (replace the earlier schnell and code-made pictures) | Cloudflare Workers AI | @cf/black-forest-labs/flux-2-klein-4b | Apache 2.0 (Black Forest Labs / model card, checked 2026-12-13); owner confirmed Cloudflare's terms | `tools/art/manifest-briefings-klein.json`, per-image prompt and seed in `Assets/Game/Art/AI/briefings-klein/<id>.json` | cropped from 1024x576 to 1024x480 (bottom rows removed to drop faint caption lines; Leuctra cropped to its lower panel). Dress and drill NOT yet reviewed; Leuctra's picture is only loosely Theban versus Spartan |
| 2026-12-13 | `Assets/Game/Resources/Generals/Portraits/<id>.jpg` (14 of 16) | Portraits in the general picker (Frederick and Kutuzov stay schnell: klein's filter refused them) | Cloudflare Workers AI | @cf/black-forest-labs/flux-2-klein-4b | Apache 2.0 (Black Forest Labs / model card, checked 2026-12-13); owner confirmed Cloudflare's terms | `tools/art/manifest-portraits.json`, per-image prompt and seed in `Assets/Game/Art/AI/portraits-klein/<id>.json` | downscaled to 256 px; no cropping needed (no stray text); faces invented, dress only |

| 2026-12-10 | `Assets/Game/Resources/Art/mohacs.jpg` | Briefing illustration: Mohacs (replaces the code-made SVG picture) | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm | `tools/art/manifest-briefings-b.json` (id mohacs, variant 1), prompt and seed in `Assets/Game/Art/AI/briefings/mohacs.json` | cropped 1024x1024 to 1024x480 (rows 450-930): removes a fake signature and a distant minaret; Ottoman and Hungarian dress NOT yet reviewed |
| 2026-12-10 | `Assets/Game/Resources/Art/austerlitz.jpg` | Briefing illustration: Austerlitz (replaces the code-made SVG picture) | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm | `tools/art/manifest-briefings-b.json` (id austerlitz, variant 2), prompt and seed in `Assets/Game/Art/AI/briefings/austerlitz.json` | cropped to 1024x480 (rows 430-910); French shown in dark blue; period dress NOT yet reviewed |
| 2026-12-10 | `Assets/Game/Resources/Art/waterloo.jpg` | Briefing illustration: Waterloo (replaces the code-made SVG picture) | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; Cloudflare's own terms still to confirm | `tools/art/manifest-waterloo2.json` (id waterloo, variant 1), prompt and seed in `Assets/Game/Art/AI/briefings/waterloo.json` | regenerated 2026-12-10 (manifest-waterloo2.json, variant 1) after the first version showed red-coated cavalry; cropped to 1024x480 (rows 500-980). British in red with shakos, French heavy cavalry in dark blue with steel helmets; the horsemen carry lances rather than sabres and there is no formed square, so the dress and drill still need a historical review before store use |

| 2026-12-12 | `Assets/Game/Resources/Generals/Portraits/<id>.jpg` (16 generals) | Portraits in the general picker | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; owner confirmed Cloudflare's terms are acceptable (2026-12-12) | `tools/art/manifest-portraits.json`; per-image prompt, seed and variant in `Assets/Game/Art/AI/portraits/<id>.json` | cropped and downscaled to 256 px to remove stray signatures and text. Prompts describe dress and role only, never a name or a likeness, so faces are invented. Dress NOT yet reviewed per general; stray digits remain on Moltke's helmet; Caesar and several others are bearded or clean-shaven against the record: review before store use |

| 2026-12-12 | `Assets/Game/Resources/Terrain/{plain,forest,hill,water,marsh,parchment}.bytes` (PNG bytes) | Painted ground texture for the battle map: brightness only modulates the code-made map colours | Cloudflare Workers AI | @cf/black-forest-labs/flux-1-schnell (6 steps) | Apache 2.0 weights per BFL model card; owner confirmed Cloudflare's terms are acceptable (2026-12-12) | `tools/art/manifest-terrain.json` (variant 1 of each), prompts and seeds in `Assets/Game/Art/AI/terrain-*.json` | downscaled to 256 px and mirrored to 512 px to make each tile seamless; only luminance is used; variants with stray signatures were rejected |
| 2026-12-13 | `Assets/Game/Resources/Terrain/{plain,forest,hill,water,marsh,parchment}.bytes` | Painted ground textures, regenerated (replace the schnell set); luminance only | Cloudflare Workers AI | @cf/black-forest-labs/flux-2-klein-4b | Apache 2.0 (model card, checked 2026-12-13); owner confirmed Cloudflare's terms | `tools/art/manifest-terrain.json`, prompts and seeds in `Assets/Game/Art/AI/terrain-*.json` | variant 1 (water variant 2), downscaled to 256 px and mirrored to 512 px |
| 2026-12-13 | `Assets/Game/Resources/Art/title.jpg` | Title backdrop: a candlelit war-room table with a hex campaign map and standards, no army, no period (replaces the schnell map) | Cloudflare Workers AI | @cf/black-forest-labs/flux-2-klein-4b | Apache 2.0 (as above) | `tools/art/manifest-title-neutral.json` (id title_a, variant 1), `Assets/Game/Art/AI/title/title_klein.json` | cropped to 1024x480 |
| 2026-12-13 | `Assets/Game/Resources/Generals/Portraits/{frederick,kutuzov}.jpg` | The two portraits klein's filter first refused, regenerated with reworded prompts (plainer descriptions) | Cloudflare Workers AI | @cf/black-forest-labs/flux-2-klein-4b | Apache 2.0 (as above) | `tools/art/manifest-portraits-retry.json`, `Assets/Game/Art/AI/portraits-klein/{frederick,kutuzov}.json` | downscaled to 256 px; Frederick is shown young and hatless: not a likeness of the king and needs a better portrait later; Kutuzov in green with a bicorne |

## Cloudflare Workers AI (FLUX) notes, 2026-12-02
- Route chosen by the owner after the Gemini route was cancelled (see `art-direction.md`). Tool: `tools/art/generate_cf.py`; credentials in `~/.refought/` (outside the repo); the API token was pasted in chat and should be rotated by the owner.
- Models offered: `@cf/black-forest-labs/flux-1-schnell`, `flux-2-klein-4b`, `flux-2-klein-9b`, `flux-2-dev`. Only **flux-1-schnell** is used: its weights are Apache 2.0 (commercial use allowed). **Do not use `flux-2-dev`**: FLUX dev licences are non-commercial. The FLUX.2 klein terms were not checked.
- Cost: about 58 neurons per 1024x1024 image at the listed rates (about $0.0006); the first 10,000 neurons each day are free. The whole first batch (about 27 images including rejects) was inside the free allowance.
- Quality notes: good at painted scenes and crowds; ignores "seamless tileable texture" requests (so map textures stay code-made); sometimes writes stray lettering in a corner, including the word "Refought" taken from the style block (reject or crop); armour is plausible but not archaeologically exact (Roman scuta look round in several images; reviewers should check before store use). Every image was looked at before use.
- Still to do before release: read Cloudflare's current Workers AI terms for commercial use of outputs, and fill in the licence column properly.

- 2026-12-04: four more images generated for the era-neutral title (two prompts, two each; one used). Three of the four had made-up map lettering and were rejected. All inside the free daily allowance.

- 2026-12-10: six more images for the new battles (two per battle, three used); the other three rejected for a signature, wrong dress or a mosque in the field. Still inside the free allowance.



- 2026-12-12: 30 portrait images (two per general, 16 chosen); two requests failed and were not retried. Many carried small signatures or fake lettering at the edges and were cropped.

## Owner action: rotate credentials
- The Cloudflare Workers AI API token was pasted in chat and stored in `~/.refought/cloudflare_token`. **The owner must rotate it** (Cloudflare dashboard, API tokens, roll or delete), then replace the file. The earlier Gemini key must also be revoked if not already.

## Steam disclosure draft

To be written from this log before the store page goes live. Steam asks for a description of what AI-generated content is in the game, and whether it is generated live during play. Refought uses pre-generated art only; the game does not call any AI service at runtime.
