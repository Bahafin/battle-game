# Refought: performance pass (2026-12-02)

## How it was measured
`Refought.exe -perf result.txt [-battle cannae] [-side 1]` (`BattleViewPerf.cs`) plays the game through the screens a player spends time on, with the frame-rate cap and vsync off so each frame's time is the work it takes, and writes frame times and heap growth per frame per phase. Run on this PC at 932x430 (an iPhone 14 Pro Max landscape size): Intel Core i5-7200U (2 cores, 4 threads), Intel HD Graphics 620, Windows, Mono scripting backend, Cannae as Rome. "Heap growth per frame" is the growth in managed memory between frames, a lower bound on what is allocated (a collection in between hides some).

## Result
Frame work is small everywhere: average 4.7 to 6.0 ms, 99th percentile at most 8.5 ms (budget at 60 fps: 16.7 ms), so the game is nowhere near the frame budget on this laptop-class CPU and a weak integrated GPU. What remains is **garbage**: the interface (Unity's IMGUI) allocates strings and text meshes every frame, and the collector shows up as rare long frames (one frame over 33 ms in roughly every 1,000 to 4,000).

| Phase | Before: avg ms / garbage per frame | After: avg ms / garbage per frame |
|---|---|---|
| Title screen | 4.7 / 8.1 KB | 5.0 / 7.1 KB |
| Briefing screen | 4.7 / 11.6 KB | 4.8 / 8.4 KB |
| Deployment, idle | 5.5 / 2.3 KB | 5.7 / 1.7 KB |
| Orders, unit selected | 5.6 / 4.3 KB | 5.8 / 2.5 KB |
| Replay at 1x, turn 1 | 6.1 / 2.5 KB | 6.0 / 1.8 KB |
| Summary card open | 6.6 / 17.7 KB | 5.1 / 11.8 KB |
| Replay at 1x, turn 4 | 5.8 / 2.2 KB | 5.7 / 1.6 KB |

(Averages move by up to half a millisecond between runs; treat differences under that as noise. Garbage figures are more stable.)

## What was changed
- **Hex tinting no longer allocates** (`MeshFactory.SetColor` used a new array per hex per refresh, about 150 arrays on every selection).
- **Text built once, not every frame:** the briefing's side cards and title, the battle cards (text and height), the top status line (rebuilt only when a number changes), the info sentence (rebuilt only when the selected unit, order, message or counts change), the resume label, the version label, and every sentence on the end-of-turn card (built once per turn).
- **"Is this unit in contact?"** (which allocates a list) is worked out once per selection and turn instead of every frame.
- **Cached layout options** (`Opt.cs`): `GUILayout.Height/Width` allocated an object and an array per call, twice per frame.
- **Menus run at 30 frames a second** (battle screens stay at 60): half the interface garbage and battery use on screens that are still pictures.

## What is left, and why
IMGUI itself is the remaining cost: its labels with rich text re-measure and rebuild text every layout and repaint (the title is still about 7 KB a frame with nothing but buttons). That cannot be fixed by caching strings. The fix is the **UI Toolkit rebuild** already planned in `ux-revamp.md` (retained mode: it only redraws what changes). Until then, at 60 frames a second the battle screens make roughly 100 KB of garbage a second in the replay and 150 KB while a card is open: enough for a collection every few seconds.

`Incremental GC` is already on in the project settings, which spreads collection work over frames and keeps most pauses short.

## What could NOT be measured
- **Any phone.** An iPhone 12-class device was not available. Expectations only: the A14 is at least as fast single-threaded as this laptop CPU, and IL2CPP code usually runs faster than the Mono code measured here, so frame work should be lower, not higher. Garbage costs more on a phone because memory is tighter and the Boehm-style collector's pauses scale with heap size. A device run with the same `-perf` switch (or Unity's profiler on a development build) is the real check: look at the p99 and max columns and at the number of collections.
- **GPU cost on a phone.** The scene is a few hundred meshes and two textures plus IMGUI; the integrated GPU here handled it in well under a millisecond of the frame, but mobile fill rate and the 3x pixel density were not tested. A 2868x1320 device framebuffer is about 14 times the pixels of the 932x430 window measured.
- **Thermal throttling and battery over a 15-minute battle.**
- **Cold start and the map painting time on a phone** (painting Cannae took 5 s on this PC; it is the one long job and runs in slices of 12 ms per frame).
