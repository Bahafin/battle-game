# Free image models on Cloudflare Workers AI (checked 2026-12-12)

Catalog read from the account's own model list (text-to-image only; no image-to-image models listed). Free allowance: 10,000 neurons per day, reset 00:00 UTC; over it requests fail with HTTP 429 (`tools/art/generate_cf.py` shows this). Per-model costs from the [pricing page](https://developers.cloudflare.com/workers-ai/platform/pricing/); Cloudflare says billing may move to per-unit pricing, so recheck before relying on the numbers.

| Model | Cost (neurons) | About | Licence note |
|---|---|---|---|
| `flux-1-schnell` (what we use) | about 58 per 1024 image | 12B, 4-8 steps, fast, good enough; ignores size, seeds and tileable requests | Apache 2.0 weights |
| `flux-2-klein-4b` | 26 per 512 tile (about 100 per 1024 image) | distilled FLUX.2, 4 steps, generation and editing in one model, takes reference images | **Apache 2.0** per Black Forest Labs' launch and the model card (checked 2026-12-13): commercial use allowed |
| `flux-2-klein-9b` | about 1364 per first megapixel | better quality than 4B | FLUX Non-Commercial License; whether outputs can be used commercially is disputed: do not use for shipped art without written confirmation from BFL |
| `flux-2-dev` | 37.5 per 512 tile per step | highest FLUX.2 quality | non-commercial: do not use |
| `leonardo/lucid-origin` | 636 per 512 tile + 12 per step (about 15 tiles a day free) | Leonardo, prompt-responsive | Leonardo terms not checked |
| `leonardo/phoenix-1.0` | similar, per tile and per step | strong prompt adherence | not checked |

## What could beat what we have, for free
- **klein-4b** is the cheapest candidate: about 95 images a day inside the free allowance, FLUX.2 quality, and reference-image input, which could keep a set of portraits or icons consistent. Its licence must be read first.
- **klein-9b** is higher quality but costs about 14% of the day per 1024 image.
- The Leonardo models are too expensive for the free tier at game-art sizes.

## Test plan (needs a day with free allowance left; today's was used up by the portraits)
Same four prompts on schnell, klein-4b and klein-9b: a general portrait (Caesar), a briefing scene (Waterloo), a ground texture (forest), a title backdrop. Judge by eye for: fewer fake signatures and stray text, correct period dress, and consistency. Read the FLUX.2 klein licence on BFL's site before adopting either; record the verdict in `ai-art-log.md`.

## Result of the test (2026-12-13)
klein-4b beat schnell on every prompt we tried: no invented signatures or text on portraits, a Waterloo scene with correct dress (British in red with shakos, French cuirassiers in blue with steel helmets), a crisper forest texture, and a consistent pen-and-wash look across a set. The content filter rejected some prompts (Frederick, Kutuzov and a second Napoleon rewording) for unclear reasons; those portraits stay as the schnell versions. The briefing paintings and 14 portraits were regenerated with klein-4b (see `ai-art-log.md`).
