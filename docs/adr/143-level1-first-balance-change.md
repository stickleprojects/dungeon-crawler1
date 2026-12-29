# 143. Level 1: hero 36 hit points and potion 12; easy and hard wait

## Status

Accepted, 29 Dec 2026. Its evidence is in doubt (see Consequences).

## Context

The [balance run](../report-2026-12-29-level1-balance.md) measured level 1 with bots and proposed three changes. The Regular bot won 35% on medium against a target of 65%.

## Decision

Kieron decided:

- Apply the medium proposal now: `hero.hp` 30 to 36, `healing_potion.heal` 10 to 12.
- Hold the easy and hard proposals until the bot is fitted to Kieron's games.
- Easy and hard should not end up close to medium. Hard stays tough and is tuned by the number of monsters.
- The Beginner's target becomes report-only. The other targets and limits stay.

## Consequences

- `balance.cfg` is used by every level; only level 1 was measured.
- The bot the change was judged on ignores a woken Coffer for 5 seconds. With that fixed, the Regular wins 71% on medium at 30 and 10, and 96% at 36 and 12 ([analysis](../report-2026-12-30-level1-bots.md)). If Kieron changes the decision, a new ADR replaces this one.
