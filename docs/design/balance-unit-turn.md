# Balance pass: unit-turn variants, 2026-12-17

Stage 3 of `unit-turn-plan.md`: the AI for unit-turn battles, the BalanceRunner unit-turn mode, and two tuned variants of Vienna and Waterloo (`vienna_unit`, `waterloo_unit`). Classic battle files, goldens and leaderboards are untouched.

Tool: `dotnet run -c Release --project tools/dotnet/BalanceRunner -- --battle Assets/Game/Resources/Battles/vienna_unit.json --human turtle|counter|greedy --runs 100` (per side) and without `--human` with `--runs 200` (AI vs AI). Targets are the same as for Classic (balance-2026-12-13.md): turtle <=15, counter <=35, greedy 35-65, AI vs AI each side 35-65. Cells are win % for side 0 / side 1 (Vienna: Relief army / Ottoman army; Waterloo: French / Anglo-allied). Runs are deterministic (seeds 1..N). The AI-vs-AI quirk still holds: side 0's `aiDamagePercent` is ignored there.

## What was built
- **AI (`EnemyAI.DecideOne`).** In a unit-turn battle the AI's order passes through `UnitTurnStance`; Classic returns exactly what it did (a test checks no Classic AI order carries a stance). Scripted orders (the historical opening plan) are never replaced.
  - **Wait**: a mounted formation that is about to *charge* a foot target from the front (no flank or rear on offer), is not in contact, and whose target is not yet engaged, waits if a friend later in the queue plans an attack or charge on the same target (its own `DecideOne`, script included). Cavalry then charges last, after the foot has hit. At most one waiting formation per side per round; a formation waits once per round (the core rule).
  - **Defend**: a formation that would Hold with an enemy within 2 hexes defends if it stands on strong ground (defence >= 135%), on its own objective, or has more than one more enemy than friends within 3 hexes. Defend costs nothing over Hold in the rules (the extra cut is 1/1.15 of frontal damage), so the AI takes it whenever it holds under threat. "A general's turn" is not modelled (the AI has no per-general activation); objective hexes stand in for it.
  - Measured use (seeds 1-4, AI vs AI): 0 to 1 Waits per Vienna game (Polish hussars) and 2 per Waterloo game (the Cuirassiers among them); Defend is used by holding formations once the lines meet. Tests: both stances occur over six seeds of each variant; never two Waits per side in a round; Wait is under 5% of activations.
- **BalanceRunner.** `--unit-turn` forces a battle file into unit-turn mode (the `*_unit` files already say so, so it is only needed for what-ifs on Classic files). Works with `--human`, plain AI vs AI, `--watch` and `--sweep` (with `--unit-turn` the sweep covers only the unit-turn entries of `index.json`; without it, only the Classic ones). Proxies act per activation: **turtle** defends every activation, **counter** is the AI's choice with every Move turned into Defend, **greedy** is the AI's choice without the script, **scripted** is the full AI. Knobs for A/B runs: `--no-stances` (the unit-turn AI as it was before Stage 3) and `--stances <mask>` (1/2 Defend side 0/1, 4/8 Wait side 0/1).
- **Variants.** `vienna_unit.json` and `waterloo_unit.json` are copies of the Classic files with `"turnMode": "unit-turn"` and a new id (underscore, not hyphen: board and leaderboard ids allow letters, digits and underscore only). `index.json` lists them with `"mode": "unit-turn"` and `"base": "vienna"` / `"waterloo"`. `BattleCatalog.FromJson` leaves them out unless called with `includeUnitTurn: true`, so the current select screen (which cannot play unit turns) does not list them; the unit-turn UI, tests and BalanceRunner pass true. `CatalogEntry.BaseId` is what the select screen needs to show one card with two modes.
- **Boards.** `EraCatalog.HasOnlineBoards` is false for any id ending `_unit`. In core: `ScoreSubmission.TurnMode` and `CanPostOnline`; `OnlineService.Report` records a unit-turn result on the device only on a `_unit` board (`BoardKey.UnitTurnSuffix`) and never queues or sends it; named on a Classic board (also if a UI maps the variant to its base card) it is dropped, so it can enter neither the Classic personal best nor the shared board; `ReplayVerifier.Matches` refuses any unit-turn definition or claim. A unit-turn save also never verifies against the Classic battle (the battle id differs, and so does the turn mode). The UI that builds the submission must set `TurnMode` from the definition.

## Results (before and after)

"Before" is the new variant file with the Classic scenario values and the Stage 1-2 AI (`--no-stances`). "Interim" is the Classic scenario values with the new AI. "After" is the shipped variant.

| Battle | Style | Side 0 before | Side 0 interim | Side 0 after | Side 1 before | Side 1 interim | Side 1 after | Target |
|---|---|---|---|---|---|---|---|---|
| vienna_unit | turtle | 0 | 0 | 0 | 0 | 0 | 0 | <=15 |
| vienna_unit | counter | 32 | **36** | 23 | 10 | 15 | 5 | <=35 |
| vienna_unit | greedy | 40 | 36 | 44 | 47 | 48 | 49 | 35-65 |
| vienna_unit | AI vs AI | 38 | 37 | 49 | 61 | 62 | 51 | 35-65 |
| waterloo_unit | turtle | 0 | 0 | 0 | 0 | 1 | 0 | <=15 |
| waterloo_unit | counter | 4 | 5 | 5 | 7 | 6 | 23 | <=35 |
| waterloo_unit | greedy | 51 | **79** | 46 | **6** | **0** | 55 | 35-65 |
| waterloo_unit | AI vs AI | 62 | **93** | 56 | 38 | **7** | 44 | 35-65 |

Reading: with the Stage 1-2 AI and Classic values Vienna was already in band (Waterloo was not: Anglo greedy 6). The new AI is stronger on its own (Waiting cavalry avoids bad first charges), which pushed Waterloo far out of band (French 79 and 93) and left Vienna's Relief counter one point over. All cells are inside the targets after tuning.

## Changes (scenario levers only; no army size, position, map, objective, text or ledger fact changed)
| Battle | Change |
|---|---|
| vienna_unit | Relief `aiDamagePercent` 65 to 70; Ottoman 178 to 176; Ottoman Janissary foot (`o_jan_f`) holds on turns 1 and 2 (two new aiScript entries) |
| waterloo_unit | French `aiDamagePercent` 114 to 60; Anglo-allied 110 to 140. `difficultyTag` is left as in Classic (it is the player-facing "how hard is this side to play" label, and the French seat is still the harder one: greedy 46 vs 55, counter 5 vs 23) |

A test (`Variants_DifferFromTheirBattleOnlyInScenarioLevers`) compares each variant with its Classic file and allows only id, turnMode, `aiDamagePercent`, `difficultyTag`, `quality` and `aiScript` to differ.

## What moves which cell (measured)
- Vienna: the Ottoman percent moves greedy-Relief and AI vs AI together, and in unit-turn the counter proxy does as well as the greedy proxy as Relief (the Relief line holds and defends while the Ottomans walk into it), so no percent alone gets counter <=35 with greedy >=35 (162-178 gave counter 59-36, greedy 33-27). A two-round hold of the Ottoman Janissary foot separates them (counter-Relief 36 to 23 at 176 with greedy 44). Holds of the cavalry or horse archers swing the result by 60 to 90 points and were not used.
- Waterloo: the French percent (side 0) moves only the Anglo-human cells; the Anglo percent (side 1) moves AI vs AI and the French-human cells. Anglo 140 centres AI vs AI (56/44) and French greedy (46); French 60 gives Anglo counter 23 and greedy 55.
- Wait is the sensitive part of the new AI. Over a few games it changes about one formation's timing per battle, but moves cells by 20 to 30 points (Waterloo AI vs AI French 62 to 93 with Wait on for the French only). It helps the side that uses it, so it is a real tactic, not a self-harm. Vienna with `--stances 3` (Defend only) is within 2 points of the no-stance numbers.

## Classic unchanged
Re-run after the change: Vienna greedy 54/38 and AI vs AI 54/46, Waterloo greedy 48/53 and AI vs AI 51/49, Cannae AI vs AI 55/45: identical to balance-2026-12-13.md. Core tests (311) green, `GoldenTests.AncientBattlesAreBitIdentical` included.

## Fragility and caveats
- Cells that sit near an edge: Vienna greedy Relief 44 and counter Relief 23 (steep: 172 to 180 on the Ottoman percent moves counter 35 to 11); Waterloo French percent has a cliff between 58 and 64 (Anglo greedy 75, 55, 36, 12 at 58, 60, 62, 64). Any change to the AI, to Wait/Defend rules or to combat moves them; re-run after each such change.
- Waterloo's French AI at 60 percent is a big handicap compared with Classic (114). It is the price of the stronger AI and the Anglo 140; the generals sweep (`--sweep --unit-turn`) was not run in full, only a smoke run (20 runs, one general) to check the mode works.
- Defend and the Wait/Defend triggers are scenario values (`DefendThreatRange = 2`, `OutnumberRange = 3`, strong ground 135%); they were chosen small, not tuned.
- Turtle and counter proxies defend instead of holding; a proxy that never defends would be weaker, so the table is the harder test. Real players also have Wait; no proxy waits on purpose beyond what the AI chooses.
- Not done: Austerlitz, Constantinople and the ancient battles have no unit-turn variant; leaderboards for unit-turn (there are none); the Stage 5 sweep over generals.

## All battles, 2026-12-23 (PR #107)

Seven more variants, tuned with scenario levers only and re-run together after merging (100 runs per human cell, 200 AI vs AI; side 0 / side 1; all inside the targets). Before the tuning the untuned copies were far outside (Cannae Rome 97% AI vs AI, Thermopylae Persia 100%, Mohacs Ottoman 96%).

| Battle | turtle | counter | greedy | AI vs AI | Levers changed |
|---|---|---|---|---|---|
| cannae_unit (Carthage / Rome) | 0 / 0 | 21 / 21 | 40 / 48 | 41 / 59 | Carthage aiDamagePercent 168, Rome 85 added, Carthage aiScript removed |
| marathon_unit (Athens / Persia) | 0 / 2 | 35 / 34 | 38 / 38 | 37 / 62 | Athens 97, Persia 134, Persian quality +6 |
| thermopylae_unit (Greeks / Persia) | 11 / 0 | 16 / 12 | 37 / 42 | 40 / 59 | Greek 126 and quality 123, Persia 90, Greek holds and withdraws removed except Phocians |
| leuctra_unit (Thebes / Sparta) | 0 / 8 | 18 / 4 | 47 / 51 | 46 / 54 | Thebes 80, Sparta 166, Thebes turn 1-3 holds removed |
| mohacs_unit (Ottoman / Hungarian) | 0 / 0 | 30 / 23 | 53 / 37 | 45 / 54 | 68 / 150, Ottoman azab holds turns 1-3 |
| constantinople_unit (Defenders / Ottoman) | 0 / 0 | 30 / 0 | 45 / 50 | 42 / 58 | 136 / 98 |
| austerlitz_unit (French / Russo-Austrian) | 0 / 0 | 9 / 12 | 40 / 47 | 40 / 59 | French 104, Russian 84, French quality +5 |

Fragile cells (1 to 3 points of margin, and cliffs where one point of AI strength moves a cell by 10 to 50 points): Marathon (Athens counter exactly 35, Persia counter 34), Thermopylae (Greek greedy 37, AI vs AI Greek 40; Persia 91 to 92 swings counter 70 to 18), Mohacs Hungarian greedy 37, Constantinople Ottoman percent cliff between 136 and 140, Cannae percent cliffs between 166 and 167 and 84 and 85, Austerlitz side 1 jumps 46 to 70 between 84 and 82. Any change to the AI, Wait or Defend, or combat means re-running all nine variants. Vienna and Waterloo were not re-run in this pass.

## Zama (2026-12-23)

`zama` (Classic) and `zama_unit`: Rome / Carthage as human side; levers and before/after in the ledger section "As built" of `docs/battles/ledgers/zama.md`. Classic turtle 0/0, counter 20/1, greedy 53/47, AI vs AI 51/49; unit-turn turtle 0/0, counter 12/13, greedy 55/56, AI vs AI 55/44. Levers: aiDamagePercent (Classic 130/124, unit 68/172), Carthaginian quality 116 in the unit file, no Rome aiScript, elephants morale 90 (shared).

## Zama and Carrhae, 2026-12-24

Both are new battles with a Classic and a unit-turn file (side 0 / side 1 win %; 100 runs per human cell, 200 AI vs AI; all inside the targets, re-run by the App dev session after merging).

| Battle | turtle | counter | greedy | AI vs AI |
|---|---|---|---|---|
| zama (Rome / Carthage) | 0 / 0 | 20 / 1 | 53 / 47 | 51 / 49 |
| zama_unit | 0 / 0 | 12 / 13 | 55 / 56 | 55 / 44 |
| carrhae (Parthia / Rome) | 0 / 0 | 29 / 23 | 44 / 43 | 40 / 59 |
| carrhae_unit | 0 / 0 | 32 / 34 | 36 / 42 | 43 / 57 |

Fragile: Zama Carthage greedy swings sharply with Rome's aiDamagePercent; Carrhae unit-turn cells have 1 to 3 points of margin and every Parthian hold in its script moves AI vs AI by 10 to 40 points. Levers and departures from the ledger proposals are in each ledger's "as built" section. Any AI, Wait or Defend, or combat change means re-running all eleven unit-turn variants.

## History-weighted gate, 2026-12-25 (replaces the symmetric 35-65 band)

The owner pointed out that the old gate ignored history: both sides had to win 35 to 65%, so the side that lost historically won about half the time. The gate now uses `historicalWinner` in each battle file (`difficultyTag` "Hard" marks the historical loser; Mohacs was tagged the wrong way round and is fixed). `BalanceRunner --symmetric` restores the old band.

| Cell | Historical loser | Historical winner |
|---|---|---|
| Normal turtle | 15 or less | 15 or less |
| Normal counter | 35 or less | 80 or less (may not beat the greedy ceiling) |
| Normal greedy and AI vs AI | 20 to 40 | 60 to 80 |
| Cadet greedy (`--cadet yes`) | 45 to 70 | 75 to 95 |
| Cadet turtle | 25 or less | 25 or less |
| Cadet counter | 60 or less | no cap |

Cadet (the easy level) was a walkover: +15% dealt and -15% taken gave the player 85 to 100% in nearly every battle, the historical loser included. `Combat.CadetPlayerDealtPercent/TakenPercent` are now 104/96. At 102/98 23 Cadet cells fail (too little lift for the loser), at 104/96 two do. Cadet games never go online; the Cadet lines of GoldenTests were re-recorded.

All 22 battle files were retuned with scenario levers only (aiDamagePercent, quality, aiScript). Before: 79 cells outside the new gate. After: 2 (known exceptions below). Per-battle before/after tables, levers and fragile cells are in each ledger's "Battle files and balance values as shipped" section. Goldens re-recorded: the Classic lines of cannae, marathon, thermopylae and leuctra changed, so the live ancient leaderboards see a rule change (Classic mohacs, constantinople, austerlitz, vienna and waterloo boards too, although they have no goldens).

Known exceptions (Cadet turtle for the historical loser, limit 25): leuctra_unit Sparta 73, marathon Classic Persia 34. A passive loser wins on Cadet in those two files; closing them with scenario levers broke the loser's Cadet greedy cells, and a weaker Cadet constant breaks many more.
