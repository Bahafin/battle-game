# Generals: first balance sweep

Tool: `dotnet run --project tools/dotnet/BalanceRunner -- --sweep --runs 400 [--ai-general none --ability never]` (gate of `generals.md` 2.4). Proxy players (turtle, counter, greedy, scripted) against the scripted AI, all five battles, both sides. Cells are the player's win % with (change against Classic). `!` = gate failure (band: turtle <=15, counter <=35, greedy 35-65; a cell already outside its band may not worsen by more than 3; greedy/scripted more than +12 or -5 from Classic). `*` = the Classic cell is itself outside its band. Standard error is about 2.5 points per cell at 400 runs, so changes of 4-5 points are close to noise.

## What the first sweep found (the starting numbers were far too strong)
The design assumed 1 "point" is about 2-3 win-rate points. Measured: **1% damage is about 4-6 win-rate points**, and start morale +1 is 10-25 points (morale thresholds and rout cascades make these battles knife-edge). With the v2 numbers, passive-only (no AI general, no ability) the free generals moved cells by +20 to +62 points:
- Era bonus alone (+1% dealt, +2 start morale): +10 to +29 points. Start morale was the main driver.
- Wellington `routSpreadCut` 3 (of 10): up to +58. `taken` 98: +13 to +60.
- Hannibal flank/rear +10 and flank morale hit +1: +18 to +33 on Cannae.
- Suleiman's firearm bonus is inert on the four ancient battles (control: +0/+1 everywhere), as designed.
- Control: an identity general with no AI general and no ability reproduces Classic exactly in every cell; the Classic column is identical across runs (the runner is deterministic, also with `Parallel.For`).

## Changes made (rev 1 is unreleased, so edited in place)
| Item | Before | After |
|---|---|---|
| Era bonus (`GeneralRules`) | +1% dealt, +2 start morale | +1% dealt, +0 start morale |
| Home bonus | +2 start morale | +0 (kept as a hook, inert until a finer lever exists) |
| Hannibal passive | flank +10, rear +10, flank morale hit +1 | flank +4, rear +4 |
| Hannibal ability | flank +20, rear +20, encircle +5 | flank +10, rear +10, encircle +2 |
| Suleiman passive | firearm dealt 105, break morale +1 | firearm dealt 102 |
| Suleiman ability | dealt 125 | dealt 112 |
| Wellington passive | taken 98, rout spread cut 3 | taken 99 |
| Wellington ability | taken 80 | taken 90 |

## Sweep A: passive only (AI general none, ability never), 400 runs
Gate failures: 11 of 160 cells. Every one is a counter cell sitting at its band edge (+4 to +9) or Hannibal at Leuctra side 1 (-8). No turtle cell above 41%/37% on Marathon side 1, which already failed in Classic.

Rev 1, 400 runs per cell, AI general none, ability never. Cells are win% for the player; (+n) is the change against Classic.

| Battle | Side | Style | Classic | hannibal | suleiman | wellington |
|---|---|---|---|---|---|---|
| cannae | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| cannae | 0 | counter | 34 | 39 (+5)! | 34 (+0) | 39 (+5)! |
| cannae | 0 | greedy | 49 | 52 (+3) | 49 (+0) | 51 (+2) |
| cannae | 0 | scripted | 57 | 64 (+7) | 57 (+0) | 64 (+7) |
| cannae | 1 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| cannae | 1 | counter | 15 | 16 (+1) | 15 (+0) | 15 (+0) |
| cannae | 1 | greedy | 15* | 18 (+3) | 15 (+0) | 19 (+4) |
| cannae | 1 | scripted | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| thermopylae | 0 | turtle | 4 | 7 (+3) | 4 (+0) | 6 (+2) |
| thermopylae | 0 | counter | 30 | 34 (+4) | 30 (+0) | 39 (+9)! |
| thermopylae | 0 | greedy | 35 | 38 (+3) | 35 (+0) | 39 (+4) |
| thermopylae | 0 | scripted | 7 | 6 (-1) | 7 (+0) | 8 (+1) |
| thermopylae | 1 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| thermopylae | 1 | counter | 32 | 39 (+7)! | 32 (+0) | 35 (+3) |
| thermopylae | 1 | greedy | 62 | 68 (+6) | 62 (+0) | 68 (+6) |
| thermopylae | 1 | scripted | 20 | 20 (+0) | 20 (+0) | 19 (-1) |
| marathon | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| marathon | 0 | counter | 42* | 47 (+5)! | 42 (+0) | 43 (+1) |
| marathon | 0 | greedy | 50 | 56 (+6) | 50 (+0) | 53 (+3) |
| marathon | 0 | scripted | 50 | 56 (+6) | 50 (+0) | 53 (+3) |
| marathon | 1 | turtle | 37* | 41 (+4)! | 37 (+0) | 38 (+1) |
| marathon | 1 | counter | 39* | 43 (+4)! | 39 (+0) | 43 (+4)! |
| marathon | 1 | greedy | 37 | 41 (+4) | 37 (+0) | 41 (+4) |
| marathon | 1 | scripted | 35 | 31 (-4) | 35 (+0) | 37 (+2) |
| leuctra | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| leuctra | 0 | counter | 46* | 47 (+1) | 46 (+0) | 45 (-1) |
| leuctra | 0 | greedy | 27* | 27 (+0) | 27 (+0) | 39 (+12) |
| leuctra | 0 | scripted | 47 | 49 (+2) | 47 (+0) | 57 (+10) |
| leuctra | 1 | turtle | 3 | 3 (+0) | 3 (+0) | 3 (+0) |
| leuctra | 1 | counter | 29 | 27 (-2) | 29 (+0) | 30 (+1) |
| leuctra | 1 | greedy | 37 | 29 (-8)! | 37 (+0) | 37 (+0) |
| leuctra | 1 | scripted | 37 | 29 (-8)! | 37 (+0) | 37 (+0) |
| mohacs | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| mohacs | 0 | counter | 34 | 32 (-2) | 34 (+0) | 37 (+3)! |
| mohacs | 0 | greedy | 35 | 38 (+3) | 41 (+6) | 41 (+6) |
| mohacs | 0 | scripted | 2 | 0 (-2) | 1 (-1) | 3 (+1) |
| mohacs | 1 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| mohacs | 1 | counter | 12 | 8 (-4) | 10 (-2) | 13 (+1) |
| mohacs | 1 | greedy | 54 | 61 (+7) | 58 (+4) | 57 (+3) |
| mohacs | 1 | scripted | 48 | 55 (+7) | 53 (+5) | 48 (+0) |

`*` Classic cell outside its target. `!` gate failure. Failures: 11


## Sweep B: full (AI general auto from the picker, ability auto), 400 runs
Gate failures: 19 of 160 cells. This adds the AI general (on the ancient battles the picker usually gives the AI Hannibal, which is why Suleiman and Wellington lose ground there) and each side's ability.

Rev 1, 400 runs per cell, AI general auto, ability auto. Cells are win% for the player; (+n) is the change against Classic.

| Battle | Side | Style | Classic | hannibal | suleiman | wellington |
|---|---|---|---|---|---|---|
| cannae | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| cannae | 0 | counter | 34 | 32 (-2) | 31 (-3) | 39 (+5)! |
| cannae | 0 | greedy | 49 | 47 (-2) | 44 (-5) | 51 (+2) |
| cannae | 0 | scripted | 57 | 63 (+6) | 52 (-5) | 65 (+8) |
| cannae | 1 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| cannae | 1 | counter | 15 | 14 (-1) | 11 (-4) | 12 (-3) |
| cannae | 1 | greedy | 15* | 17 (+2) | 10 (-5) | 13 (-2) |
| cannae | 1 | scripted | 0 | 1 (+1) | 0 (+0) | 0 (+0) |
| thermopylae | 0 | turtle | 4 | 3 (-1) | 1 (-3) | 4 (+0) |
| thermopylae | 0 | counter | 30 | 22 (-8) | 17 (-13) | 28 (-2) |
| thermopylae | 0 | greedy | 35 | 20 (-15)! | 26 (-9)! | 31 (-4) |
| thermopylae | 0 | scripted | 7 | 9 (+2) | 2 (-5) | 6 (-1) |
| thermopylae | 1 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| thermopylae | 1 | counter | 32 | 41 (+9)! | 30 (-2) | 32 (+0) |
| thermopylae | 1 | greedy | 62 | 69 (+7) | 60 (-2) | 63 (+1) |
| thermopylae | 1 | scripted | 20 | 21 (+1) | 18 (-2) | 20 (+0) |
| marathon | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| marathon | 0 | counter | 42* | 56 (+14)! | 38 (-4) | 44 (+2) |
| marathon | 0 | greedy | 50 | 53 (+3) | 48 (-2) | 55 (+5) |
| marathon | 0 | scripted | 50 | 53 (+3) | 48 (-2) | 55 (+5) |
| marathon | 1 | turtle | 37* | 49 (+12)! | 33 (-4) | 35 (-2) |
| marathon | 1 | counter | 39* | 44 (+5)! | 30 (-9) | 39 (+0) |
| marathon | 1 | greedy | 37 | 42 (+5) | 30 (-7)! | 38 (+1) |
| marathon | 1 | scripted | 35 | 26 (-9)! | 16 (-19)! | 20 (-15)! |
| leuctra | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| leuctra | 0 | counter | 46* | 49 (+3) | 38 (-8) | 18 (-28) |
| leuctra | 0 | greedy | 27* | 29 (+2) | 21 (-6)! | 22 (-5) |
| leuctra | 0 | scripted | 47 | 47 (+0) | 33 (-14)! | 40 (-7)! |
| leuctra | 1 | turtle | 3 | 3 (+0) | 2 (-1) | 3 (+0) |
| leuctra | 1 | counter | 29 | 27 (-2) | 25 (-4) | 27 (-2) |
| leuctra | 1 | greedy | 37 | 29 (-8)! | 47 (+10) | 45 (+8) |
| leuctra | 1 | scripted | 37 | 29 (-8)! | 47 (+10) | 45 (+8) |
| mohacs | 0 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| mohacs | 0 | counter | 34 | 23 (-11) | 28 (-6) | 48 (+14)! |
| mohacs | 0 | greedy | 35 | 44 (+9) | 27 (-8)! | 26 (-9)! |
| mohacs | 0 | scripted | 2 | 2 (+0) | 1 (-1) | 1 (-1) |
| mohacs | 1 | turtle | 0 | 0 (+0) | 0 (+0) | 0 (+0) |
| mohacs | 1 | counter | 12 | 11 (-1) | 13 (+1) | 11 (-1) |
| mohacs | 1 | greedy | 54 | 57 (+3) | 56 (+2) | 51 (-3) |
| mohacs | 1 | scripted | 48 | 52 (+4) | 49 (+1) | 44 (-4) |

`*` Classic cell outside its target. `!` gate failure. Failures: 19


## Open items (not done in this pass)
1. **`aiDamagePercentWithGeneral`** is the specified lever for the player/AI pairing swings in sweep B (worst: Marathon s1 scripted -9 to -19, Leuctra s0 scripted -14, Mohacs s0 counter +14). No battle file sets it yet; tune it per side next, using sweep B with `--ai-general <id>` per pair (check 4 of 2.4).
2. Marathon side 1 and several Leuctra/Cannae cells already fail their bands in Classic; the generals do not fix them and were not meant to.
3. The home bonus is inert (0). Re-introduce it with a lever finer than 1 start morale if the owner wants it.
4. Wellington has no battle of his era or home yet (Waterloo), so he is passive-plus-ability only in these tables.
5. Cells at 400 runs have about 2.5 points of noise; re-run borderline cells at 1000 before shipping any paid general.
