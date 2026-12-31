# 146. The bots release a fireball on the monster and use the instant cast

## Status

Accepted, 31 Dec 2026.

## Context

The [bot analysis](../report-2026-12-30-level1-bots.md) found that the bots threw at the point where they saw a monster, and that the Regular never cast the instant cast. A player's release on a monster follows it, and a player taps. Both faults skewed the balance check.

## Decision

Kieron decided: the bots aim fireballs at the monster and use the instant cast, the balance check is run again, and no game number is tuned.

The agent chose, for Kieron to change:

- Aim error is removed: a throw released on the monster has nothing for it to move.
- A bot with both weapons, the staff and the instant cast taps a monster that has noticed it, out of the sword's reach and within 4 units.

## Consequences

- The [new results](../report-2026-12-31-level1-bot-aim/balance.md) replace the earlier ones as the basis for tuning. The Regular wins 99.4 / 90.6 / 26.5% on easy / medium / hard.
- Fireball only wins 99.5 / 78.4 / 69.3%, far over its targets.
