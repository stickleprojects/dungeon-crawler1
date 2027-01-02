# 176. Domain types and compiler-checked cases are not adopted wholesale

## Status

The spike is rejected as a whole, 3 Jan 2027. Parts may be taken case by case.

## Context

Ids in `Game.Core` are all `int`, and a switch with a catch-all arm says nothing when an enum gains a value. A spike (issue #176, PR #181) gave the ids their own types with Vogen and made a missed case fail the build.

Kieron wanted three things from it: less guesswork when analysing a change, fewer tests for defensive code, and fewer null checks.

## Decision

Kieron: do not adopt it as a whole. A part of it may be adopted case by case, as its own item, where it earns its place.

## Why

- Analysis of a change: helped a little, for ids and switch expressions; not measured on a real change.
- Defensive tests: none removed. Any number can be cast to a C# enum, so the guards stay.
- Null checks: not reduced. Markers such as `-1` became `null`, with 11 new `!.Value`.
- Rules held in context: one guidance line could be cut.
- Cost: a clean Core build about 2.5 s slower, 53 new `.Value`, a new package and about 100 changed files.
- No existing bug was found.

The measurements are in [the report](176-domain-types/report.md).

## Consequences

- Do not run the whole spike again without a new reason, such as C# 15 closed hierarchies on .NET 11 (#179) or a bug the types would have caught.
- A candidate part: CS8509 and CS8846 as errors, without the `_` arms, so a switch expression that misses an enum value fails the build. It needs neither the id types nor .NET 11.
- One finding stands: `WorldEvent.OtherId` holds either an entity id or a pickup id.
- Result types were not tried.
