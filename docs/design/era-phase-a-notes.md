# Era engine, Phase A: build notes (Mohács 1526)

Status: built on branch `feature/era-phase-a`, 2026-12-04. Implements Phase A of `era-engine-extensions.md`. The owner approved the "profiles with no new orders" model and Mohács as the first post-ancient battle.

## 1. Ancient battles are bit-identical

- **Golden test first.** `Assets/Game/Tests/EditMode/GoldenTests.cs` plus `GoldenData.cs` were recorded on the unchanged engine and committed before any rule change (commit "E1 golden test").
- **Coverage.** 576 seeded runs: cannae, thermopylae, marathon and leuctra × {AI-vs-AI, turtle, counter, greedy, scripted, AI-vs-AI on Cadet} × both sides × seeds 1-12. Each run records the winner, score, turns and an FNV-1a hash of the final `BattleState.Fingerprint()`. The fingerprint covers every unit's position, facing, strength, morale and state, plus flair, completed turn and the RNG state.
- **Result.** The test passes after every step, so `cannae_s0` and the other live scores stay valid.
- **Re-recording.** `RecordGolden` is `[Explicit]`. Run it only when an ancient rule change is intended.
- **How identity holds.**
  - Every new rule is gated on a trait (`Firearm`, `Guns`, `CanChargeFromRange`) or on a field that is not at its default (quality ≠ 100, FirepowerPercent ≠ 100). The four ancient profiles and the four ancient files have none of these.
  - `FireDefensePercent` equals `DefensePercent` on the six old terrains.
  - New RNG draws (closing volley) happen only in gated paths. Return fire reuses the existing retaliation draw.
- **No JSON changes.** None of the four ancient battle files changed. `quality` is optional and defaults to 100.

## 2. What was built (Core)

| Area | Change |
|---|---|
| `Rules/UnitType.cs` | `UnitProfile` (id, class, stats, traits `Mounted`, `Spear`, `Firearm`, `Guns`, `CanChargeFromRange`, `FirepowerPercent`). The 4 ancient profiles carry today's numbers. The 4 new profiles are listed below. `UnitRules.ParseProfile`, and `Parse` still returns the class. The counter matrix is unchanged (indexed by class). |
| `Sim/Formation.cs`, `Data/BattleDefinition.cs` | `Profile` (falls back to the class's ancient profile when unset, so code and tests that only set `Type` behave as before) and `Quality` (default 100). `Formation.Stats` comes from the profile. |
| Trait sites | Mounted move costs, 2-step withdraw and cut-down of routers use `Mounted`. The spear rule uses `Spear`. `Tactics.IsRanged` is `Range > 1`. The charge gate is `Tactics.CanCharge` (adds `CanChargeFromRange`). |
| `Rules/Terrain.cs` | `Water` (`W`, impassable to all). `TerrainRules.Impassable`, `IsPassable`, `MoveCost(Terrain, UnitProfile)` (the old `UnitType` overload is kept), and `FireDefensePercent`. |
| `Sim/Pathfinder.cs` | Impassable hexes are skipped before the "one free step" rule, so water is a real wall. |
| `Sim/Combat.cs` | Fire combat, following doc section 1.4. `IsFire`, `FireBase 70`, gun range steps 150/100/60, `FirepowerPercent`, a quality step after the counter step, fire defence, return fire only from firearms or guns, canister (guns answer a frontal melee attack with fire), the closing volley (`ClosingVolleyPercent 50`; the charge goes in only if the charger is still active), and `GunMoraleHit +3`. `EstimateExchange` is the AI's single estimate. For ancient units it reproduces the old inline estimate exactly. |
| `Sim/TurnResolver.cs` | Guns cannot strike after moving. Horse archers on Charge use `BestAttackHex(..., meleeOnly)`. Holding firearms and guns strike at `HoldFirePercent` (see section 4). |
| `AI/EnemyAI.cs` | Uses `EstimateExchange`, including closing-volley and canister costs, return fire, and no reply from non-firearms. Guns never score an attack that needs a move. When nothing is in range they close to about range 3, never into an enemy zone of control (`GunsAdvance`). Horse archers score both shooting and charging home. |
| `Data/BattleLoader.cs` | `units[].type` accepts the profile names. `units[].quality` is optional. Map char `W`. |
| `Data/BattleValidator.cs` | `quality` must be 80-125. No unit may start on terrain it cannot enter. At most 3 artillery units per side. Guns may not be scripted to attack or charge. |
| `Session/BattleSession.cs` | Deploying (or swap-deploying) onto impassable terrain is refused. |
| `tools/dotnet/BalanceRunner` | Profile letters in the text map: M musketeers, P pike and shot, A artillery, K horse archers. Water shows as `W`. |

**New profiles.** These are the doc's starting values, untouched by tuning.

| Id | Class | MP | Att | Def | Rng | Charge | Init | Traits |
|---|---|---|---|---|---|---|---|---|
| `musketeers` | Infantry | 4 | 10 | 9 | 1 | 15 | 2 | Firearm |
| `pike_shot` | HeavyInfantry | 3 | 11 | 13 | 1 | 10 | 3 | Spear, Firearm |
| `artillery` | Ranged | 2 | 10 | 4 | 3 | 0 | 1 | Guns, FirepowerPercent 300 |
| `horse_archers` | Cavalry | 8 | 9 | 7 | 2 | 30 | 0 | Mounted, CanChargeFromRange |

**Not changed:**
- `SaveData`, the save version and the order format are unchanged.
- `ReplayVerifier` is unchanged. It verifies Mohács replays (see `MohacsTests`).
- No new `OrderType`.

## 3. Decisions the design doc left open (simplest option taken)

1. **`line` deferred to Phase B.** It needs the Square rule. A profile whose trait does nothing would be a trap.
2. **Guns use foot move costs on all existing terrains.** Water is impassable to everyone.
3. **Return fire and canister ignore whether the defending guns moved this turn.** Only the guns' own strike checks for movement.
4. **A firearm unit attacked in melee answers in melee.** Only guns answer a frontal melee attack with fire (canister).
5. **Charges against firearms.** The closing volley needs the target Ready and the charge to come from its front at distance 1. A charger that routs from the volley does not strike. The volley is logged as its own `Attacked` event with `Ranged = true`, so the UI shows it as a shot.
6. **Guns morale shock.** The +3 morale shock applies to every hit by guns: the main strike, canister and a closing volley from guns.
7. **AI estimate for a closing volley.** It adds the volley's losses to `taken`. It does not reduce the charger's strength before estimating the charge itself, so it slightly overestimates charges into firearms.
8. **`HoldFirePercent` (60).** This constant was added and is gated on Firearm and Guns. It is the doc's first-named lever for turtle and counter strength (section 1.6), and the Mohács counter proxy needed it.
9. **No `--golden` flag in BalanceRunner.** The edit-mode golden test does the same job in CI.
10. **Pack string is `medieval`, as the brief asked.** The design doc's table says `gunpowder`. The pack ids need one decision before the catalog and store work.
11. **Player manual (`RulesReference`, merged from PR 30).** Water is now listed among the terrains, with 0 hexes per turn; the terrain test now allows 0 for impassable terrain, and `manual-tables.json` was regenerated. `RulesReference.Units()` stays keyed by the 4 counter classes, so the gunpowder profiles are not in the manual yet. Switching it to profiles touches every `Strike` helper and the manual's tokens, so it is left to the manual or era-UI task.
12. **Mohács sides.** Side 0 is the Ottoman army (historical winner, north edge). Side 1 is the Hungarian army ("Hard", south edge).

## 4. Mohács (`Assets/Game/Resources/Battles/mohacs.json`)

**Map, 13×11:**
- The real layout is rotated: the Ottomans hold the north edge, which stands for the plateau to the west and south.
- The Danube is a column of `Water` along the east edge, with marsh beside it.
- The Csele marsh is in the Hungarian rear, to the south-east.
- The hills are behind the Ottoman deployment, not under its line. Hills under the line would inflate the turtle proxy.

**Forces:**

| Side | Field strength | Units |
|---|---|---|
| Ottoman army | 30,000 in 11 units | 2 Janissary units (musketeers, quality 115, morale 90); 2 gun batteries; Azab infantry (quality 90); 4 sipahi units (horse archers); Akinji raiders (cavalry, quality 90); household cavalry (quality 110) |
| Hungarian army | 27,500 in 9 units | Tomori's knights and the left-wing heavy horse (cavalry, quality 115); hussars (cavalry, quality 90); 2 mercenary pike-and-shot units; handgunners (musketeers); guns; levy infantry (quality 90); royal guard (quality 110) |

- The historical Ottoman superiority of about two to one is cut for play. The sources text says so.

**Objectives:**
- Ottoman: break 600 per mille of the Hungarian army, and hold the gun line at (6,2) and (8,2).
- Hungarian: break 500 per mille of the Ottoman army, and capture the guns.

**Events:**

| Turn | Event | Morale |
|---|---|---|
| 1 | Hungarian guns open fire | none |
| 2 | Tomori's charge | Hungarian +5 |
| 4 | The halt to plunder | Hungarian −6 |
| 6 | Janissary fire, the Csele behind the Hungarian line | Hungarian −4 |

- The plunder event is the chosen variant (the warhistory.org account). The feigned retreat is named in the event and the history text but not scripted.

**AI script:**
- Tomori's knights charge the Rumelian sipahis on turns 1-2.
- The Janissaries hold on turns 1-2.

**Text and sources:**
- The briefing, history and events use hedged wording ("about", "according to", "reportedly", "is said to").
- Every number is marked low confidence and refers to the research sheet.
- Scenario choices are listed in the last `sources` entry: the rotation, the strengths, the chained guns not being modelled, the plunder variant, and the unit mapping.
- A fact-check ledger (`docs/battles/ledgers/mohacs.md`, from the template) is still to be written.
- The framing follows doc 7.3: neutral side names, no religious framing, and the aftermath on both sides.

**Benchmarks:** Ottoman 74, Hungarian 29.

### Balance

The targets were turtle ≤ 15 %, counter ≤ 35 % and greedy 35-65 %, for both sides. The final run used Ottoman `aiDamagePercent` 92, Hungarian 122, and 300 runs per cell.

| Proxy | as Ottoman army | as Hungarian army |
|---|---|---|
| turtle | 0 % | 0 % |
| counter | 35 % (at the bound) | 12 % |
| greedy | 36 % | 54 % |
| scripted (information only) | 2 % | 48 % |
| AI-vs-AI, both scripted (information only) | 2 % | 98 % |

**Tuning history (100 runs, counter and greedy as Ottoman / Hungarian):**
1. Doc-like numbers (about 46,000 vs 23,000), AI damage 100/100: Ottomans won everything. Counter 100/0, greedy 100/0. The Hungarian guns died to sipahi arrows on turn 1.
2. Strengths cut to 30,000 vs 26,500, then 27,500. The Hungarian guns were moved back a row.
3. AI damage swept from 85-100 (Ottoman) and 115-135 (Hungarian). The counter proxy as Ottoman stuck at 38-44 %.
4. Replacing the Ottoman "hold the gun line" with "take the Hungarian camp" made it worse (counter 80 %, greedy 8 %), so it was reverted.
5. `HoldFirePercent` 60 brought counter as Ottoman to about 32-35 %. AI damage 92/122 then met every target.

**Near-misses and oddities to know:**
- **Counter as Ottoman sits exactly at the 35 % bound,** and greedy as Ottoman at 36 %. Small retunes can tip them out, and the response to `aiDamagePercent` is not monotonic: 92/118 gave counter 50 %, and 88/128 dropped greedy as Ottoman to 14 %.
- **The scripted and AI-vs-AI rows are lopsided.** In AI-vs-AI the side-0 "player" gets no AI bonus while the Hungarian AI deals 122 %. That is how every battle's `aiDamagePercent` works, but here the gap is large.
- **The difficulty tags are backwards on the proxies.** The Hungarian side is tagged "Hard" (as the design asked), but a greedy player wins 54 % as Hungary and 36 % as the Ottomans. The owner may want to swap the tags or retune.

## 5. Tests

- **Count:** 141 tests in `dotnet test` after rebasing on main (109 on main before this work; 32 new).
- **E1 golden:** 1 test covering 576 runs.
- **E2-E5, E7, E8, E11, E13:** `EraRulesTests`, 25 tests. They cover:
  - profiles;
  - volley and return fire;
  - the closing volley and its exact RNG draw count;
  - guns: range steps, morale shock, no fire after moving, canister, no charge;
  - horse archers shooting and charging;
  - quality;
  - water, including that a marsh hex can still be entered as the one free step;
  - validator and loader;
  - AI guns, and the AI counting the closing volley.
- **E12 and E14:** `MohacsTests`, 6 tests. They cover:
  - validity;
  - save → resume fingerprint and `ReplayVerifier` on both sides;
  - determinism;
  - no unit ever standing in water;
  - no deploying into water.
- **Not covered:** E14 for the BalanceRunner text map was checked by hand (`--watch`), not by a test.

## 6. Unity changes (kept minimal) and what the design lead still has to do

**Changed:**
- `UnitToken`: a fallback letter (M/P/A/K) at the top left of the token for the new profiles. The icon is still the class icon: sword for musketeers, shield for pike and shot, arrow for artillery, horseshoe for horse archers.
- `BattleView`: the info line shows profile names.
- `en.txt`: keys `type.musketeers`, `type.pike_shot`, `type.artillery`, `type.horse_archers`.
- `ArtKit` and `ArtKitProps`: a Water colour (darker than the river) with river ripples.
- **Not compiled locally.** The `dotnet` projects do not compile `Assets/Game/Unity`, so CI is the only compile check for these edits.

**Order buttons need no change:**
- Guns are class Ranged, so they get 5 buttons and no Charge.
- Horse archers are class Cavalry, so they get 6 buttons, Charge included.

**Icons to draw (4):**
1. musketeer (arquebus)
2. pike and shot
3. cannon
4. horse archer (sipahi)

Then replace `ArtKit.IconMaterial(UnitType)` with a per-profile icon and drop the letter glyph.

**Still to do:**
- A proper `Water` tile (deep river or Danube). Today it is a darker wash with river ripples.
- Fire feedback:
  - muzzle smoke for volleys (the event has `Ranged = true` at distance 1);
  - cannon flash and shot for guns;
  - a distinct look for the closing-volley event (the text contains "volley");
  - canister on the retaliation.
- A "guns cannot fire after moving" hint: grey the fire preview after a move order on guns, and add a tooltip.
- An elite marker for quality ≥ 110, if wanted. Quality is invisible in the UI today.
- Era grouping and pack labels, per `era-packs-ui.md`. Mohács shows as "[Medieval pack]" in the battle list.
- Localised profile names for any future language files.

## 7. Known gaps and risks

1. **No gating yet.** Mohács is in the catalog with pack `medieval` but there is no purchase gating, so it is playable by everyone until the catalog and store task lands.
2. **Leaderboards.** The online leaderboard screen cycles through every catalog battle, so Mohács appears there with no board created. Per doc 4.2, create `mohacs_s0` and `mohacs_s1` only once the numbers are frozen. Any retune after that needs a new board id.
3. **Unity edits are unverified.** They were not compiled in this session (see section 6).
4. **The numbers are fragile.** The new profile numbers are the doc's untuned starting values. Balance came from battle data plus one new constant (`HoldFirePercent`).
5. **Sipahi horse archers are strong.** They shredded the guns and the flanks in early runs. Watch them in Vienna.
6. **Facts are low confidence.** The fact-check ledger is pending, and the research sheet itself is mostly [UNVERIFIED].
7. **Phase B items not started:** `line` with Square, `Town`/`Slope`/`Works`, timed units, `setTerrain`, and AI items 3-6.
