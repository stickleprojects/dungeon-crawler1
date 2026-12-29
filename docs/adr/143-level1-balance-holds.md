# 143. Level 1: the balance numbers stay until the bots are right

## Status

Accepted, 30 Dec 2026.

## Context

The [balance run](../report-2026-12-29-level1-balance.md) measured level 1 with bots and proposed three changes. On 29 Dec Kieron chose to apply the medium one (`hero.hp` 30 to 36, `healing_potion.heal` 10 to 12). Before it was merged, a fault was found in the bots: a woken Coffer is ignored for 5 seconds. With it fixed, the Regular bot wins 71% on medium at 30 and 10, and 96% at 36 and 12, against a target of 60 to 70% ([analysis](../report-2026-12-30-level1-bots.md)).

## Decision

Kieron decided:

- Go back to 30 and 10. `balance.cfg` does not change (30 Dec).
- Hold the easy and hard proposals until the bot is fitted to Kieron's games (29 Dec).
- Easy and hard should not end up close to medium. Hard stays tough and is tuned by the number of monsters (29 Dec).
- The Beginner's target becomes report-only. The other targets and limits stay (29 Dec).

## Consequences

- The bot faults come before any further tuning; they are listed in `ROADMAP.md` and not yet fixed.
