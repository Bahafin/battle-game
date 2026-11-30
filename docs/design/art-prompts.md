# Refought: art brief for the image model ("Nano Banana")

This is the standing brief handed to the Gemini image models through `tools/art/generate.py`. The fenced `style` block is prepended to **every** prompt so all assets share one look. Per-asset prompts are in the manifests in `tools/art/`. Policy and logging rules: `art-direction.md`, `ai-art-log.md`.

How to run (key stays outside the repo, in `~/.refought/gemini_api_key` or `GEMINI_API_KEY`):

```
python tools/art/generate.py tools/art/manifest-test.json --dry-run     # preview prompts, no cost
python tools/art/generate.py tools/art/manifest-test.json               # generate
python tools/art/generate.py tools/art/manifest-test.json --only title_scene --n 4   # 4 variants to pick from
```

## Style bible (sent with every prompt)

```style
Art style for the strategy game "Refought": a hand-painted historical board game. Gouache and ink illustration on aged
parchment paper, warm muted palette (ochre, olive green, burnt sienna, Roman red, slate blue water, cream paper),
visible brush strokes and fine paper grain, soft even light from the top left, no harsh shadows. Calm, serious,
museum-atlas and vintage war-game box-art feeling, not cartoonish, not photorealistic, not glossy 3D, not fantasy.
Historically grounded, set in southern Italy in 216 BC (the Battle of Cannae). No gore, no blood, no corpses, no
visible wounds. No text, no letters, no numbers, no logos, no watermarks, no borders or frames unless asked.
No real-person likeness.
```

## Rules for every asset

1. One asset per request. Never ask for sheets of many items (the model drifts); ask for one object or one scene.
2. Ask for the output role in the prompt ("tileable texture", "full-bleed scene", "isolated on plain background").
3. No text in the image. The game draws all text in its own font.
4. Reproduce: the saved `.json` next to each PNG holds the exact prompt; re-run with the same manifest entry.
5. Review every image before it goes in `Assets/Game/Art/AI/`: historical accuracy (equipment, dress), no artifacts
   (extra fingers, melted weapons, garbled shapes), no gore, style fit. Reject and regenerate, or retouch by hand.
6. Textures must tile: check seams in a 3x3 tiling before use; fix or regenerate.

## Historical reference (so prompts stay accurate)

- **Rome 216 BC (Republican army):** bronze Montefortino helmets, mail or bronze breast plate, large oval wood-and-leather
  shield (scutum), javelins (pila) and short sword (gladius); allied Italian troops similar; cavalry with round shields
  and spears; no imperial segmented armour, no rectangular curved scuta, no lorica segmentata.
- **Carthage:** Libyan/African heavy infantry (round shields, long spears, captured Roman mail and helmets after Trebia and
  Trasimene); Gauls (long slashing swords, large oval shields, some stripped to the waist, torcs, trousers, patterned
  cloaks); Spaniards (white tunics with purple trim, curved falcata-style swords, round shields); Numidian light cavalry
  (no saddle, no stirrups, javelins, small round shield); heavy Iberian/Gallic cavalry.
- **Terrain:** the plain of Apulia beside the river Aufidus (Ofanto): flat dry farmland, low scrub, dusty ground, a winding
  muddy river with reedy banks, scattered low hills, the walled hilltop village of Cannae. Late summer, dry and hot.
  The Volturnus wind raised dust blowing toward the Romans (Livy).
- **Commanders:** Hannibal Barca; Roman consuls Gaius Terentius Varro and Lucius Aemilius Paullus. Depict as
  period-appropriate commanders, not portraits (no authentic likeness survives).
