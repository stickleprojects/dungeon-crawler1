# 000. "Carry-over" becomes the hero state that is saved and restored

## Status

Accepted, 29 Dec 2026.

## Context

[ADR 132](132-carried-hero-json.md) and the code called what the hero takes into the next level a "carry-over", a thing of its own beside the saved game. After approving that step, Kieron said: "Nothing stays behind, have a feature to save hero state and restore it and remove the concept of carry over".

## Decision

Kieron decided: there is one concept, the hero's state, which is saved and restored. The names are the agent's.

| Before | Now |
|---|---|
| `LevelCarryOver` | `HeroState` |
| `LevelCarryOverJson` | `HeroStateJson` |
| `InvalidLevelCarryOverException` | `InvalidHeroStateException` |
| `World.HeroCarryOver()` | `World.HeroState()` |
| `WorldSetup.Carried` | `WorldSetup.Hero` |

The plan no longer has a rule about what "stays behind".

## Consequences

- Behaviour and the JSON, its property names and its version are unchanged.
- ADR 132's decision stands: it is not superseded, it only uses the old names.
