# 176. Domain types and compiler-checked cases in Game.Core

## Status

Accepted when the PR for issue 176 merges.

## Context

Ids in `Game.Core` were all `int`, some with `-1` or `0` meaning "none", and a switch with a catch-all arm said nothing when an enum gained a value. Issue 176 asked for a spike: give the ids their own types, make a missed case fail the build, and measure what that is worth.

## Decision

Kieron: run the spike. Merging its PR keeps the following, unless he asks for less.

- `EntityId`, `ItemId`, `PickupId` and `GlobalTileId` are Vogen 8.0.7 value objects (Apache-2.0). "None" is a nullable id.
- In `Game.Core` a missed enum value is a build error in a switch expression (CS8509, CS8846) and in a switch statement (IDE0010).

The agent's recommendation is to **narrow**: keep the ids and the switch expression errors, and drop IDE0010 if its cost grates. The measurements are in [the report](176-domain-types/report.md).

## Consequences

- A switch expression over an enum has no `_` arm. Where an unnamed value must still throw a particular exception, an `Enum.IsDefined` check stands in front of the switch. Nothing stops someone adding `_` back.
- Every switch statement in Core needs a `default`, including one over a string.
- `.Value` appears where an id meets a number: the state hash, drawing order, geometry and the playtest records.
- `default(EntityId)` does not compile, but an array or an unassigned field of an id is still uninitialised, and reading it throws.
- The type switch in `World.Submit` cannot be checked until C# 15.
