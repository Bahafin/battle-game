# Era engine, Phase B: build notes (line infantry, square, terrain, reserves)

Status: built on branch `claude/jolly-kapitsa-3308fc`, 2026-12-06. Implements the Core part of Phase B of `era-engine-extensions.md`. No battle is built (they need fact ledgers first) and no Unity/IMGUI file was touched.

## 1. Ancient and Mohács results unchanged

- `GoldenTests` (576 seeded runs) pass bit-identical; no golden data was re-recorded. Mohács still gives scripted 2 % / 98 % and greedy about 39 % / 54 % (100 runs).
- Every new rule is gated on a trait (`Square`) or a field no old battle sets (`arrives`, `lockedUntil`, the three new terrain characters).

## 2. What was built

| Area | Change |
|---|---|
| `line` profile | Infantry class, 4 MP, Att 10, Def 10, Charge 20, Init 2, traits Firearm + **Square**. New `UnitProfile.Square`. |
| Square (automatic, no order) | At the start of a turn, a **holding** `Square` unit with an active enemy `Mounted` unit within **3** hexes (`Combat.SquareRadius`) is `InSquare` for that turn. Against horse: always Front (no flank/rear multiplier or morale hit), no charge bonus, damage taken x50. Against gun fire: x130. Its own strikes: x50. A charge into a square still meets the closing volley. `InSquare` is cleared at the end of every turn, so it is not in the fingerprint and previews never see a stale square. |
| Terrain | `Town` (`T`), `Works` (`E`), `Slope` (`S`). Move foot/mounted/guns: Town 3/6/3, Works 4/8/6, Slope 3/3/4. Melee defence 140/135/110; fire defence 160/140/150 (a slope hurts fire far more than steel). All passable. |
| Reserves | `FormationState.Reserve` (appended to the enum). `units[].arrives` (2..MaxTurns-1). A reserve is off the map, `OnField` and `IsActive` are false, orders and deployment are refused. It arrives at the start of its turn (in `BeginTurn`, before orders and events) at its `at` hex, else the nearest free passable hex within 2 (distance, then row, then column), else it waits a turn. No random numbers. **Reserve strength counts as active** (`ActiveStrength`), as recommended in the design doc. |
| Locked units | `units[].lockedUntil` (2..MaxTurns): the unit holds and takes no orders on earlier turns. `BattleSession.TryIssueOrder` refuses ("held in reserve until turn N", which the ReplayVerifier treats as fatal); the resolver drops scripted and AI orders; `EnemyAI` returns Hold. A routing locked unit may still rally. |
| Validator | `arrives` 2..MaxTurns-1; `lockedUntil` 2..MaxTurns and after the arrival turn; a reserve is exempt from the deployment-zone and shared-hex checks but its entry hex must be enterable. Reserves count toward the 6-12 units per side. |
| AI | Item 3: estimates plan for a Square target with horse near as squared (`WouldSquare`, temporary flag, always restored); horse is not lured by a flank bonus against a square. Item 4: `HoldScore` +150 for a Square unit with horse within 3. Item 5: `HoldScore` +150 when standing on terrain with melee defence >= 135 (Town, Works) with an enemy within 3. Hill and Forest are below the threshold, so ancient battles are unchanged. |
| Manual (`RulesReference`) | `line` appears automatically in the unit table with a new trait line ("Forms square: ..."), `square` is exported in `manual-tables.json` (regenerated), and the three terrains appear in the terrain table with their fire-defence difference in the "against arrows" rule. |
| BalanceRunner | `L` for line in the text map; new terrain characters come from `TerrainRules.ToChar`. |

Not done (by design): `setTerrain` events, `Wall`/`Gate`/`Breach` (Phase C), unit-scoped events, raising `MaxUnitsPerSide` (owner call), SaveData changes (none needed), the battles themselves.

## 3. Tests

234 tests in `dotnet test` (209 before). New `PhaseBTests` (25): line profile, square radius and every multiplier, square only when holding and only with horse at the turn start, closing volley into a square, AI holds / plans for squares and towns, terrain tables and fire defence, reserve arrival (no RNG draw, fallback hex, waits), strength accounting, session refusals, locked units, ReplayVerifier rejecting an order to a locked unit, a reinforced battle saved, resumed and verified, loader and validator cases, manual rows. `RulesReferenceTests` unit count 8 -> 9.

## 4. Unity work and strings for the design lead (nothing here was touched)

1. **Reserve units are drawn today.** `BattleView.cs` line ~1011 treats everything but Destroyed/Fled as on the field, and `BattleView.cs` ~889 has no label for the new state. Hide `Reserve` tokens (use `unit.OnField`), add a "reserve marker / arrival arrow" for the hex they will enter, and add `state.reserve`.
2. **Arrival event.** Arrivals are logged as `BattleEventKind.Message` with `UnitId` and `From` set and text "<name> arrives", so the log shows them; use that for the arrival animation.
3. **Square badge.** `Formation.InSquare` is only true while a turn resolves, so for the badge call `Combat.WouldSquare(state, unit)` when the unit's order is Hold (or none).
4. **Locked unit badge.** `Formation.LockedUntil > state.Turn` -> "Held until turn N"; `TryIssueOrder` already returns that text.
5. **Terrain tiles and colours:** `ArtKit.TerrainColor` / `ArtKitProps` fall back to Plain for Town, Works and Slope. Needs art for 3 tiles.
6. **Unit icon and name:** `type.line` in `en.txt` ("Line infantry"), plus the icon (the letter fallback for unknown profiles is in `UnitToken`, add `L`).
7. **Manual strings** come from `RulesReference`: new unit row `line`, new trait text "Forms square: ...", terrains `town`, `works`, `slope` (ids from `IdOf`); `manual-tables.json` and the token keys need `town`, `works`, `slope`, `line` entries wherever the manual maps ids to art or localized names.

## 5. Notes for the battle sessions

- Numbers are the design doc's starting values; only battle data has been tuned elsewhere (Mohács), nothing yet for Napoleonic play. Expect turtle to be the proxy at risk (firearms plus square reward Hold). First levers: `aiDamagePercent`, strengths, then a `HoldFirePercent` retune (affects Mohács too, so re-sweep it).
- A reserve's `at` hex does not need to be in a deployment zone, but it must be enterable by that profile.
- Waterloo with the Prussians needs the unit-cap decision (12 vs 14).
