# 148. The fire staff is slower and splashes less

## Status

Accepted, 1 Jan 2027.

## Context

Kieron asked (31 Dec) for Fireball only to win at most 60 / 30 / 10% (easy / medium / hard) while the Regular wins 87-93 / 60-70 / 30-40%, changing the staff only. No setting tried met all six ([report](../report-2026-12-31-level1-staff-tuning/README.md)).

## Decision

Kieron chose candidate C (1 Jan 2027), knowing that it goes past the 20% change limit of `limits.cfg`:

| `balance.cfg` | Was | Now |
|---|---|---|
| `fire_staff.cooldown_ticks` | 45 | 60 |
| `fire_staff.wind_up_ticks` | 15 | 20 |
| `fire_staff.splash` | 1.6 | 1.2 |

`limits.cfg` does not change. It measures a proposal against the shipped file, so its 20% now counts from these numbers, and all three are inside their ranges.

## Consequences

- [Results](148-fire-staff-tuning/balance.md) at the committed numbers.
- The Regular's hard target and Fireball only's easy and medium targets are still missed. Hard needs something other than the staff.
- Nothing was played by hand or on a phone; the slower wind-up may feel bad.
