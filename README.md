# Historical Battles

Turn-based tactics on a hex map. Command either side of a famous battle in 10-15 minutes and get graded against the real commander's result.

Design and plan: the "Historical Battles Game: Developer Handover Plan" doc.

## Layout

```
Assets/Game/Core/                 Game rules in plain C#, no Unity types (BattleGame.Core.asmdef, noEngineReferences)
  Hexes/    flat-top axial hex math, odd-q offset coordinates in data files
  Rules/    terrain, unit types and the counter table, orders
  Data/     battle file model, JSON loader, validator
  Sim/      battle state, pathfinding, combat, morale, turn resolution, objectives
  AI/       scored-move enemy AI plus scripted historical orders
  Scoring/  five-category score, historical benchmark, verdict, career rank
  Session/  BattleSession (the API the UI calls) and versioned saves
Assets/Game/Resources/Battles/    one JSON file per battle (cannae.json)
Assets/Game/Tests/EditMode/       NUnit tests; run in Unity's Test Runner or with dotnet
tools/dotnet/                     dotnet projects that compile the same files without Unity
  BalanceRunner/                  AI-vs-AI batch runs and a text view of one battle
```

## Running without Unity

Needs the .NET 8 SDK.

```bash
cd tools/dotnet
dotnet test                                                    # all rules and scoring tests
dotnet run --project BalanceRunner -c Release -- --runs 200    # side balance, AI vs AI
dotnet run --project BalanceRunner -c Release -- --watch 3     # watch one battle as a text map
```

The core project targets netstandard2.1 with C# 9, the same as Unity, so code that builds here builds in Unity.

## Opening in Unity

Install the current Unity LTS through Unity Hub, then use **Add project from disk** on this folder. Unity creates `ProjectSettings/`, `Packages/` and `.meta` files the first time. The tests then appear under Window > General > Test Runner > EditMode.

## Rules in brief

- **Turn:** both sides give orders, then formations act one at a time: cavalry, then ranged, infantry and heavy infantry, alternating sides. A morale phase follows.
- **Orders:** Hold (fight to the front, +25% defense), Move, Attack, Charge (bonus after moving, cancelled by heavy infantry from the front), Withdraw, Rally.
- **Counters:** cavalry beats ranged, ranged beats heavy infantry, heavy infantry beats cavalry.
- **Position:** flank attacks deal 1.5x damage and rear attacks 2x, with extra morale loss. Attacks from the rear get no return strike.
- **Morale:** 45 or below is Shaken; 20 or below Routs. A rout costs adjacent friends 10 morale. A unit surrounded on three sides, or front and rear, loses 10 morale per turn. Routers flee to their own map edge.
- **Determinism:** integer math only, SplitMix64 random numbers. A save is the seed plus the player's actions, and loading replays them.

## Adding a battle

Write a new JSON file in `Assets/Game/Resources/Battles/`; no code changes are needed. `BattleValidator` checks the file: weights sum to 100, 6-12 formations per side, units in their deployment zones, 8-12 turns, sources listed. The `historical` block of each side is run through the same score formula to produce the commander's benchmark.

## Status

- **M1 core rules: done.** Terrain, unit types, flanking, morale, orders, deterministic simulation, scoring, verdict, rank, saves, a battle validator and the Cannae data. 39 tests pass, including a same-seed-same-result check and save/resume.
- **Not started:** M0 Unity scene (hex rendering, tap input, phone build), the deployment UI, the tutorial and the result screen.
- **Known:** in 200 AI-vs-AI Cannae runs Rome wins 91% (target 35-65%, an M3 acceptance check). The heavy legions break the Gallic centre too fast. Tune it with the BalanceRunner.
