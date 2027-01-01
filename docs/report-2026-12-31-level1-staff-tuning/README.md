# Level 1: tuning the fire staff (31 Dec 2026)

Kieron asked for the staff to be tuned so that Fireball only wins at most 60 / 30 / 10% (easy / medium / hard) while the Regular wins 87-93 / 60-70 / 30-40%, changing staff numbers only. **No staff setting tried meets all six.** **Kieron chose C on 1 Jan 2027** ([ADR 148](../adr/148-fire-staff-tuning.md)), and `balance.cfg` now has its numbers. The rest of this report is as it was written before the choice: "Now" is the staff before C.

## Candidates

1,000 games a cell, seeds 20001 to 21000, with the bots of [ADR 147](../adr/147-bot-fireball-accuracy.md). Win %, easy / medium / hard. **Bold** is a target met, or too close to the band's edge to tell.

| | Now | [A](a-within-limits.md) | [B](b-most-targets.md) | [C](c-splash-in-range.md) |
|---|---|---|---|---|
| `fire_staff.cooldown_ticks` | 45 | 54 | 60 | 60 |
| `fire_staff.wind_up_ticks` | 15 | 18 | 18 | 20 |
| `fire_staff.splash` | 1.6 | 1.28 | 1.0 | 1.2 |
| Regular (87-93 / 60-70 / 30-40) | 99.1 / 87.1 / 19.8 | 95.3 / 76.3 / 4.7 | **91.9 / 60.9** / 1.4 | **93.7 / 65.5** / 3.1 |
| Fireball only (at most 60 / 30 / 10) | 98.5 / 80.5 / 23.6 | 92.3 / **31.8 / 0.0** | 83.1 / **12.5 / 0.0** | 87.7 / 34.8 / **0.0** |
| Expert (medium 85+, hard 60+) | **99.9 / 83.1** | **100 / 87.5** | **99.6** / 56.9 | **99.4 / 77.7** |
| Sword only (at most 60 / 30 / 10) | 80.3 / **20.1 / 0.0** | the same | the same | the same |
| Inside `limits.cfg` | | yes | no | no |

- **A** is inside `limits.cfg`. It moves Fireball only and the Regular's easy and medium towards their targets, but none of the Regular's reaches its band, and hard falls further from it.
- **B** meets the most staff targets (four of six), but the Expert drops under its hard floor. Its splash is below the limits' range (1.2 to 2), and cooldown and splash change by more than 20%.
- **C** is the one the agent would pick: the Regular's medium is in its band and easy at its edge, and the Expert keeps both targets. It still misses the Regular's hard and Fireball only's easy, and its medium by 5 points. All three values are inside their ranges, but each changes by more than the 20% limit (cooldown and wind-up 33%, splash 25%).

## Why all six cannot be met with the staff

- **Regular hard against Regular medium.** Only a stronger staff raises hard, and it raises medium too: a cooldown of 36 ticks gives 99 / 97 / 42%. Every weaker staff lowers hard.
- **Fireball only easy.** The lowest seen was 66.7% (cooldown 90), and there the Regular won only 80 / 31 / 0%.
- **Damage is not free to change.** `limits.cfg` requires exactly two full fireballs to kill a Cinder Shade, and the lower damage tried (5 to 8, 4 to 6) broke that.
- Sword only misses its easy target whatever the staff does.

Hard would need a change that is not the staff's, such as the monsters placed (see the [30 Dec analysis](../report-2026-12-30-level1-bots.md)). That was not tried here.

## What was tried

Regular and Fireball only, 300 games a cell (about 5 points either way), or 500 where marked `*`. Win %, easy / medium / hard. Settings not named are as shipped.

| Changed | Regular | Fireball only |
|---|---|---|
| nothing | 99 / 86 / 19 | 98 / 79 / 22 |
| cooldown 36 | 99 / 97 / 42 | 100 / 98 / 23 |
| cooldown 36, wind-up 12 | 99 / 95 / 46 | 100 / 99 / 21 |
| cooldown 54 | 97 / 79 / 9 | 94 / 64 / 0 |
| cooldown 75 | 86 / 59 / 1 | 86 / 44 / 7 |
| cooldown 90 | 80 / 31 / 0 | 67 / 25 / 1 |
| wind-up 18 | 99 / 88 / 26 | 98 / 69 / 12 |
| wind-up 30 | 100 / 78 / 23 | 94 / 78 / 20 |
| splash 1.28 | 98 / 87 / 18 | 98 / 78 / 10 |
| splash 0.8 | 98 / 86 / 8 | 95 / 77 / 1 |
| instant damage 3 to 4 | 98 / 87 / 20 | 97 / 77 / 19 |
| instant damage 1 to 2 | 93 / 81 / 13 | 93 / 76 / 11 |
| instant damage 8 to 9 | 100 / 90 / 27 | 99 / 81 / 35 |
| range 5 | 97 / 59 / 0 | 93 / 49 / 0 |
| range 3.5 | 78 / 23 / 0 | 80 / 29 / 0 |
| ball speed 5 | 98 / 93 / 15 | 97 / 69 / 0 |
| ball speed 3 | 95 / 78 / 0 | 93 / 57 / 0 |
| cooldown 54, wind-up 18, splash 1.28 | 96 / 79 / 4 | 91 / 29 / 0 |
| cooldown 54, wind-up 30 * | 95 / 78 / 7 | 92 / 62 / 0 |
| cooldown 60, wind-up 30 * | 95 / 64 / 6 | 87 / 42 / 1 |
| cooldown 60, instant damage 5 to 6 | 98 / 64 / 5 | 94 / 42 / 0 |
| cooldown 60, splash 1.0 * | 94 / 51 / 5 | 88 / 26 / 0 |
| cooldown 60, wind-up 18, splash 1.0 * | 92 / 61 / 1 | 83 / 11 / 0 |
| cooldown 60, wind-up 20, splash 1.0 * | 92 / 60 / 3 | 82 / 11 / 0 |
| cooldown 60, wind-up 20, splash 1.2 * | 93 / 63 / 2 | 87 / 33 / 0 |
| cooldown 62, wind-up 18, splash 1.0 * | 91 / 60 / 0 | 85 / 18 / 0 |
| cooldown 65, splash 1.0 * | 89 / 50 / 2 | 83 / 35 / 0 |
| cooldown 65, wind-up 18, splash 1.0 | 91 / 54 / 5 | 78 / 26 / 0 |
| cooldown 65, wind-up 30, splash 1.2 | 92 / 53 / 2 | 80 / 34 / 0 |
| cooldown 66, wind-up 24 * | 94 / 59 / 4 | 70 / 33 / 1 |
| cooldown 70, wind-up 30 | 88 / 45 / 9 | 74 / 30 / 1 |
| cooldown 72, wind-up 30 | 86 / 50 / 10 | 76 / 30 / 0 |
| cooldown 75, splash 0.8 | 82 / 50 / 0 | 72 / 29 / 0 |
| cooldown 75, wind-up 18, splash 1.2 | 90 / 56 / 0 | 74 / 38 / 0 |
| cooldown 75, wind-up 24 | 84 / 61 / 4 | 80 / 36 / 0 |
| cooldown 75, wind-up 30 | 86 / 63 / 4 | 72 / 34 / 1 |
| cooldown 75, wind-up 30, splash 0.8 | 83 / 52 / 0 | 71 / 23 / 0 |
| cooldown 75, wind-up 30, splash 1.2 | 84 / 55 / 3 | 72 / 32 / 0 |
| cooldown 75, instant damage 5 to 6 | 88 / 62 / 2 | 86 / 44 / 10 |

## Running a candidate again

The limits are measured against the shipped file. Before C was applied, A was inside `limits.cfg` and B and C were refused by it, so they needed a loose copy:

```
sed -E 's/^max_change_percent .*/max_change_percent 100/; s/^range (fire_staff\.[a-z_]+) .*/range \1 0 200/' tools/BalanceCheck/limits.cfg > LOOSE
~/.local/bin/heavy tools/BalanceCheck/run.sh --games 1000 --first-seed 20001 --limits LOOSE \
    --balance docs/report-2026-12-31-level1-staff-tuning/c-splash-in-range.cfg --out OUT.md
```

## What was not measured

Nothing was played by hand or on a phone; a wind-up of 18 or 20 ticks may feel slow, and no bot can tell that. Only level 1 was run.
