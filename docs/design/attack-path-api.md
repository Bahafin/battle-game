# Choosing the attack hex (Core API for the UI)

A player can now say *which hex* a formation attacks from, so a unit with enough movement can swing round to a
target's flank or rear (direction of attack changes damage, see `Combat.PositionOf`).

## Order

`Order.AttackHex` (`Hex?`, null = automatic) on `Attack` and `Charge` orders:

```csharp
Order.Attack(unitId, targetId, hex);   // or Order.Charge(unitId, targetId, hex)
```

Saved/replayed as an optional `"from": [col,row]` field. Old saves and replays have no such field and play out exactly
as before; battles where no order names a hex are bit-identical (GoldenTests unchanged).

## Resolver rules

The unit walks the cheapest path to the chosen hex using the same pathfinder as always (terrain costs, blocking by
other formations, zone of control ends movement, movement points). The path is the pathfinder's cheapest one, so the
UI picks a hex, not a route. If the hex is not reachable, or is not in striking range of the target (adjacent for
melee; within range for ranged; adjacent for a horse-archer charge), the unit attacks the usual automatic way and a
`Message` event is logged: `"<unit> cannot reach that hex this turn; attacks the usual way"` or
`"... that hex is not in striking range of <target>; attacks the usual way"`.
The AI never sets `AttackHex`.

## Query for the UI

```csharp
List<Tactics.AttackApproach> list =
    Tactics.AttackApproaches(state, unit, target, OrderType.Attack /* or Charge */, treatAsEmpty: null);
```

Each `AttackApproach` has `Hex`, `Position` (`Front`/`Flank`/`Rear` of the target), `Cost` (movement points),
`Steps`, `Path` (hexes walked, start excluded; empty if already there) and `IsAutomaticChoice` (what the order does
today when no hex is named). Empty list if the target cannot be attacked.

Caveats to show or handle in the UI:
- Facing is judged on the target's facing *now*. Formations resolve in initiative order, so an enemy that acts first
  may move or turn, and the real facing at impact can differ.
- Reachability uses current positions; pass `treatAsEmpty` with hexes friends will vacate when planning.
- Validation: `BattleSession.TryIssueOrder` rejects an off-map `AttackHex`; anything else unreachable falls back at
  resolution, so the UI should only offer hexes from the query.
