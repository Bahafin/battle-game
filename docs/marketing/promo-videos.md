# Promo videos: one short video per battle, horizontal and vertical

Status: 2026-12-08. Plan, scripts and one working example (Cannae). Cost: zero. Builds on `tools/video/make-video.ps1` and the in-game recorder (`Assets/Game/Unity/RecordingOptions.cs`), and on `docs/marketing/video-options.md`.

## 1. What each video is

About 20 to 25 seconds, Instagram style, two formats from the same footage:

| Format | Size | Use |
|---|---|---|
| Vertical 9:16 | 1080x1920 | Reels, Stories, TikTok, Shorts. The map is tall and narrow, so the centre of the footage fills the middle band over a blurred copy of itself; hook above, captions below the footage |
| Horizontal 16:9 | 1920x1080 | YouTube, Steam page, X, website |

Structure (the same for every battle, driven by `tools/video/promos.json`):

| Time | What | Why |
|---|---|---|
| 0.0 to 2.0 s | Hook, large text over live footage ("Could you beat Hannibal?") | Instagram decides in about the first 2 seconds. A question to the player, never a claim |
| 2.0 s to the end of the main part | Battle footage, speed matched to the length, with 3 to 5 captions, each shown for several seconds. A small title chip stays on screen | People watch muted, so the captions carry the story |
| Last 3 s | End card: "Tactia" and "Refight history your way" on parchment-brown | Name and call to action |
| Audio | Synthesised drone and soft drum pulse, faded in and out | No music, no samples, nothing copyrighted; some uploaders reject silent files. Replace with the platform's licensed library at upload if wanted |

Platform notes: keep the important content out of the top 12% and bottom 18% of the vertical frame (app UI covers it). The script puts the hook in the top band and captions at 80% down, and the footage is centred between them. Post copy and hashtags are the `ig-caption` and `ig-reel` skills' job, not this file's.

## 2. Facts in captions

Every caption in `tools/video/promos.json` has a `src` field naming the ledger file and row it rests on (`docs/battles/ledgers/`). Rules used:
- Only ATTESTED rows, or DEBATED rows with the attribution inside the caption ("by Polybius and Livy", "Herodotus says", "Xenophon says").
- No ledger "weakest claim" is used. For Cannae that excludes the 2 August date, "most captured" and the Carthaginian unit splits; the caption says "summer 216 BC" as the ledger recommends.
- Numbers are avoided unless the ledger gives them as attested ranges; the game's own unit numbers are scenario values and are never quoted.
- Closing lines are game pitch ("Can you hold longer?"), tagged as such, and make no historical claim.
- Names are written without diacritics (Mohacs, Zapolya, Bulow) so the font and the drawtext filter cannot drop them; use the real spellings in post copy.
If a ledger row changes, change the caption in `promos.json` and re-render.

## 3. The scripts (per battle)

| Battle | Hook | Captions (ledger rows) |
|---|---|---|
| Cannae | Could you beat Hannibal? | Apulia 216 BC, biggest army Rome had yet raised (3, 7); Varro and Paullus (5, 6); Carthage's four peoples (4); about 40,000 foot and 10,000 horse by Polybius and Livy (9) |
| Thermopylae | Three days in a narrow pass. | 480 BC, Leonidas (1, 4); rebuilt wall, Herodotus (21); three days (3); 300 Spartans, Herodotus (5) |
| Marathon | Outnumbered on the plain. | Persians land from ships (1); Herodotus on the targets (2); about a thousand Plataeans (4); line matched in length, thin centre, Herodotus (9) |
| Leuctra | Break the best army in Greece. | Epaminondas and Cleombrotus (11, 12); fifty shields deep, Xenophon (6); Pelopidas and the Sacred Band (9, 10) |
| Mohacs | One afternoon. A kingdom at stake. | 29 August 1526 by the Danube (1, 2); Zapolya's force had not arrived (7); janissaries with firearms, large artillery train (11, 12) |
| Vienna | The city is nearly out of time. | 12 September 1683 (1); siege from mid July (2); Kahlenberg (3, 5); Poles right, Imperial and Germans centre and left (7) |
| Austerlitz | Let them attack. Then strike. | 2 December 1805, French victory (1, 2, 3); five Allied columns across the Goldbach (20); Guard reserve did not fire, Stutterheim (18) |
| Waterloo | Hold the ridge until the Prussians come. | 18 June 1815, Wellington's ridge (1, 2); Hougoumont (18); Ney's assault (15); the Prussian commanders (16) |

Hooks like "Let them attack. Then strike." and "Hold the ridge until the Prussians come." are advice to the player, not statements of fact; keep them. They should still be read once by the owner for tone.

## 4. How to render

Needs: ffmpeg and ffprobe on PATH, Python 3, a Windows player build newer than 2026-11-30 (the recorder switches), and the Georgia font (default on Windows).

```
python tools/video/make_promo.py --battle cannae --exe C:\path\Refought.exe --seconds 20 --vcrop 0.6 --skip 3
python tools/video/make_promo.py --all --exe C:\path\Refought.exe
python tools/video/make_promo.py --battle cannae --frames C:\path\frames_dir     # reuse an earlier recording
python tools/video/make_promo.py --battle cannae --clip raw.mp4                  # reuse an encoded clip
```
Output goes to `out/promos/<battle>_16x9.mp4` and `<battle>_9x16.mp4` (`out/` is git-ignored). `--exe` records with the same seed each time (see `promos.json`), so the footage is repeatable. `--skip` drops the first seconds of footage while the map paints. `--vcrop` is the fraction of the width kept for the vertical format (0.6 suits the tall Cannae map; widen it for wide maps).

### Measured on this PC (i5-7200U, integrated GPU)
Recording is slow: about 0.4 frames per second at 1280x720 with the PNG screenshot path, so a 16 s Cannae clip (488 frames) took about 45 minutes of wall time. Plan for roughly an hour per battle, one at a time (running Edge or ffmpeg alongside slows it further), or run on a faster machine. The example below is therefore 16 s of footage played at about 0.8x for a 20 s video. A longer, nicer cut needs more recorded footage (`--maxseconds`) or a faster machine; nothing else changes.

### Better later (needs code, not done)
- Record at 30 fps to JPEG instead of PNG (a one-line change in `RecordingOptions.Capture`) to speed recording; add a `-turn` or `-from` switch so the recorder can skip the opening wood and start on the first interesting turn.
- Use the replay's zoom and the highlight list ("Show") to cut to the decisive clash rather than the AI's whole game.
- Record a human-played route for each battle so the footage shows the "your version" path.

## 5. What needs the owner
- Look at the example (`out/promos/cannae_*.mp4` on this PC) and say if the look and tone fit; tone of the hooks.
- Decide who records the other seven: this PC can do it unattended overnight (about an hour each), or the owner can run the `--all` line on a faster machine with a current build.
- The player build used for the example is the 2026-12-05 build from another worktree; a fresh Windows build from CI or Unity would show the newest art.
- Audio: the synthesised bed is a placeholder; decide whether to post silent with captions or add a licensed in-app track.
