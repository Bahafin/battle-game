# Unit art pass: plan and first sample (2026-12-18)

## What was tried
Ancient infantry, heavy infantry, cavalry and archers as painted miniature groups (FLUX.2 klein 4B, Apache 2.0), same pen-and-wash look as the briefing paintings and portraits. Sample sheet: `unit-art-samples/ancient-sample-sheet.png` (2 variants each). Prompts and seeds: `Assets/Game/Art/AI/units/*.json`, manifest `tools/art/manifest-units.json`.

## Readability test (the deciding result)
`unit-art-samples/readability-mock.png` puts the painted figures on counters with the two side rings (gold and red) at 88 px (a phone counter at 2x) and 44 px.
- At **88 px** they read well and the classes can be told apart (shield wall, rider, archer). Sides are told apart by the ring, not the painting.
- At **44 px** the figures turn to mush: infantry and heavy infantry look the same. A group of three figures is too detailed for a counter.

## Recommendation
1. **Keep the vector class icons on the board counters and the turn-order strip.** They are the only thing that survives phone size and colour-blind mode, and the side colour stays on the ring and rim.
2. **Use the painted unit art where there is room**: the selected-unit info bar (a 72 pt painted plate beside the name and strength), the Manual's unit pages, the unit list in the briefing, and the general picker's army line. That is where the new art shows.
3. **Single figure, tighter crop** if the owner wants painted art on counters anyway: one figure per class, large head and weapon, at 56 pt minimum. A test of that is the next sample.
4. **Sides**: never by the painting. One painting per class, shared by both sides; the counter ring and rim (thick against thin, round against hex) carry the side, as today.

## Scope if approved
Per era (ancient, medieval, early modern, Napoleonic): infantry, heavy or pike, cavalry, ranged or musketeers, artillery where it exists. About 5 per era, 2 variants each, about 40 images, well inside the free allowance over a few days. Each logged in `ai-art-log.md`, dress checked against the briefing's period, no text in images.

## Decision needed
Painted art in the info bar and manual only (recommended), or also tested as single-figure counters first?
