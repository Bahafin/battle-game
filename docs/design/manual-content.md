# Refought: in-game manual (content)

Status: draft content for the design lead's manual screen, 2026-12-04. Text only; the screen itself is not built.

**Where the numbers come from.** Every number in the pages below is a token such as `{{ units.cavalry.movePoints }}`: a path into the rules tables that `BattleGame.Core.Rules.RulesReference` works out from the real rules code (it runs the real Combat, Morale, Pathfinder and TurnResolver on scratch battles). The same tables are exported to [`manual-tables.json`](manual-tables.json). The UI should replace each token with `RulesReference.Lookup(path)` at runtime, so the manual always shows the live rules. Copying the JSON values in by hand also works, but loses that guarantee.

- To regenerate the JSON after a rule change, run `dotnet run --project tools/dotnet/BalanceRunner -- --manual`.
- `RulesReferenceTests` fails when the JSON is stale, when a token here does not resolve, or when a page grows past a phone screen.
- Lines starting `> Live:` are notes for the UI. They are not shown to players and do not count toward a page's length.

Each `## ` heading between the markers is one page. Keep each page at 120 words or fewer, not counting tables or notes.

<!-- PAGES-START -->

## 1. The goal and the turn

You command one side of a real battle. You are scored against the general who really fought it.

**How to win.** Break the enemy army before yours breaks. An army is broken when {{morale.defaultBreakPercent}}% of its men are lost, routing or fled. The top bar shows both armies. Some battles also ask you to hold or take places, or to last a number of turns: the briefing says.

**Each turn.** Give your orders, then tap End turn. Both armies act together, one formation at a time: {{turnOrderNames.0}} first, then {{turnOrderNames.1}}, {{turnOrderNames.2}} and {{turnOrderNames.3}}. Within each group sides alternate, as the top strip shows. A morale phase follows. The battle ends when an army breaks or the last turn is played.

> Live: the break line is per battle. Show `BattleDefinition.BreakThreshold / 10`; `morale.defaultBreakPercent` is the default, which all four battles use today.

## 2. Reading the map

**Tokens.** Each token is a formation of a few thousand men. Its icon shows the type. Your army starts at the bottom of the map.

**Strength bar.** The bar under a token shows how many of its men are left. It turns from green to yellow to red as it loses men.

**States.** A formation is Ready, or **SHAKEN** at morale {{morale.shakenAt}} or less, or **ROUTING** at {{morale.routAt}} or less. A routing formation runs away. A formation down to {{morale.destroyedBelowPercent}}% of its men is destroyed.

**Facing.** The small white triangle points to the formation's front. Of a hex's six sides, {{combat.frontHexes}} are front, {{combat.flankHexes}} are flanks and {{combat.rearHexes}} is the rear.

Tap a formation for details.

## 3. Orders

Tap your formation, then an order. A formation with no order holds.

- **Hold.** Stay and fight. Attacks on its front do {{combat.holdDamageCutPercent}}% less damage.
- **Move.** March to a hex. It stops as soon as it steps next to an enemy.
- **Attack.** Move up to an enemy and strike it. Fighters pick the rear, then a flank, then the front. Shooters pick a safe hex in range.
- **Charge.** Attack with a run-up bonus (cavalry +{{units.cavalry.chargeBonusPercent}}%). It must move at least one hex first. Shooters cannot charge.
- **Withdraw.** Step back, still facing the enemy: cavalry {{units.cavalry.withdrawHexes}} hexes, others {{units.infantry.withdrawHexes}}.
- **Rally.** +{{morale.rallyGain}} morale, or stop a rout. Useless with an enemy next to it. A routing formation takes no other order.

> Live: `orders.<id>.summary`, `orders.<id>.conditions` and `orders.<id>.whenToUse` give a longer text for each order, for a tap-to-expand row.

## 4. Fighting

**Flanks and rear.** A hit in the flank does +{{combat.flankBonusPercent}}% damage and costs {{morale.flankShock}} extra morale. A hit in the rear does +{{combat.rearBonusPercent}}% and costs {{morale.rearShock}}. A formation hit from the front strikes back at {{combat.strikeBackFrontPercent}}% strength. From the flank, {{combat.strikeBackFlankPercent}}%; from the rear, not at all.

**Charge.** Heavy infantry's spears cancel the bonus of a charge into their front.

**Shooting.** Ranged units hit up to {{units.ranged.range}} hexes away. Nobody strikes back at range, but each volley is light.

**Frontage.** Only the first {{combat.fullFrontage}} men fight at full weight. Extra men count {{combat.extraMenPercent}}% each, so a huge formation lasts longer more than it hits harder.

**Luck.** Each hit varies between {{combat.randomMinPercent}}% and {{combat.randomMaxPercent}}%.

## 5. What beats what

Two equal formations on open ground (each {{sampleStrength}} men). Each cell compares one attack with the enemy's head-on reply.

Head-on (rows attack, columns defend):

| | Infantry | Heavy inf. | Cavalry | Ranged |
|---|---|---|---|---|
| Infantry | {{matchups.infantry.infantry.front.rating}} | {{matchups.infantry.heavy_infantry.front.rating}} | {{matchups.infantry.cavalry.front.rating}} | {{matchups.infantry.ranged.front.rating}} |
| Heavy inf. | {{matchups.heavy_infantry.infantry.front.rating}} | {{matchups.heavy_infantry.heavy_infantry.front.rating}} | {{matchups.heavy_infantry.cavalry.front.rating}} | {{matchups.heavy_infantry.ranged.front.rating}} |
| Cavalry | {{matchups.cavalry.infantry.front.rating}} | {{matchups.cavalry.heavy_infantry.front.rating}} | {{matchups.cavalry.cavalry.front.rating}} | {{matchups.cavalry.ranged.front.rating}} |
| Ranged | {{matchups.ranged.infantry.front.rating}} | {{matchups.ranged.heavy_infantry.front.rating}} | {{matchups.ranged.cavalry.front.rating}} | {{matchups.ranged.ranged.front.rating}} |

Charging into the flank:

| | Infantry | Heavy inf. | Cavalry | Ranged |
|---|---|---|---|---|
| Infantry | {{matchups.infantry.infantry.chargeFlank.rating}} | {{matchups.infantry.heavy_infantry.chargeFlank.rating}} | {{matchups.infantry.cavalry.chargeFlank.rating}} | {{matchups.infantry.ranged.chargeFlank.rating}} |
| Heavy inf. | {{matchups.heavy_infantry.infantry.chargeFlank.rating}} | {{matchups.heavy_infantry.heavy_infantry.chargeFlank.rating}} | {{matchups.heavy_infantry.cavalry.chargeFlank.rating}} | {{matchups.heavy_infantry.ranged.chargeFlank.rating}} |
| Cavalry | {{matchups.cavalry.infantry.chargeFlank.rating}} | {{matchups.cavalry.heavy_infantry.chargeFlank.rating}} | {{matchups.cavalry.cavalry.chargeFlank.rating}} | {{matchups.cavalry.ranged.chargeFlank.rating}} |
| Ranged | {{matchups.ranged.infantry.chargeFlank.rating}} | {{matchups.ranged.heavy_infantry.chargeFlank.rating}} | {{matchups.ranged.cavalry.chargeFlank.rating}} | {{matchups.ranged.ranged.chargeFlank.rating}} |

**Three rules of thumb.**

1. Heavy infantry wins head-on, but moves {{units.heavy_infantry.openHexesPerTurn}} hex a turn on open ground. Don't meet it. Go round it.
2. Cavalry acts first and crushes ranged units. Charge flanks, never spear-fronts.
3. Ranged units lose fair fights. Keep them behind your line, where nobody can strike back.

> Live: `matchups.<attacker>.<defender>.<front|flank|rear|chargeFront|chargeFlank|chargeRear>` has `rating` (strong / even / weak) and `ratioPermille`. For example, 1500 can show as "x1.5". A cell is strong at `strongPermille` or more and weak at `weakPermille` or less. Ratings for ranged attackers compare one volley with a melee reply, which is why they read weak: their edge is safety, not damage.

## 6. Terrain

| Ground | Move cost (foot / horse) | Damage taken here |
|---|---|---|
| Road | {{terrain.road.moveCost.infantry}} / {{terrain.road.moveCost.cavalry}} | {{terrain.road.damageTakenPercent}}% |
| Open | {{terrain.open.moveCost.infantry}} / {{terrain.open.moveCost.cavalry}} | {{terrain.open.damageTakenPercent}}% |
| Hill | {{terrain.hill.moveCost.infantry}} / {{terrain.hill.moveCost.cavalry}} | {{terrain.hill.damageTakenPercent}}% |
| Forest | {{terrain.forest.moveCost.infantry}} / {{terrain.forest.moveCost.cavalry}} | {{terrain.forest.damageTakenPercent}}% |
| Marsh | {{terrain.marsh.moveCost.infantry}} / {{terrain.marsh.moveCost.cavalry}} | {{terrain.marsh.damageTakenPercent}}% |
| River | {{terrain.river.moveCost.infantry}} / {{terrain.river.moveCost.cavalry}} | {{terrain.river.damageTakenPercent}}% |

Each formation has movement points to spend each turn: infantry {{units.infantry.movePoints}}, heavy infantry {{units.heavy_infantry.movePoints}}, cavalry {{units.cavalry.movePoints}}, ranged {{units.ranged.movePoints}}. Every formation can always move at least {{minHexesPerTurn}} hex.

**Hills.** Fighters on a hill hit a unit below at {{terrain.hill.meleeFromHerePercent}}% strength.

**River and marsh.** Formations fighting from a river hit at {{terrain.river.meleeFromHerePercent}}% strength, and from a marsh at {{terrain.marsh.meleeFromHerePercent}}%.

Shooting is affected by the ground the target stands on, not by the ground the shooter stands on.

> Live: `terrain.<id>.hexesPerTurn.<unit>` gives hexes per turn for each pairing, for a "how far can I go" tooltip. `terrain.<id>.specialRules` has one line for each special effect.

## 7. Morale

**Losing it.** A formation loses {{morale.moralePerPercentLost}} morale for every 1% of its men it loses. If a friend next to it routs or is destroyed, it loses {{morale.panicSpread}}. Three enemies next to it, or one behind it plus any other, surround it: −{{morale.surroundedLoss}} each turn.

**Shaken** formations hit {{morale.shakenDamageCutPercent}}% softer.

**Routing** formations run for their own edge and take +{{morale.hitRoutingBonusPercent}}% damage. Cavalry next to them cut down {{units.cavalry.cutsDownRoutersPercent}}% of their men each turn. Men who get off the map have escaped.

**Getting it back.** Unless routing, a formation with no enemy next to it gains {{morale.recoveryPerTurn}} morale a turn. Rally adds {{morale.rallyGain}}, or turns a rout into shaken with at least {{morale.rallyFromRoutMinimum}} morale. Morale never rises above where it started.

## 8. Score and rank

You score out of 100, across {{scoring.categoryCount}} parts. Weights vary by battle.

- **Objective:** how much of your goal you achieved.
- **Casualties:** losing no men earns {{scoring.casualtiesNone}}% of this part. Losing what history lost earns {{scoring.casualtiesAsHistory}}%. Twice that, {{scoring.casualtiesDoubleHistory}}%.
- **Tempo:** finishing your objectives sooner earns more.
- **Survival:** the men you keep fighting or who escape, and the turns before your army breaks.
- **Tactical flair:** {{combat.flairFlank}} point for a flank attack, {{combat.flairRear}} for a rear attack, {{combat.flairSurround}} for surrounding an enemy.

History runs through the same formula. Within {{scoring.matchBand}} points of it, you matched history. Win a battle history lost, and you rewrote it.

**Rank** comes from your best score for each battle and side, added together. {{scoring.topRank}} needs {{scoring.topRankPoints}}.

> Live: `scoring.ranks` lists every rank's `name` and `points`. `scoring.verdicts` lists the four verdict names.

## 9. Beating the real commander

- **Read the weights.** If tactical flair counts heavily, go for flank attacks, rear attacks and surrounds.
- **Strike first with cavalry.** It moves before anyone else, so it can reach a flank before the enemy line turns.
- **Defend on good ground.** Hold on a hill or in a forest, and make the enemy cross a river to reach you.
- **Save shaken formations.** Withdraw them, then rally once no enemy is next to them. A rout spreads panic to the formations beside it.
- **Losses are scored.** History's losses are the par.
- **Use the clock.** Breaking the enemy early ends the battle and lifts your tempo score.
- **Cadet** difficulty: you deal +{{combat.cadetDealtBonusPercent}}% damage and take {{combat.cadetTakenCutPercent}}% less.

## 10. Gunpowder units

Musketeers and pike and shot fire volleys instead of fighting hand to hand: {{units.musketeers.fire.1.ratioPercent}}% of a line infantry blow, answered only by other firearms. Artillery fires {{units.artillery.range}} hexes, hardest at one hex ({{units.artillery.fire.1.ratioPercent}}%) and weakest at three ({{units.artillery.fire.3.ratioPercent}}%), and cannot fire after moving. Horse archers shoot {{units.horse_archers.range}} hexes and can still charge. Water blocks every unit.

## 11. Napoleonic: line and square

Line infantry fires volleys like musketeers: {{units.line.fire.1.ratioPercent}}% of a line infantry blow. It also forms **square** by itself, with no order.

**Square.** {{units.line.traits.2}}

Horse cannot break a square, but guns tear it up. Keep your guns behind the line, and send cavalry at the guns and at anything not in square.

**Ground.** Towns, works and slopes protect shooters most. {{terrain.town.specialRules.1}}

<!-- PAGES-END -->

## For the design lead

### UI strings to add (Assets/Game/Resources/Strings/en.txt)

None of these exist today. Suggested keys:

- `manual.title`, `manual.back`, `manual.next`, `manual.previous`, and a menu entry `view.manual`. It sits beside `view.how_to_play`; the manual could replace the How to play page or link to it.
- `manual.p1.title` to `manual.p9.title`, and `manual.p1.body` to `manual.p9.body`. These hold the page text above, with the `{{ path }}` tokens kept as they are. The view replaces each token through `RulesReference.Lookup`. `S.F` placeholders (`{0}`) would also work, but tokens keep the meaning in the translation file.
- `manual.rating.strong`, `manual.rating.even`, `manual.rating.weak`, the table headers `manual.head_on` and `manual.charge_flank`, and the terrain column headers.
- `terrain.open`, `terrain.forest`, `terrain.hill`, `terrain.river`, `terrain.marsh`, `terrain.road`. No terrain names exist in the table yet.
- `type.heavy_infantry`. Only `view.heavy_infantry` exists; `type.infantry`, `type.cavalry` and `type.ranged` already exist.
- `type.musketeers`, `type.pike_shot`, `type.artillery` and `type.horse_archers`: names for the four gunpowder profiles (`units.<id>.name` gives the English text), plus `terrain.water`. The Gunpowder units section is now page 10 inside the PAGES block.
- Order help for a long-press, or an expanded row: `order.hold.help` and so on. These can take their text from `orders.<id>.summary` / `conditions`.
- Rank names are hard-coded in `CareerRecord.RankNames`, not in the strings table, so they cannot be translated yet.

### How the tables are made (for checking)

- **Units:** `UnitRules.Stats`. Hexes per turn, withdraw distance, cut-down, charge stopping and the turn order are measured by running real turns.
- **Terrain:** `TerrainRules`. Damage taken and melee-from-here are measured through `Combat.ComputeLosses`. Hexes per turn come from `Pathfinder.Reachable` on a field of that terrain.
- **Matchups:** both sides start with {{sampleStrength}} men and {{sampleMorale}} morale, on open ground, Normal difficulty, with no luck (roll 100%).
  - Shooters shoot. Everyone else fights hand to hand.
  - `dealt` is the defender's losses. `takenBack` is the attacker's losses to the strike back, as `Combat.Resolve` makes it.
  - `ratioPermille` is `dealt × 1000 / mirror`. `mirror` is what the defender deals when it attacks the attacker head-on.
  - `strong` is 1250 or more. `weak` is 800 or less. Both thresholds are named constants in `RulesReference`.
- **Orders:** the hold bonus, whether a routing formation can take the order, and whether rally works in contact are measured by running `TurnResolver`, `BattleSession.TryIssueOrder` and `Morale.Rally`.

### Rules found inconsistent or confusing while writing this

1. **"Ranged beats heavy infantry" does not hold.** The comment in `UnitType.cs` and the counter table (Ranged → Heavy 130%) say it should. Heavy infantry's defence of 14 cancels that bonus. Ranged units do less damage to heavy infantry ({{matchups.ranged.heavy_infantry.front.dealt}}) than to plain infantry ({{matchups.ranged.infantry.front.dealt}}). Their only edge is that heavy infantry is too slow to catch them.
2. **Heavy infantry has no counter by damage.** It is strong or even against every type from every side. Cavalry charging into its rear only rates {{matchups.cavalry.heavy_infantry.chargeRear.rating}}. Its weaknesses are speed and acting last.
3. **A ranged unit hits harder in melee than when it shoots.** Its melee base is {{combat.meleeBasePermille}}; its shooting base is {{combat.shootBasePermille}}. If it is holding with an enemy adjacent, it fights hand to hand.
4. **Charge only counts after a move.** A Charge order given to a formation already in contact is a plain attack. The current help text says only "Charge hits harder".
5. **Rally in contact.** `BattleSession.TryIssueOrder` accepts Rally with an enemy adjacent, but the order then does nothing. The UI disables the button instead. Only *active* adjacent enemies block a rally; a routing enemy next to the formation does not.
6. **Token colours.** Token colours follow the side index, not the player: side 0 is gold, side 1 is red, and in colour-blind mode orange and blue. The How to play text says "your formations (gold, or blue if you chose the colour-blind colours)". That is wrong when the player commands side 1, and in colour-blind mode side 0 is orange, not blue.
7. **Surrounded is broader than the How to play text says.** Its wording is "Enemies on three sides, or in front and behind". In the code (`MoralePhase`), any three adjacent enemies count, even three across the front. So does one enemy behind plus one on a flank.
8. **Routing formations never recover on their own.** The +{{morale.recoveryPerTurn}} out-of-contact recovery only applies to Ready and Shaken formations. A routing formation only recovers through a Rally order.
9. **River move cost.** `TerrainRules.MoveCost` for river reads `mounted ? 6 : 6`. This is harmless but looks unfinished.
