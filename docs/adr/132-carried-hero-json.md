# 132. What the hero carries is written as JSON

## Status

Accepted, 29 Dec 2026. The decision stands; its names are changed by [ADR 136](136-hero-state.md), and [ADR 137](137-save-slots.md) changes what a fire staff left out means.

## Context

What the hero carries between levels (`LevelCarryOver`) is needed as text in three places: the save, `hero=` in the `RUN_START` log line and `--hero` (see [plan-level-order](../plan-level-order.md)). It was first a one-line format of our own.

## Decision

Kieron decided: it is JSON, and there is one shape, which a save writes in full and a load (save file, `--hero`) may give only part of. The rest below is the agent's choice.

```
{"version":1,"hp":30,"fire_staff":true,"in_hand":"sword","torch_lit":false,"weapon":null,"body":null,"head":null,"light":"torch","charm":null}
```

- Compact, with no spaces, so it fits a log line and one command line argument.
- `version` is required and must be 1. Without it, a block written for a later shape could be read with the wrong meaning. It is checked before anything else, so a newer block is refused for its version, not for a property this game has not heard of.
- Every other property may be left out. It then has the value a new hero of the level has, which the reader is given: full health, the fire staff as the map says, the sword in hand, the torch carried and unlit, the other slots empty.
- An item is named as in `ItemNames`; `null` is an empty slot, which differs from a slot left out.
- An unknown or repeated property, a wrong type or a bad value is refused, naming the property (`InvalidLevelCarryOverException.Property`).
- It is not Tiled's map format; it only shares the item names.

## Consequences

- A property added later, with a default, keeps version 1 saves loading; an older game refuses a save that has it, naming it. A change in the meaning of a property needs version 2 and code that still reads 1.
- Reading needs a new hero of the level, so the level is loaded before its save or `--hero` is read.
- A `--hero` typed by hand must give `version`.
