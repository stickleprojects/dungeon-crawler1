# Level 1 balance run (plan step 9)

29 Dec 2026. Five bots, three difficulties, 1,000 games each. **No balance value, map or rule was changed.** The changes below are proposals for Kieron.

**These figures depend on the map.** Kieron has not yet confirmed looking at it (step 6). They are for `level-1.tmj` with map hash `23e969bf0b3075f4`; if the map changes, run the check again. They are also bot figures, not Kieron's: the Regular bot has not been fitted to his games (steps 10 and 11).

Full reports, with the per-room tables: [shipped numbers](report-2026-12-29-level1-balance/shipped.md), [proposed numbers](report-2026-12-29-level1-balance/proposed.md).

## Shipped numbers against the targets

Percent of games won.

| Bot | Easy | Medium | Hard |
|---|---|---|---|
| **Regular** (target 90 / 65 / 35) | 94.6, a little too easy | **34.7, far too hard** | **0.0** |
| Beginner (at least 65 on easy) | 2.0 | 0.0 | 0.0 |
| Expert (at least 85 medium, 60 hard) | 100.0 | 99.6 | 66.1 |
| Sword only (at most 60 / 30 / 10) | 72.3, too easy | 4.7 | 0.0 |
| Fireball only (at most 60 / 30 / 10) | 60.0, on the line | 5.2 | 0.0 |

No game timed out for the Regular bot. Where it dies on medium (653 of 1,000): the Warden in room 9 (176), the Coffer in room 7 (115), Banshees in the doorways (104) and in room 5 (91). On hard it mostly never gets far: two thirds of its deaths are in doorways.

## Proposed changes

Eight settings, each within 20% of today's. The plan allows three a proposal, so this is three proposals, to be taken in this order.

| Proposal | Setting | Now | Proposed |
|---|---|---|---|
| 1. Medium | `hero.hp` | 30 | 36 |
| | `healing_potion.heal` | 10 | 12 |
| 2. Easy | `easy.enemy_damage_factor` | 0.75 | 0.9 |
| | `easy.enemy_hp_factor` | 0.8 | 0.96 |
| | `easy.enemy_speed_factor` | 0.9 | 1.0 |
| 3. Hard | `hard.enemy_damage_factor` | 1.25 | 1.1 |
| | `hard.enemy_hp_factor` | 1.25 | 1.0 |
| | `hard.enemy_speed_factor` | 1.1 | 1.0 |

With all three, on 1,000 seeds that were not used for tuning (20001 to 21000):

| Bot | Easy | Medium | Hard |
|---|---|---|---|
| **Regular** | **90.2** (met) | **69.4** (near the top of 60 to 70) | **30.4** (near the bottom of 30 to 40) |
| Beginner | 0.6 (missed) | 0.0 | 0.0 |
| Expert | 100.0 | 99.9 | 100.0 |
| Sword only | 47.2 (met) | 12.6 (met) | 0.0 (met) |
| Fireball only | 39.3 (met) | 14.4 (met) | 1.1 (met) |

"Near the top" and "near the bottom": the 95% range crosses the edge of the band, so 1,000 games cannot tell.

What to weigh before accepting:

- **Easy and hard become much closer to medium.** Easy then differs mainly by having fewer monsters (60% against 80%) and 90% damage; hard by having all of them and 110% damage, with medium's hit points and speed.
- **The Expert wins almost always**, hard included. The plan wants hard to be "hard but fair", which this meets, but a good player may find it easy.
- **Hard is very sensitive.** The Regular bot goes from 0% with today's factors to about 58% with all three at 1.0 (medium settings from proposal 1, plus a Coffer change that was not kept).

## Single changes tried on medium

Regular bot, 500 games each, from 34.7%. Useful if proposal 1 is not wanted.

| Change | Win rate |
|---|---|
| `hero.hp` 30 → 36 | 54.6 |
| `healing_potion.heal` 10 → 12 | 47.6 |
| `medium.spawn_percent` 80 → 70 | 45.8 |
| `fire_staff.cooldown_ticks` 45 → 36 | 45.6 |
| `sword.damage_max` 5 → 6 | 44.6 |
| Coffer `damage_max` 6 → 5 | 42.0 |
| Coffer `speed` 4 → 3.3 | 40.0 |
| Coffer `hp` 20 → 16 | 39.6 |
| `banshee.hp` 12 → 10 | 39.2 |
| `banshee.attack_cooldown_ticks` 40 → 48 | 36.2 |

## The Beginner bot

It loses almost every game under both sets of numbers, so no balance change within the limits will meet its target. In the room figures it takes Banshee damage while still in room 1, where none are placed, and it spends 17 seconds there against the Regular's 7. My reading, not checked game by game: it goes after every monster it can see (Kieron's ruling of 28 Dec), so it wakes the rooms beyond and fights a crowd at once. The plan's "at least 65%" was written before that ruling.

## Questions for Kieron

1. Have you looked at the level 1 map? These figures hold only for it as it is.
2. Take the three proposals (step 12), or wait until the Regular bot is fitted to your games (steps 10 and 11)?
3. Is it acceptable that easy and hard end up this close to medium? If not, the other lever is the share of monsters present.
4. The Beginner: change its target to "reported only", or change what it does?
5. The limits file (`tools/BalanceCheck/limits.cfg`) and the bands for the other bots are first guesses. Are they right?

## What was not checked

- Nothing was played by hand or run on a phone.
- The tool counts the Expert's throws over a wall (1.5 to 2 a game); its use of cover and crowd leading cannot be seen from its commands.
- Why the Beginner loses (above) is inferred from room totals.
- The figures were made before `main`'s hero-state change (#136) was merged in. After the merge the Regular bot's shipped figures were identical; the other bots were not rerun.

## Running it again

`~/.local/bin/heavy tools/BalanceCheck/run.sh --games 1000 --jobs 4 --out report.md`; `--balance FILE` scores proposed numbers and checks them against the limits (more than three changed settings are refused). 15 cells took about 10 minutes on the laptop.
