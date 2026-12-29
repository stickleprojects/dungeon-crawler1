# Plan: keep enemies from overlapping

Status: built and merged ([#52](https://github.com/stickleprojects/dungeon-crawler1/pull/52), 25 Dec 2026); not tried on a phone.

## Owner decisions (Kieron, 25 Dec 2026)

- Enemies are at least 1.0 unit apart.
- They go round or queue, and overlap only briefly when otherwise stuck.
- Overlap with the hero stays as it was.
- About 6 attacking at once is accepted.

## Design

A pure class `EnemySpacing` in Core, called by `World`; the minimum distance is a value on `EntityType`.

1. **Priority**, set at the start of each tick: living enemies by state (attacking, approaching, idle), then path length left, then id. The front one is never blocked by the others.
2. **Yield:** an approaching enemy may not step closer than the minimum to a higher-priority one.
3. **Slide:** if blocked, it moves round the blocker towards the hero if the line is clear, else towards the next waypoint. Exactly in line, the side is chosen by id (even or odd). If the slide is blocked too, it waits.
4. **Push:** overlap left over is undone by moving only the lower-priority one, at most one normal step per tick. Two on one point separate in a direction taken from the id.
5. **Walls:** a slide or push ends on floor with 0.35 units clearance; else along x only, else along z only, else it stays. Normal path steps are unchanged.
6. **Replan:** a slide or push into another tile makes the enemy plan again next tick.

A lone enemy takes exactly the same steps as before (checked: same state hash over 800 runs on the four maps). No random numbers and no new stored state.

## Considered and rejected

One enemy per tile: movement looks like a grid, only the 4 side tiles are within the 1.2 attack range, and tile reservations become state that must be hashed.

## Differs from the plan

- A slide that would end further from its aim is not taken (the enemy waits). Without this, queued enemies stepped back and forth.
- "Line clear" means clear on both sides of the body (0.35 units), not only along its centre.
- The wall clearance is a circle, not a square: a square stopped enemies rounding a gap's corner, so a queue jammed there.
- An approaching enemy with no path yet ranks last among the approaching ones.

## Known limits

- Of a crowd only 3 to 6 reach the hero; the rest wait behind, even when there is room on the far side. An enemy between two blockers has no memory to decide to go the long way round.
- If an attacker plugs the exit of a one-tile gap (hero about 2 units past it), the enemies behind keep milling instead of standing.
- A path step taken from off a tile centre could in theory pass slightly closer to a corner than the clearance.
- At 1.0 unit the sprites still overlap on screen, most where one stands behind another.
