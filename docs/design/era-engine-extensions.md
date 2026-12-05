# Refought: engine extensions for gunpowder and Napoleonic battles (design proposal)

Status: proposal, 2026-12-04. Nothing is built and **no number here has been run through the BalanceRunner**. Every value is a starting value for a sweep. Claims about code come from reading `Assets/Game/Core` today; claims about history come from the research sheets in `docs/battles/` (which are themselves mostly [UNVERIFIED]).

Read with: `Core/Rules/UnitType.cs`, `Terrain.cs`, `Order.cs`; `Core/Sim/Combat.cs`, `Morale.cs`, `TurnResolver.cs`, `Pathfinder.cs`, `Tactics.cs`, `BattleMap.cs`, `BattleState.cs`; `Core/AI/EnemyAI.cs`; `Core/Data/*`; `Core/Session/SaveData.cs`; `Core/Online/ReplayVerifier.cs`; `tools/dotnet/BalanceRunner/Program.cs`; `docs/design/generals.md`; `docs/battles/{mohacs-1526,vienna-1683,constantinople-1453,austerlitz-1805,waterloo-1815}-research.md`.

## 0. Summary

- **Minimal engine set (7 concepts):** (1) unit *profiles* with trait flags in place of `Type ==` checks, keeping the 4 counter classes; (2) *fire* combat (volley at range 1, return fire, closing volley on a charge); (3) *guns* (move-or-fire, canister falloff, morale shock); (4) automatic *square* on Hold against cavalry; (5) per-unit *quality* percent; (6) terrain table split into melee/fire defence plus *impassable* and 6 new terrains; (7) *timed units and scripted terrain changes* (reinforcements, locked units, breaches).
- **No new orders.** Square, limber/unlimber and fire control all fall out of Hold / Move / Attack / Charge. SaveData's order format does not change.
- **Ancient battles stay bit-identical** (every new rule is gated on a trait or field the four ancient types and battles do not have). This is the first test to write and the one that protects live `cannae_s0` scores.
- **Phase A: Mohács 1526** (concepts 1-3, 5, part of 6). **Phase B: Austerlitz, Waterloo, then Vienna** (4, rest of 6, 7). **Phase C: Constantinople** (walls + scripted breaches; no siege mini-system).
- Effort: about **46-52 focused days** in total, of which about **19-20 days are engine work** in Core (including tests); the rest is battle content, balance sweeps and UI/art hooks.

## 1. Units

### 1.1 Why profiles, not new enum values

`UnitType` is used as an index or tested by value in many places. Adding enum members silently breaks each one:

| Site | Today | Breaks how |
|---|---|---|
| `UnitRules.Counter[,]` | 4x4, indexed by `(int)Type` | grows N², every new row is a balance surface |
| `TurnResolver.InitiativeOrder` | `for cls = 0..3` | a unit with Initiative 4 never acts, silently |
| `TerrainRules.MoveCost` | `mounted = type == Cavalry` | sipahi or cuirassiers as a new type walk like foot |
| `TurnResolver.Execute` Withdraw | `Cavalry ? 2 : 1` steps | same |
| `MoralePhase` cut-down | `e.Type == Cavalry` | new horse never cuts down routers |
| `Combat.ComputeLosses` spear rule | `target.Type == HeavyInfantry` | pike profiles lose it |
| `Tactics.IsRanged` | `Range > 1 && Type == Ranged` | horse archers / guns lose hold-fire and the no-charge rule |
| `BalanceRunner.Draw` | `"IHCR"[(int)u.Type]` | IndexOutOfRange on a 5th type |
| Unity: `UnitToken.Letter`, `ArtKit.IconMaterial`, `BattleView.TypeName`, order-button count (`_selected.Type == Ranged`) | 4-way switches with defaults | new units show as plain infantry, guns get a Charge button |

**Proposal:** keep `UnitType` as the 4 **counter classes** (Infantry, HeavyInfantry, Cavalry, Ranged; no change to the matrix). Add an immutable `UnitProfile` (static instances in `UnitRules`, rules stay in code): `Id`, `Class` (UnitType), the existing `UnitStats` fields, and traits. `Formation` gets `Profile`; `Formation.Stats` returns the profile's stats. Each `Type ==` site above becomes a trait test (`Mounted`, `Spear`, `Range > 1`...). The 4 ancient profiles carry exactly today's numbers and traits, so they behave identically. Battle JSON keeps `"type"`; `UnitRules.Parse` maps the new names to profiles. Side effect: `generals.md`'s `int[4]` per-type modifiers stay valid (they index the class).

### 1.2 Traits (new fields on the profile)

| Trait / field | Meaning | Ancient profiles |
|---|---|---|
| `Mounted` (bool) | mounted move costs, 2-step withdraw, cut-down of routers, triggers squares | Cavalry: true |
| `Spear` (bool) | frontal charge bonus zeroed (today's HeavyInfantry rule) | Heavy: true |
| `Firearm` (bool) | Attack / Hold on an adjacent enemy is a **volley** (fire), not melee; Charge is still melee (bayonet, lance) | none |
| `Guns` (bool) | artillery: cannot strike after moving; fires at range 1-3 with falloff; adds morale shock; retaliates with canister | none |
| `Square` (bool) | forms square when holding near enemy horse (section 1.5) | none |
| `CanChargeFromRange` (bool) | a Range > 1 unit that may still Charge into melee (horse archers) | none |
| `FirepowerPercent` (int) | multiplies the striker's fighting strength (guns: few men, much damage) | 100 |

Per **unit** in the battle file (not per profile): `"quality": 80-125` (default 100), one more `Pct` step on damage dealt, placed right after the counter step. This is how janissaries, the Old Guard, cuirassiers, winged hussars and green levies differ, together with the existing per-unit `morale`.

### 1.3 New profiles (5) and how every requested role maps

| Profile id | Class | MP | Att | Def | Range | Charge | Init | Traits | Starting values (untested) |
|---|---|---|---|---|---|---|---|---|---|
| `musketeers` | Infantry | 4 | 10 | 9 | 1 | 15 | 2 | Firearm | arquebusiers, janissaries, 1683 musketeers |
| `line` | Infantry | 4 | 10 | 10 | 1 | 20 | 2 | Firearm, Square | Napoleonic line, grenadiers, Guard |
| `pike_shot` | HeavyInfantry | 3 | 11 | 13 | 1 | 10 | 3 | Spear, Firearm | Landsknechte, Imperial pike-and-shot, tercio-style blocks |
| `artillery` | Ranged | 2 | 10 | 4 | 3 | 0 | 1 | Guns, FirepowerPercent 300 | field guns, bombards |
| `horse_archers` | Cavalry | 8 | 9 | 7 | 2 | 30 | 0 | Mounted, CanChargeFromRange | sipahi, akinji, Tatars, Cossacks |

| Requested role | Maps to | New engine? |
|---|---|---|
| Line infantry with musket volleys | `line` (Napoleonic) / `musketeers` (earlier) | volley rule (1.4) |
| Pike-and-shot | `pike_shot` (one token; mixed units are not modelled) | none beyond Firearm |
| Artillery with range, limited movement | `artillery` | Guns rule (1.4) |
| Light infantry / skirmishers | existing `ranged` (range 2), reskinned per era | none |
| Horse archers / sipahi | `horse_archers` | CanChargeFromRange |
| Heavy cavalry shock, cuirassiers, hussars | existing `cavalry` + `quality` 110-120 | quality only |
| Janissaries (elite) | `musketeers` + quality 115, morale 90 | quality only |
| Grenadiers / Guard | `line` + quality 110-120, morale 90-95 | quality only |
| Siege engines | `artillery` for the guns on the map; breaching itself is **scripted** (section 2.3) | none |

Rejected: **ammunition** and **reload** (a turn is already one exchange of fire; tracking shots adds UI and a hidden resource for no decision); **dragoons** (use `cavalry`); **separate light cavalry** (use `cavalry` with quality 90).

### 1.4 Fire combat rules (where they go in `Combat`)

`ComputeLosses(..., bool ranged, ...)` becomes `bool fire`. Today `ranged = distance > 1` in `Resolve`; the new rule is `fire = distance > 1 || striker.Profile.Firearm && !charge || striker.Profile.Guns`. With no Firearm or Guns unit on the map this equals today's value.

1. **Base:** non-firearm fire keeps `RangedBase` 60. A volley (Firearm, distance 1) uses new `FireBase` 70. Guns use `FireBase` times a range step: **150 / 100 / 60 % at distance 1 / 2 / 3** (canister, round shot, long range). Fire skips the terrain `AttackPercent` step, exactly as ranged does now.
2. **Retaliation after a fire strike at distance 1:** only a defender with Firearm or Guns answers (return fire, `RetaliateFrontPercent` 50, as fire). A non-firearm defender gets nothing back, as at range today. Distance > 1 keeps "no retaliation".
3. **Closing volley on a Charge:** if the target has Firearm or Guns, is Ready (not Shaken), and is hit from the Front, it fires first at `ClosingVolleyPercent` **50** (its own Rng roll). The charge then resolves if the charger is still active. This is the "charge vs musket fire" trade-off: a charge does more than a volley (melee base 80 + charge bonus) but pays a volley on the way in.
4. **Guns:** cannot strike if they moved this turn (`moved > 0` is already known in `Execute`); they cannot Charge. When attacked in melee from the front they retaliate with canister (fire, distance-1 step 150 %, at the usual 50 %). From the flank or rear they are overrun as now (Def 4, Ranged class: cavalry counter 150).
5. **Morale shock:** a Guns hit costs the target `GunMoraleHit` **+3** morale on top of the loss-based hit (like `FlankMoraleHit`).
6. **Horse archers:** Attack shoots at range 2 (`Tactics.BestAttackHex` ranged branch, which already avoids enemy ZOC). Charge picks a melee hex and applies the charge bonus; `Execute`'s `charge = ... && !IsRanged(u)` becomes `&& (!IsRanged(u) || u.Profile.CanChargeFromRange)`, and `BestAttackHex` takes a `meleeOnly` flag for that case.
7. **Flank/rear:** unchanged (150 / 200, morale 8 / 15). They already punish a line caught in the flank; no new number is needed.

Worked example (untested arithmetic): a 1,500-strong battery (fighting strength x3 = 4,500) at distance 2 on a `line` unit (Def 10, class counter Ranged→Infantry 110): 4500 x 70 x 10/10 x 1.10 / 1000 ≈ **346** men plus 3 extra morale, with no reply. A 5,000-man `line` volley at distance 1 on another line: 5000 x 70 / 1000 = **350**, with **175** back. A charge by the same unit: closing volley costs about 175 first, then 5000 x 80 x 1.20 / 1000 = **480** dealt and 200 back.

### 1.5 Square (automatic, no new order)

At the point where `TurnResolver.Resolve` declares holding ("before anyone moves"), a holding unit with the `Square` trait is marked `InSquare` for the turn if any active `Mounted` enemy is within **3** hexes. While `InSquare`:
- against a Mounted striker: position counts as Front (no flank/rear multiplier or morale hit), the charge bonus is 0 (the existing spear-rule line), and damage taken is multiplied by `SquareVsHorsePercent` **50**;
- against Guns fire: damage taken x **130** (squares were artillery targets);
- its own strikes x **50** (it cannot advance or volley as a line).

`InSquare` is per-turn state like `Holding`, recomputed each turn, so it does not enter the fingerprint. The UI shows a square badge on the token when Hold is pending and horse is within 3 hexes.

### 1.6 Effect on the balance proxies (expected, untested)

- Ancient battles: **no change** (gated). The CI proxy matrix for the four battles must stay identical; this is checked by the golden-fingerprint test, not by eye.
- **Turtle is the target most at risk.** A holding firearm unit volleys whatever stands in its front arc at `HoldAttackPercent` 75 with no reply from non-firearm attackers, and squares make holding safe against horse. Expect turtle win rates to rise in gunpowder battles. Levers, in order: battle data (`aiDamagePercent`, strengths), a separate `HoldFirePercent` (start 75, try 60), then the square radius.
- **Counter** (attack what you can reach, never advance) gains from guns with range 3. Watch it against the ≤ 35 % bound.
- **Greedy** should drop a little: charging into firearms now costs a closing volley, which the greedy proxy estimates only if the AI estimate includes it (section 4.4).

## 2. Terrain

### 2.1 Table changes

`TerrainRules` gets `FireDefensePercent(t)` beside `DefensePercent(t)` (equal for the six existing terrains, so ancient results do not move), and `MoveCost` may return `Impassable`. **Pathfinder line 56 currently lets a unit always enter one hex even when the cost is over budget**, so a large cost is not a wall: `Pathfinder.Reachable` must skip `Impassable` before that rule.

New terrains (appended to the `Terrain` enum; new map characters):

| Terrain | Char | Move foot / mounted / guns | Melee def | Fire def | Use |
|---|---|---|---|---|---|
| `Water` | `W` | impassable | - | - | Danube, Golden Horn, sea edge (no ships) |
| `Town` | `T` | 3 / 6 / 3 | 140 | 160 | Hougoumont, La Haye Sainte, Plancenoit, Telnitz/Sokolnitz, Vienna villages |
| `Works` | `E` | 4 / 8 / 6 | 135 | 140 | trenches, ditch-and-palisade, the Constantinople moat line |
| `Slope` | `S` | 3 / 3 / 4 | 110 | 150 | reverse slope behind a crest (Mont-Saint-Jean), Pratzen |
| `Wall` | `#` | foot: all MP (enter only as the one-step move, i.e. escalade); mounted and guns impassable | 200 | 175 | Theodosian walls, towers |
| `Gate` | `G` | as Wall | 150 | 150 | St Romanus gate, Kerkoporta |
| `Breach` | `X` | 4 / 8 / 6 | 125 | 125 | rubble after a scripted breach |

Decisions on the rest:
- **Bridges:** a `Road` hex across a `River` row already behaves as a bridge (cost 1). No new terrain; revisit only if a battle needs a bridge defence bonus.
- **Fords:** existing `River` (cost 6).
- **Ridge / reverse slope:** there is **no line of sight** in the engine and this proposal does not add one. `Slope` gives the effect players notice (guns do little to troops behind the crest) without LOS.
- **Fog and smoke: not worth it.** Austerlitz's fog is a scripted text event plus AI script (the Allies march on). Smoke is a visual effect only.
- **Ships / sea edge:** `Water` only. Naval action at Constantinople stays in the epilogue text (the research sheet says the same).

### 2.2 Map state becomes mutable

`BattleMap` currently stores **the definition's own array** (`_terrain = terrain`). A breach would then edit `BattleDefinition.Terrain` and leak into the next BalanceRunner run. `BattleMap` must copy the array. `BattleState.Fingerprint` must append changed hexes **only when a change has happened**, so ancient fingerprints stay identical.

### 2.3 Siege decision (Constantinople)

**Recommendation: a field-style assault on a wall line with scripted events. No siege mini-system.** A real siege (weeks of bombardment, mining, supply, sorties) does not fit 8-12 turns, needs a new resource model, and would serve one battle. The assault on 29 May 1453 is already a battle-shaped event: three waves against a defended wall, a breach, a wounded commander, a gate.

What it needs, all from sections 2.1 and 3.3:
- `Wall` / `Gate` / `Works` (moat) rows, as laid out in `constantinople-1453-research.md` 6.2;
- Ottoman waves as **timed units** (turns 1, 3, 5);
- bombardment as **`setTerrain` events** (Gate or damaged Wall to Breach on turns 4-5);
- Giustiniani as a **unit-scoped morale event** (new `units` filter on events), and the Kerkoporta as a turn-6 `setTerrain` Wall to Gate (variant A) or nothing (variant B);
- objectives: existing `hold` / `capture` hexes on the wall and gate.

Ottoman guns are ordinary `artillery` units on the north edge; they shoot defenders on the wall (fire defence 175 makes this slow, as it should be).

## 3. Orders and data

### 3.1 Orders: none new

| Wanted | How it is done | UI cost |
|---|---|---|
| Form square | Hold, with horse within 3 hexes (1.5) | square badge and a line in the order tooltip; about 0.5 day |
| Limber / unlimber | Guns that move cannot fire (1.4) | greyed "fire" preview after a move order; tooltip; about 0.5 day |
| Fire at will vs hold fire | Hold = fire at will (`HoldAndFight` extended to Firearm and Guns); Attack = aimed fire; no "hold fire" (the closing volley is automatic) | none |
| Bayonet / lance charge | Charge (existing) | none |
| Breach / bombard | scripted | none |

Rejected: an explicit **Form square** order. It costs a 7th button on a phone, one more thing to forget, and a new `OrderType`, which would also make older builds unable to read new saves (`SaveData.FromJson` throws on an unknown order name).

`BattleView` today shows 5 buttons for `Ranged` and 6 otherwise. Guns need 5 (no Charge); horse archers need 6. That test becomes `IsRanged && !CanChargeFromRange`.

### 3.2 Battle file additions (`BattleLoader`)

- `units[].type`: the new profile names; `units[].quality` (optional, default 100).
- `units[].arrives` (turn, optional) and `units[].lockedUntil` (turn, optional).
- `events[].setTerrain`: `[{ "at": [c, r], "to": "X" }]`; `events[].units`: list of unit ids the morale change applies to.
- Map rows: the new terrain characters.

### 3.3 Timed units (reinforcements and locked units)

- New `FormationState.Reserve`, appended to the enum (its int appears in the fingerprint only in battles that use it). A Reserve unit is not `OnField` and not `IsActive`.
- **Strength accounting (owner/balance decision):** Reserve strength counts as **active** in `ActiveStrength`, so a late corps neither breaks its side early nor swings `BrokenPermille` when it arrives. The alternative (excluding it from `StartStrength` until arrival) moves the denominator mid-battle and changes `LossPermille` and scoring.
- Arrival in `TurnResolver.BeginTurn` (before orders, so the player can order it that turn). It is placed at its `at` hex, or the nearest free passable hex within 2 in fixed (row, col) order, else it waits a turn. It draws no random numbers.
- `lockedUntil`: the unit is on the map but holds; `BattleSession.TryIssueOrder` rejects orders to it ("held in reserve until turn N"). This covers Vienna's trench janissaries and passive Tatars on either side, not only when the AI commands.
- Validator: `arrives` within 2..MaxTurns-1; the entry hex is on the map, passable for the profile, and exempt from the deployment-zone check; Reserve units still count toward the 6-12 units per side.

## 4. Determinism, saves, online, AI, validator, tests

### 4.1 Determinism

- Integer maths only, one fixed `Pct` order (new steps: quality after counter; square and gun-shock after terrain; fire base and range step at the start).
- **New Rng draws happen only in gated paths:** the closing volley and return fire (one `Range(85,116)` each, the same as a retaliation). With no Firearm or Guns unit the draw sequence is today's.
- Identity defaults (quality 100, FirepowerPercent 100, FireDefense = Defense) make ancient arithmetic exact.

### 4.2 SaveData, ReplayVerifier, ranked boards

- **No order-format change**, so the save format needs no change for this work. A new battle id is enough to separate new content.
- **Version collision:** `generals.md` plans SaveData v2 (`general`, `generalsRev`, `ability`) and `GameVersion` 2. If this work also adds a field, it adds it **in the same v2** (whichever feature ships first takes v2; the other adds optional fields to it). Proposed optional field: `battleRev` (int, from the battle file, default 1).
- **Retuning rule:** the verifier replays against today's battle file and rules. Once a battle has an online board, its file and the profile numbers it uses are frozen. A retune after that ships as a new `battleRev` and a new board id (`waterloo_s0_r2`), or old replays stop verifying. Simplest practice: run the sweeps and create the boards only when the numbers are final.
- `ReplayVerifier.Verify` needs no new logic: timed units and terrain changes are deterministic from the battle file, and illegal orders to Reserve or locked units are rejected by `TryIssueOrder`, which the verifier already treats as fatal.
- Boards: 5 battles x 2 sides = **10 new boards** (18 in total), within Game Center (100) and Play Games (70) limits. The owner creates them by hand, as with `cannae_s0`.

### 4.3 BattleValidator additions

Unknown profile or terrain char (loader); `quality` 80-125; no unit starts on terrain impassable to its profile, and no mounted unit or guns on `Wall`/`Gate`; `arrives` / `lockedUntil` ranges; `setTerrain` hexes on the map, allowed transitions only (Wall or Gate to Breach, Wall to Gate) and never under a unit of the wrong profile; event `units` exist; at most **3 artillery per side** (a fun cap: guns are slow, dull to move, and dominate the counter proxy); a scripted `attack` / `charge` by guns is an error.

### 4.4 EnemyAI: what the scored AI must learn

Put every new rule into one pure estimate, `Combat.EstimateExchange(state, striker, hex, target, charge)`, that both `Combat.Resolve` and `EnemyAI.DecideOne` use, so the AI cannot drift from the rules (today `DecideOne` re-implements the retaliation estimate inline).

1. **Guns:** if a target is in range from the current hex, score only that hex; otherwise move toward the nearest enemy but stop at distance 3, never into ZOC. A move order then scores 0 damage this turn.
2. **Fire exchanges:** no retaliation from non-firearm targets; return fire from firearm targets; canister when attacking guns frontally; the closing volley cost for charges (makes the AI prefer volleys, then charge shaken targets).
3. **Horse vs square:** predict `InSquare` for `Square` targets with horse within 3; prefer guns, skirmishers and units not in square, and flanks.
4. **Form square:** `HoldScore` + a bonus for `Square` units when horse is within 3.
5. **Hold strong ground:** today the fallback is "move toward the nearest enemy", which walks defenders off walls, towns and works. Add a terrain hold value to `HoldScore` (about +150 when `DefensePercent` ≥ 135 and an enemy is within 3).
6. **Walls:** the fallback `ClosestTo` can stall at a wall line; the attacking waves get historical `aiScript` orders (move to breach or gate) rather than new pathing logic.
7. **Timed units:** none (they are invisible until they arrive).

### 4.5 BalanceRunner

`Draw` uses a profile letter (I H C R, plus M musketeers, L line, P pike_shot, A artillery, K horse archers); new terrain chars come from `TerrainRules.ToChar`. Add `--golden`, which prints fingerprints for the four ancient battles over fixed seeds and proxies, for the CI check.

### 4.6 Test list (edit mode and `dotnet test`)

- **E1 golden:** before any refactor, record fingerprints for cannae/thermopylae/marathon/leuctra x seeds 1-50 x {AI-vs-AI, turtle, counter, greedy, scripted}; they must be bit-identical after every phase.
- E2: the ancient profiles' stats and traits equal today's `UnitRules` values; `Formation.Stats` is not mutated by a battle.
- E3: a volley gets no reply from a non-firearm target and a 50 % reply from a firearm one.
- E4: closing volley only vs a Ready Firearm/Guns target from the front; the Rng draw count is unchanged when no such unit exists.
- E5: guns cannot fire after moving; the 150/100/60 steps; +3 morale shock; canister retaliation; no Charge.
- E6: square forms only when holding with horse within 3; front-only, no charge bonus, x50 from horse, x130 from guns, x50 own strikes.
- E7: quality 100 is identity; 120 deals 20 % more.
- E8: impassable never appears in `Reachable`, even as the first step; one-step escalade onto `Wall`; fire vs melee defence.
- E9: `setTerrain` changes the map, the fingerprint, and **not** the `BattleDefinition` (two runs in a row give the same result).
- E10: Reserve units are off-field, unorderable, arrive on their turn at the right or fallback hex, and count as active strength.
- E11: loader and validator reject each bad case in 4.3.
- E12: save round-trip and `ReplayVerifier` on a gunpowder battle; the verifier rejects an order to a Reserve or locked unit.
- E13: AI on toy maps: guns hold and fire; horse picks an unsquared target; a defender stays on a wall.
- E14: `BalanceRunner --watch` draws every profile without throwing.

## 5. Phasing and effort

Effort is in focused days for one developer, Core first, with the design lead's Unity work listed separately. Battle content means the JSON, objectives, historical numbers and sweeps to the proxy targets.

### Phase A: Mohács 1526 (smallest extension)

Why Mohács: it needs **no new terrain except `Water`** (plain, Hill, Marsh exist; the Danube edge can even stay Marsh), no reinforcements (Bali Bey's flankers start on the map), no locked units and no terrain changes. It exercises exactly the new unit set: janissaries (`musketeers`, quality 115), Ottoman guns (`artillery`), sipahi and akinji (`horse_archers`, `cavalry`), Hungarian knights (`cavalry`, quality 115), Landsknecht-style foot (`pike_shot`). The "chained guns and janissary line breaks the knightly charge" story is the closing-volley and canister rule.

| Work | Days |
|---|---|
| E1 golden capture; `UnitProfile` refactor and every trait site in 1.1 | 2.5 |
| Fire combat, closing volley, return fire, `FireDefensePercent`, `Impassable` + `Water` | 2 |
| Guns, horse archers (`meleeOnly`), quality | 1.5 |
| `EstimateExchange`, AI items 1-2 | 1.5 |
| Loader, validator, BalanceRunner letters and `--golden`; tests E1-E5, E7, E8, E11, E13-E14 | 2 |
| Mohács battle file and sweeps | 3-4 |
| Unity (design lead): 4 new token icons, profile names, button count, Water tiles, fire/canister feedback | 2-3 |
| **Total** | **about 15-17** |

Mohács is a heavy historical defeat for Hungary; the Hungarian side will be tagged "Hard", as Thermopylae's Greeks are.

### Phase B: Napoleonic (Austerlitz, Waterloo), then Vienna

| Work | Days |
|---|---|
| `line` + square, AI items 3-4; tests E6 | 2 |
| `Town`, `Slope`, `Works` terrain; AI item 5 | 1.5 |
| Timed units (Reserve, arrival, `lockedUntil`); tests E10, E12 | 2.5 |
| Austerlitz battle file and sweeps (Pratzen as Slope/Hill, frozen ponds as Marsh, fog as text + script) | 3-4 |
| Waterloo battle file and sweeps (Hougoumont and La Haye Sainte as Town, reverse slope, Prussians as reinforcements on the east side) | 4-5 |
| Vienna 1683 battle file and sweeps (villages, trenches, locked janissaries, late Poles, the hussar charge as cavalry quality 120 + a turn-8 morale event; the garrison joins the relief side because the engine has exactly two sides; the mine event as a morale event or deferred to Phase C's `setTerrain`) | 4 |
| Unity: square badge, reserve marker and arrival animation, Town/Slope/Works tiles, era skins | 3-4 |
| **Total** | **about 20-23** |

Waterloo with the Prussians is tight against `MaxUnitsPerSide` 12 (Reserves count). Raising it to 14 is an owner call (phone readability).

### Phase C: Constantinople 1453

| Work | Days |
|---|---|
| `Wall`, `Gate`, `Breach`; escalade rule; validator items | 1 |
| `setTerrain` and unit-scoped events; `BattleMap` copy; fingerprint; tests E9 | 1.5 |
| AI item 6 (wave scripts), wall-holding check | 1 |
| Constantinople battle file and sweeps (asymmetric; the defender must be able to win, per the research sheet) | 5 |
| Unity: wall, tower, gate and breach tiles, breach event feedback | 2-3 |
| **Total** | **about 11-12** |

**Grand total: about 46-52 days**, of which Core engine work (with tests) is about 19-20. None of it has been prototyped.

**Owner approval needed before starting:** the profile approach and "no new orders" (A); the battle order (A); the pack plan and prices (section 6); the sensitivity framing (7.3); raising the unit cap (B); ranked boards per new battle and the freeze rule (4.2); fact sign-off on each research sheet, as for the ancient battles.

## 6. Era packs, catalog and art

**Catalog:** `CatalogEntry.Pack` is already a free string, so new packs need no code. Add an optional `era` to each catalog entry (`ancient` | `gunpowder` | `napoleonic`, default `ancient`) so the battle select can group by era; that is a few lines in `BattleCatalog.FromJson`. Do not rename the existing `ancient` pack id (purchases and saves refer to it).

| Pack id | Store name (proposal) | Battles | Order in catalog |
|---|---|---|---|
| `free` | - | Cannae | 1 |
| `ancient` | Ancient Wars | Thermopylae, Marathon, Leuctra | existing |
| `gunpowder` | Age of Gunpowder | Mohács, Vienna, Constantinople | chronological in the list, built A to C |
| `napoleonic` | Napoleonic Wars | Austerlitz, Waterloo | |

Owner question: whether each era has one free taster battle (for example Waterloo free as the marketing hook) or Cannae stays the only free battle.

**Art per pack** (all tokens follow `docs/design/art-direction.md`):

| Pack | Token icons | Terrain | Effects |
|---|---|---|---|
| Gunpowder | musketeer, pike-and-shot, cannon, horse archer (4 new); era reskin of cavalry and ranged (optional) | Water, Works; Phase C: Wall, Tower/Gate, Breach | muzzle smoke puff, cannon flash, breach dust |
| Napoleonic | line infantry, square badge (overlay), cannon (shared), cavalry and skirmisher reskins | Town, Slope | volley smoke line, square formation overlay |
| Both | elite marker (quality ≥ 110), "held until turn N" lock badge, reserve arrival arrow | | |

Flags and banners: faction colours only, no religious symbols on tokens (see 7.3).

## 7. Risks and open questions for the owner (decisive first)

1. **Approve the model:** five profiles on the existing four classes, traits, per-unit quality, and **no new orders** (square on Hold, guns move-or-fire). The alternative (new `UnitType` values, explicit Form Square / Limber orders) costs more code, more buttons, a SaveData order change, and a counter matrix that grows N².
2. **First battle:** Mohács (smallest engine step, lower name recognition, a lopsided defeat) or wait for Vienna (more marketable, needs most of Phase B first). Recommendation: Mohács, then Napoleonic, with Vienna at the end of Phase B.
3. **Sensitivity of the Ottoman battles.** Constantinople 1453, Mohács and Vienna 1683 carry strong national and religious meaning (Greek, Turkish, Hungarian, Polish and Austrian audiences); "1683" and Vienna imagery has been used by far-right groups. Proposal: both sides playable, neutral faction names ("Ottoman army", "Relief army"), no crusade or holy-war framing in game text, no religious symbols on tokens, an epilogue that includes the aftermath on both sides, and a store-region check (Turkey, Greece) before release. Owner decides the framing and whether to ship Constantinople at all.
4. **Pack structure and prices**, including a free taster per era.
5. **Balance risk: holding gets stronger.** Firearms and squares reward Hold, so the turtle ≤ 15 % target is the one most likely to fail; era-specific proxy targets may be needed. All numbers in 1.3-1.5 are untested.
6. **Ranked boards and the freeze rule** (4.2): create boards only after final sweeps; any later retune makes a new board id.
7. **Reserve accounting** (3.3): count late units as active (recommended) or not.
8. **Unit cap:** keep 12 per side (Waterloo with Prussians is tight) or raise to 14.
9. **Scale is abstract:** the research sheets use 50 m per hex (Constantinople) to 750 m (Vienna). The rules have no scale, so musket range 1 and gun range 3 mean "close" and "far", not metres. Accept that.
10. **Coordination with Generals:** SaveData v2 is shared (4.2); era generals (Suleiman, Sobieski, Napoleon, Wellington, Mehmed II) would be a later roster and reuse the class-indexed modifiers unchanged.

Untested claims in this document: every number in sections 1-3; the proxy predictions in 1.6; the effort estimates; the claim that Unity's switches fall back to infantry visuals for unknown profiles (read from `UnitToken.Letter` and `ArtKit.IconMaterial`, not run). The code facts in 1.1, 2.1 (Pathfinder line 56), 2.2 (`BattleMap` shares the array), 3.1 (`SaveData.FromJson` rejects unknown orders) and 4.2 were read in the source today.
