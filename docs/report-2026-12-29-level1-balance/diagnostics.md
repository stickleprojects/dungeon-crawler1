# Balance check diagnostics

**Run at hero.hp 36 and potion 12, which were not kept (30 Dec). The shipped numbers are 30 and 10.**

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=cd6117185bcbc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: 12e8f589462412d80bf270145c817d544cf888d6
- Took: 846.7 s, up to 4 games at once

Each figure is an average over the games of its column: the games won, or those lost (died or timed out). So under a "death" heading a place or a killer reads as the share of the lost games. "-": nothing of the kind happened, or no game is in the column.

Rerun (with `applied.md`): `~/.local/bin/heavy tools/BalanceCheck/run.sh --games 1000 --first-seed 20001 --jobs 4 --out docs/report-2026-12-29-level1-balance/applied.md --diagnostics docs/report-2026-12-29-level1-balance/diagnostics.md`

These are the bots as committed, which have the fault described at the top of `experiments.md`; `diagnostics-fix1.md` is the same report with it fixed.

## beginner

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 81 | 919 | 0 | 1000 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.05 | 0.06 | - | 0.07 | - | 0.06 |
| standing between swings or throws | 6.43 | 4.52 | - | 5.7 | - | 4.38 |
| standing ready | 0.05 | 0.04 | - | 0.01 | - | 0.01 |
| walking | 1.63 | 2.09 | - | 1.21 | - | 0.54 |
| winding up a fireball | 4.46 | 7.12 | - | 5.14 | - | 4.22 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 8.43 | 5.71 | - | 4.6 | - | 2.05 |
| OpenChest | 5.21 | 1 | - | 1 | - | 1 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 40.68 | 28.2 | - | 21.22 | - | 15.49 |
| InstantCast | 1.64 | 0 | - | - | - | - |
| MoveTo | 125.22 | 34.84 | - | 25.24 | - | 17.58 |
| OpenChest | 8.96 | 1.01 | - | 1 | - | 1 |
| SelectWeapon | 8.16 | 5.25 | - | 4.27 | - | 3.35 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.58 | - | 0.83 | - | 1.08 |
| cinder_shade | - | 0.14 | - | 0.24 | - | 0.01 |
| gnashing_coffer | - | 0.03 | - | 0.01 | - | - |
| hollow_warden | - | 0.34 | - | 0.03 | - | - |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.75 | - | 1.1 | - | 1.62 |
| cinder_shade | - | 0.18 | - | 0.28 | - | 0.02 |
| gnashing_coffer | - | 0.02 | - | 0.01 | - | - |
| hollow_warden | - | 0.33 | - | 0.02 | - | - |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.1 | - | 1.11 | - | 1.08 |
| start rooms they came from | - | 1 | - | 1 | - | 0.99 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.55 | - | 0.75 | - | 0.98 |
| cinder_shade | - | 0.12 | - | 0.22 | - | 0.02 |
| gnashing_coffer | - | 0.01 | - | 0 | - | - |
| hollow_warden | - | 0.32 | - | 0.02 | - | - |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | 0.04 | - | 0.07 | - | 0.24 |
| room 3 | - | - | - | - | - | 0.01 |
| room 4 | - | 0.08 | - | 0 | - | - |
| room 5 | - | 0.01 | - | 0.14 | - | 0.21 |
| room 6 | - | 0 | - | 0.1 | - | 0.5 |
| room 7 | - | 0.15 | - | 0.07 | - | - |
| room 8 | - | 0.37 | - | 0.56 | - | 0.05 |
| room 9 | - | 0.34 | - | 0.05 | - | - |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hurt nothing | 18.36 | 13.7 | - | 9.96 | - | 7.28 |
| fireballs wound up | 28.67 | 20.24 | - | 14.93 | - | 12.13 |
| instant casts | 1.64 | 0 | - | - | - | - |
| sword swings | 22.74 | 13.71 | - | 11.82 | - | 6.14 |
| wind-ups cancelled by walking | 0.16 | 0.2 | - | 0.13 | - | 0.09 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 77.32 | 39.61 | - | 37.05 | - | 40.45 |
| sword | 77.44 | 45.36 | - | 40.78 | - | 21.38 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 20.77 | 29.14 | - | 32.19 | - | 31.16 |
| cinder_shade | 2.88 | 3.94 | - | 3.71 | - | 4.84 |
| gnashing_coffer | 7.11 | 0.08 | - | 0.02 | - | - |
| hollow_warden | 8.88 | 2.87 | - | 0.08 | - | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.15 | 0.04 | - | - | - | - |
| doorways from room 5 | 1.02 | 0.86 | - | 1.56 | - | 1.68 |
| doorways from room 7 | 0.35 | 0.55 | - | 0.14 | - | - |
| doorways from room 8 | 0.36 | 0.2 | - | 0.17 | - | - |
| doorways from room 9 | - | 0.06 | - | 0.05 | - | - |
| room 1 from room 2 | 9.64 | 10.13 | - | 15.66 | - | 22.15 |
| room 3 from room 3 | 1.58 | 1.08 | - | 2.19 | - | 4.83 |
| room 4 from room 4 | 3.58 | 0.62 | - | 0.03 | - | - |
| room 4 from room 6 | 0.44 | - | - | - | - | - |
| room 4 from room 7 | 0.95 | 0.09 | - | - | - | - |
| room 5 from room 4 | 0.07 | 0.03 | - | - | - | - |
| room 5 from room 5 | 2 | 2.13 | - | 3.1 | - | 1.5 |
| room 5 from room 6 | 3.83 | - | - | - | - | - |
| room 5 from room 7 | 0.98 | 0.01 | - | - | - | - |
| room 5 from room 8 | 0.06 | 0.05 | - | 0.02 | - | - |
| room 6 from room 5 | 2.06 | 7.29 | - | 7.87 | - | 5.67 |
| room 6 from room 7 | 0.59 | 0 | - | - | - | - |
| room 7 from room 4 | 1.35 | 0.24 | - | 0 | - | - |
| room 7 from room 7 | 2.28 | 1.22 | - | 0.22 | - | - |
| room 7 from room 8 | - | 0.24 | - | 0.07 | - | - |
| room 8 from room 7 | 0.12 | 1.7 | - | 0.2 | - | - |
| room 8 from room 8 | 3.11 | 5.53 | - | 4.38 | - | 0.17 |
| room 8 from room 9 | 2.06 | 0.62 | - | 0.13 | - | - |
| room 9 from room 9 | 3.04 | 3.34 | - | 0.22 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 5.59 | 5.01 | - | 4.56 | - | 2.15 |
| cinder_shade | 2.25 | 2.24 | - | 1.49 | - | 1 |
| gnashing_coffer | 1.15 | 0.01 | - | - | - | - |
| hollow_warden | 2 | 0.2 | - | 0 | - | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.04 | 2.24 | - | 2.4 | - | 2.72 |
| most start rooms awake at once | 1 | 1.12 | - | 1.08 | - | 1 |
| most woken in one tick | 1.6 | 1.61 | - | 2 | - | 2.32 |
| woken in the game | 10.99 | 8.78 | - | 7.42 | - | 5.02 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 6.25 | 1.01 | - | 1 | - | 1 |
| hit points gained | 32.52 | 0.04 | - | - | - | - |
| hit points of potions wasted at full health | 6.15 | - | - | - | - | - |
| potions dropped | 4.44 | 0.01 | - | - | - | - |
| potions drunk | 3.22 | 0 | - | - | - | - |
| potions left on the floor at the end | 1.22 | 0 | - | - | - | - |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.87 | 4.16 | - | 2.48 | - | 1.11 |
| room 1 | 16.65 | 16.73 | - | 16.73 | - | 16.83 |
| room 2 | 3.14 | 3.14 | - | 3.23 | - | 3.23 |
| room 3 | 6.9 | 6.36 | - | 6.63 | - | 7.5 |
| room 4 | 8.03 | 0.52 | - | 0.01 | - | - |
| room 5 | 18.55 | 4.38 | - | 3.49 | - | 0.65 |
| room 6 | 14.88 | 11.35 | - | 10.98 | - | 7.75 |
| room 7 | 12.52 | 2.34 | - | 0.25 | - | - |
| room 8 | 14.72 | 10.39 | - | 4.44 | - | 0.1 |
| room 9 | 11.29 | 2.88 | - | 0.18 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 28.89 | 0 | - | - | - | - |
| seconds | 113.56 | 62.25 | - | 48.43 | - | 37.17 |
| **time out: the last 30 s** |  |  |  |  |  |  |
| different tiles stood on | - | 0 | - | - | - | - |
| monsters left alive | - | 0 | - | - | - | - |
| **time out: where he stood** |  |  |  |  |  |  |
| room 8 | - | 0 | - | - | - | - |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.38 | 0.34 | - | 0.19 | - | 0.18 |
| warned blows that landed with no walk order | 3.72 | 1.61 | - | 0.85 | - | 0.79 |
| warnings followed by a walk order | 4.69 | 1.47 | - | 0.91 | - | 0.66 |
| warnings given | 12.06 | 6 | - | 3.79 | - | 2.32 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 8.16 | 5.25 | - | 4.27 | - | 3.35 |
| games the fire staff was found | 1 | 1 | - | 1 | - | 1 |
| games the instant cast was found | 0.8 | 0 | - | - | - | - |
| seconds until it was found, over all games | 2.1 | 2.1 | - | 2.1 | - | 2.1 |
| seconds with the fire staff in hand | 54.56 | 31.6 | - | 23.84 | - | 20.62 |
| seconds with the sword in hand | 59 | 30.65 | - | 24.59 | - | 16.54 |

## regular

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 987 | 13 | 694 | 306 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.09 | 0.15 | 0.07 | 0.06 | - | 0.03 |
| standing between swings or throws | 12.13 | 13.31 | 14.83 | 12.66 | - | 7.96 |
| standing ready | 0.01 | - | 0.02 | 0.02 | - | 0.01 |
| walking | 0.8 | 0.85 | 1.39 | 1.76 | - | 0.42 |
| winding up a fireball | 0.39 | 1 | 1.41 | 1.67 | - | 0.44 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 9.96 | 7.31 | 11.86 | 8.12 | - | 3.26 |
| OpenChest | 6.58 | 5.08 | 6.74 | 5.59 | - | 4.17 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 47.93 | 33.54 | 55.33 | 37.95 | - | 16.74 |
| MoveTo | 90.44 | 50.15 | 130.54 | 68.24 | - | 26.1 |
| OpenChest | 18.94 | 18 | 21.7 | 18.96 | - | 13.21 |
| SelectWeapon | 18.86 | 14.15 | 20.95 | 14.9 | - | 5.88 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.46 | - | 0.32 | - | 0.9 |
| cinder_shade | - | 0.15 | - | 0.07 | - | 0.02 |
| gnashing_coffer | - | 0.38 | - | 0.5 | - | 0.36 |
| hollow_warden | - | 0.08 | - | 0.3 | - | 0.06 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 1 | - | 0.66 | - | 1.78 |
| cinder_shade | - | 0.23 | - | 0.17 | - | 0.04 |
| gnashing_coffer | - | 0.85 | - | 0.61 | - | 0.74 |
| hollow_warden | - | 0.08 | - | 0.3 | - | 0.06 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.08 | - | 1.19 | - | 1.35 |
| start rooms they came from | - | 1 | - | 1.09 | - | 1.22 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.46 | - | 0.23 | - | 0.78 |
| cinder_shade | - | 0.08 | - | 0.06 | - | 0.03 |
| gnashing_coffer | - | 0.38 | - | 0.42 | - | 0.14 |
| hollow_warden | - | 0.08 | - | 0.29 | - | 0.06 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | 0.14 | - | 0.47 |
| room 4 | - | - | - | 0.03 | - | 0.06 |
| room 5 | - | 0.08 | - | 0.07 | - | 0.33 |
| room 6 | - | - | - | 0.03 | - | 0.01 |
| room 7 | - | 0.23 | - | 0.25 | - | 0.04 |
| room 8 | - | 0.62 | - | 0.22 | - | 0.07 |
| room 9 | - | 0.08 | - | 0.28 | - | 0.02 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hurt nothing | 13.12 | 9.92 | 14.23 | 9.8 | - | 3.47 |
| fireballs wound up | 29.18 | 20.54 | 32.52 | 22.65 | - | 10.2 |
| sword swings | 24.61 | 19.69 | 37.26 | 25.38 | - | 14.23 |
| wind-ups cancelled by walking | 2.22 | 1.54 | 3.16 | 2.36 | - | 1.13 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 94.56 | 63.62 | 113.62 | 81.49 | - | 51.62 |
| sword | 81.65 | 64.46 | 131.78 | 88.91 | - | 51.59 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 17 | 16.23 | 26.86 | 22.61 | - | 18.63 |
| cinder_shade | 5.39 | 4.15 | 9.59 | 8.28 | - | 4.62 |
| gnashing_coffer | 14.84 | 23.54 | 22.67 | 25.8 | - | 16.97 |
| hollow_warden | 6.44 | 7.77 | 14.19 | 10.57 | - | 2.76 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 2 | 2.48 | 2.62 | - | - | - | - |
| doorways from room 3 | 0.42 | 0.85 | 0.85 | 1.29 | - | 0.05 |
| doorways from room 5 | 2.28 | 0.92 | 2.58 | 3.18 | - | 6.51 |
| doorways from room 6 | 3.45 | 4.38 | 4.96 | 5.68 | - | 6.02 |
| doorways from room 7 | 1.99 | 3.62 | 2.57 | 1.42 | - | 0.15 |
| doorways from room 8 | 0.03 | - | 1.55 | 1.36 | - | 0.79 |
| doorways from room 9 | 0.01 | - | 0.6 | 0.15 | - | - |
| room 1 from room 2 | - | - | 2.99 | 3.08 | - | 5.81 |
| room 3 from room 3 | 1.34 | 1.08 | 1.9 | 1.69 | - | 3.88 |
| room 4 from room 3 | - | - | 0.01 | 0.01 | - | - |
| room 4 from room 4 | 2.83 | 7.46 | 4.41 | 7.11 | - | 2.69 |
| room 4 from room 7 | 0.47 | - | 0.72 | 0.21 | - | 0.27 |
| room 4 from room 8 | 0 | - | 0.01 | - | - | - |
| room 5 from room 3 | - | - | 0.09 | 0.26 | - | - |
| room 5 from room 5 | 2.86 | 3.08 | 5.42 | 5.38 | - | 3.96 |
| room 5 from room 6 | 1.19 | 1.85 | 1.01 | 0.6 | - | 0.81 |
| room 5 from room 7 | 0.36 | 0.77 | 0.21 | 0.19 | - | - |
| room 5 from room 8 | 0.02 | 0.15 | - | 0.01 | - | - |
| room 6 from room 3 | 0.09 | - | 0.59 | 1.38 | - | - |
| room 6 from room 5 | - | - | 0.45 | 0.67 | - | 0.22 |
| room 6 from room 6 | 3.26 | 1.54 | 5.83 | 6.58 | - | 9.28 |
| room 6 from room 7 | - | - | 0.01 | 0.01 | - | - |
| room 6 from room 8 | - | - | 0.01 | 0.01 | - | - |
| room 6 from room 9 | - | - | 0.01 | - | - | - |
| room 7 from room 7 | 3.54 | 8.77 | 6.92 | 9.66 | - | 0.87 |
| room 7 from room 8 | 0.64 | - | 0.71 | 0.39 | - | 0.06 |
| room 7 from room 9 | - | - | 0.01 | - | - | - |
| room 8 from room 7 | 2.95 | 7 | 5.83 | 5.62 | - | 0.51 |
| room 8 from room 8 | 6.38 | 6.92 | 8.49 | 5.94 | - | 0.92 |
| room 8 from room 9 | 1.02 | - | 1.92 | 0.72 | - | 0.07 |
| room 9 from room 7 | 0.01 | - | - | - | - | - |
| room 9 from room 8 | 0 | 0.38 | 0.01 | - | - | - |
| room 9 from room 9 | 6.02 | 0.31 | 12.63 | 4.64 | - | 0.14 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.49 | 5 | 8.14 | 6.29 | - | 2.48 |
| cinder_shade | 2.81 | 1.38 | 3.41 | 1.97 | - | 1.15 |
| gnashing_coffer | 1.58 | 1.54 | 1.74 | 1.22 | - | 0.71 |
| hollow_warden | 2 | 1 | 2 | 0.8 | - | 0.13 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.83 | 3.08 | 3.35 | 3.59 | - | 3.77 |
| most start rooms awake at once | 1.97 | 1.92 | 2.11 | 2.21 | - | 2 |
| most woken in one tick | 1.8 | 1.62 | 2.27 | 2.35 | - | 2.49 |
| woken in the game | 12.87 | 10.46 | 15.29 | 11.94 | - | 6.88 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.58 | 4.69 | 7.74 | 5.08 | - | 3.81 |
| hit points gained | 31.65 | 15.69 | 54.76 | 31.25 | - | 6.98 |
| hit points of potions wasted at full health | 0.3 | - | 0.14 | 0.08 | - | - |
| potions dropped | 5.58 | 3.62 | 5.74 | 3.65 | - | 2.75 |
| potions drunk | 2.66 | 1.31 | 4.57 | 2.61 | - | 0.58 |
| potions left on the floor at the end | 2.92 | 2.31 | 1.17 | 1.04 | - | 2.17 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 10.34 | 9 | 11.66 | 8.42 | - | 4.3 |
| room 1 | 6.87 | 6.87 | 7.88 | 7.88 | - | 8.26 |
| room 2 | 3.57 | 3.57 | 3.43 | 3.43 | - | 3.43 |
| room 3 | 5.62 | 5.54 | 5.76 | 5.5 | - | 7.12 |
| room 4 | 15 | 8.56 | 16.9 | 10.4 | - | 2.33 |
| room 5 | 13.41 | 13.72 | 18 | 12.77 | - | 3.37 |
| room 6 | 6.85 | 6.12 | 11.56 | 9.67 | - | 6.9 |
| room 7 | 9.35 | 3.31 | 11.35 | 5.86 | - | 0.58 |
| room 8 | 18.05 | 9.38 | 24.59 | 10.3 | - | 1.43 |
| room 9 | 11.66 | 0.65 | 12.45 | 2.28 | - | 0.08 |
| **the game** |  |  |  |  |  |  |
| hit points left | 23.99 | - | 17.45 | - | - | - |
| seconds | 100.71 | 66.71 | 123.59 | 76.51 | - | 37.78 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.8 | 1.15 | 1.45 | 1.75 | - | 0.3 |
| warned blows that landed with no walk order | 5.72 | 7.38 | 7.18 | 6.9 | - | 3.56 |
| warnings followed by a walk order | 5.14 | 3.92 | 6.99 | 5.26 | - | 1.96 |
| warnings given | 13.87 | 13 | 18.25 | 14.78 | - | 7.95 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 18.86 | 14.15 | 20.95 | 14.9 | - | 5.88 |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 1 | 0.08 | 1 | 0.43 | - | 0.06 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the fire staff in hand | 47.84 | 33.77 | 54.31 | 36.21 | - | 18.59 |
| seconds with the sword in hand | 52.87 | 32.94 | 69.27 | 40.31 | - | 19.19 |

## expert

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 1000 | 0 | 999 | 1 | 833 | 167 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.04 | - | 0.05 | - | 0.04 | 0.04 |
| standing between swings or throws | 2.7 | - | 3.76 | 5 | 6 | 5.64 |
| standing ready | 0.01 | - | 0 | - | 0.01 | 0.01 |
| walking | 0.58 | - | 1.17 | 7 | 2.78 | 6.07 |
| winding up a fireball | 0.1 | - | 0.11 | 1 | 0.36 | 0.57 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 6.43 | - | 7.87 | 5 | 9.7 | 7.32 |
| OpenChest | 4.62 | - | 5.06 | 2 | 4.84 | 3.62 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 40.85 | - | 52.95 | 48 | 69 | 51.98 |
| InstantCast | 0.02 | - | - | - | 0.31 | 1.94 |
| MoveTo | 101.55 | - | 110.86 | 93 | 121.43 | 98.32 |
| OpenChest | 46.59 | - | 43.05 | 27 | 39.44 | 36.88 |
| SelectWeapon | 11.42 | - | 13.13 | 13 | 20.5 | 19.57 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | - | - | 0.44 |
| cinder_shade | - | - | - | - | - | 0.3 |
| gnashing_coffer | - | - | - | - | - | 0.39 |
| hollow_warden | - | - | - | 1 | - | 0.51 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | - | - | - | - | 0.5 |
| cinder_shade | - | - | - | 1 | - | 0.08 |
| gnashing_coffer | - | - | - | - | - | 0.37 |
| hollow_warden | - | - | - | 1 | - | 0.19 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | - | - | 1 | - | 1.64 |
| start rooms they came from | - | - | - | 1 | - | 1.04 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | - | - | 0.43 |
| cinder_shade | - | - | - | - | - | 0.02 |
| gnashing_coffer | - | - | - | - | - | 0.36 |
| hollow_warden | - | - | - | 1 | - | 0.19 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | - | - | 0.02 |
| room 7 | - | - | - | - | - | 0.37 |
| room 8 | - | - | - | - | - | 0.06 |
| room 9 | - | - | - | 1 | - | 0.54 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 0.87 | - | 0.9 | - | 0.91 | 0.21 |
| fireballs that hurt nothing | 0.87 | - | 0.9 | - | 0.91 | 0.21 |
| fireballs wound up | 26.94 | - | 31.44 | 36 | 38 | 30.83 |
| instant casts | 0.02 | - | - | - | 0.31 | 1.94 |
| sword swings | 11.79 | - | 20.33 | 12 | 33.59 | 21.78 |
| wind-ups cancelled by walking | 5.53 | - | 6.33 | 18 | 8.04 | 8.14 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 128.4 | - | 170.83 | 121 | 219.78 | 177.94 |
| sword | 38.32 | - | 70.31 | 35 | 120.98 | 76.98 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 6.07 | - | 10.39 | 32 | 25.38 | 33.31 |
| cinder_shade | 1.06 | - | 1.74 | 6 | 5.48 | 7.78 |
| gnashing_coffer | 2.26 | - | 5.09 | - | 10.05 | 13.03 |
| hollow_warden | 0.27 | - | 1.04 | 8 | 1.4 | 1.43 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.02 | - | 0.19 | - | 0.21 | - |
| doorways from room 5 | 0.73 | - | 1.74 | 4 | 0.28 | 0.26 |
| doorways from room 7 | 0.04 | - | 0.02 | - | 0.24 | 0.41 |
| doorways from room 8 | 0.04 | - | 0.02 | - | 0.02 | 0.03 |
| doorways from room 9 | 0.05 | - | 0.01 | - | 0.12 | 0.28 |
| room 1 from room 2 | - | - | - | - | 1.54 | 1.66 |
| room 3 from room 3 | 0.34 | - | 0.38 | - | 0.58 | 0.46 |
| room 3 from room 5 | 1.3 | - | 3.39 | 6 | 9.11 | 9.89 |
| room 4 from room 4 | 0.15 | - | 0.36 | - | 0.44 | 0.25 |
| room 4 from room 7 | 0.01 | - | 0.04 | - | 0.27 | 0.09 |
| room 4 from room 8 | 0 | - | - | - | - | - |
| room 4 from room 9 | 0.02 | - | 0.07 | - | 0 | - |
| room 5 from room 5 | 0.22 | - | 0.49 | - | 1.3 | 2.44 |
| room 5 from room 6 | 0.12 | - | 0.11 | - | 0.31 | 0.39 |
| room 5 from room 7 | - | - | - | - | 0.11 | 0.56 |
| room 5 from room 8 | 0.02 | - | 0.01 | - | 0.03 | 0.13 |
| room 5 from room 9 | 0.03 | - | 0.02 | - | 0.18 | 0.25 |
| room 6 from room 5 | 0.91 | - | 0.32 | - | 0.14 | 0.1 |
| room 6 from room 6 | 0.2 | - | 0.22 | - | 3 | 4.05 |
| room 6 from room 8 | - | - | - | - | 0.33 | 0.29 |
| room 6 from room 9 | - | - | - | - | 0.08 | - |
| room 7 from room 7 | 1.89 | - | 4.72 | - | 5.31 | 7.93 |
| room 7 from room 8 | 0.03 | - | 0.04 | - | 0.02 | 0.04 |
| room 7 from room 9 | - | - | 0.04 | - | 0.01 | - |
| room 8 from room 7 | - | - | 0.04 | - | 2.36 | 1.59 |
| room 8 from room 8 | 2.56 | - | 3.49 | 6 | 10.86 | 11.51 |
| room 8 from room 9 | 0.13 | - | 0.29 | - | 0.45 | 0.35 |
| room 9 from room 7 | - | - | 0 | - | 0.17 | - |
| room 9 from room 8 | - | - | 0.02 | 6 | 0.02 | 0.04 |
| room 9 from room 9 | 0.84 | - | 2.23 | 24 | 4.82 | 12.55 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.26 | - | 8.12 | 7 | 9.89 | 8.59 |
| cinder_shade | 2.71 | - | 3.36 | 2 | 4 | 3.08 |
| gnashing_coffer | 1.54 | - | 1.75 | 1 | 1.92 | 1.47 |
| hollow_warden | 1.81 | - | 1.9 | - | 1.88 | 0.49 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.88 | - | 3.46 | 4 | 4 | 4.02 |
| most start rooms awake at once | 1.97 | - | 2 | 2 | 2 | 2 |
| most woken in one tick | 1.88 | - | 2.45 | 3 | 3 | 3 |
| woken in the game | 12.31 | - | 15.13 | 13 | 17.68 | 15.97 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 6.84 | - | 7.2 | 3 | 7.22 | 4.3 |
| hit points gained | 7.23 | - | 14.64 | 10 | 33.16 | 19.54 |
| hit points of potions wasted at full health | 6.67 | - | 8.41 | 2 | 3.1 | 1.37 |
| potions dropped | 5.03 | - | 5.3 | 2 | 5.35 | 2.81 |
| potions drunk | 1.16 | - | 1.92 | 1 | 3.02 | 1.74 |
| potions left on the floor at the end | 3.87 | - | 3.38 | 1 | 2.33 | 1.07 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.16 | - | 6.68 | 2.3 | 8.58 | 4.05 |
| room 1 | 5.73 | - | 5.7 | 5.7 | 6.09 | 6.11 |
| room 2 | 6.58 | - | 6.96 | 7.07 | 7.08 | 7.08 |
| room 3 | 8.34 | - | 7.86 | 8.27 | 10.61 | 10.1 |
| room 4 | 6.37 | - | 7.05 | - | 7.74 | 5.91 |
| room 5 | 10.45 | - | 10.61 | 5.17 | 16.34 | 11.19 |
| room 6 | 10.69 | - | 12.05 | 9.3 | 13.34 | 10.29 |
| room 7 | 7.38 | - | 10.38 | - | 10.25 | 5.69 |
| room 8 | 16.34 | - | 20.41 | 16.63 | 26.39 | 22.46 |
| room 9 | 8.85 | - | 10.01 | 20.1 | 12.44 | 4.95 |
| **the game** |  |  |  |  |  |  |
| hit points left | 33.57 | - | 32.38 | - | 26.85 | - |
| seconds | 86.9 | - | 97.71 | 74.53 | 118.85 | 87.84 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.53 | - | 0.96 | 3 | 1.94 | 3.07 |
| warned blows that landed with no walk order | 0.44 | - | 0.62 | - | 0.86 | 0.78 |
| warnings followed by a walk order | 11.82 | - | 16.4 | 39 | 23.03 | 22.07 |
| warnings given | 13.2 | - | 17.91 | 39 | 25.99 | 24.47 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 11.42 | - | 13.13 | 13 | 20.5 | 19.57 |
| games the fire staff was found | 1 | - | 1 | 1 | 1 | 1 |
| games the instant cast was found | 0.81 | - | 0.9 | - | 0.88 | 0.49 |
| seconds until it was found, over all games | 1.6 | - | 1.6 | 1.6 | 1.6 | 1.6 |
| seconds with the fire staff in hand | 55.36 | - | 59.21 | 57.87 | 71.41 | 56.36 |
| seconds with the sword in hand | 31.53 | - | 38.51 | 16.67 | 47.45 | 31.48 |

## sword_only

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 880 | 120 | 126 | 874 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0 | 0.01 | 0.01 | 0 | - | - |
| standing between swings or throws | 11.38 | 12.44 | 14.21 | 10.68 | - | 7.59 |
| walking | 2.91 | 4.44 | 3.28 | 1.47 | - | 0.64 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 12.64 | 11.48 | 13.88 | 5.61 | - | 2.52 |
| OpenChest | 6.57 | 6.43 | 6.74 | 4.52 | - | 4 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 38.68 | 40.99 | 47.02 | 17.53 | - | 8.3 |
| MoveTo | 99.16 | 74.15 | 135.75 | 32.16 | - | 13.62 |
| OpenChest | 14.1 | 12.08 | 15.83 | 8.07 | - | 6.68 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.13 | - | 0.57 | - | 0.45 |
| cinder_shade | - | 0.57 | - | 0.12 | - | - |
| gnashing_coffer | - | 0.01 | - | 0.61 | - | 0.99 |
| hollow_warden | - | 0.7 | - | 0.15 | - | - |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.46 | - | 1.78 | - | 2.51 |
| cinder_shade | - | 0.64 | - | 0.14 | - | - |
| gnashing_coffer | - | 0.06 | - | 0.77 | - | 1 |
| hollow_warden | - | 0.73 | - | 0.14 | - | - |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.4 | - | 1.45 | - | 1.44 |
| start rooms they came from | - | 0.98 | - | 1.23 | - | 1.33 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.09 | - | 0.43 | - | 0.34 |
| cinder_shade | - | 0.38 | - | 0.08 | - | - |
| gnashing_coffer | - | 0.01 | - | 0.38 | - | 0.66 |
| hollow_warden | - | 0.51 | - | 0.12 | - | - |
| **death: where he stood** |  |  |  |  |  |  |
| room 4 | - | 0.02 | - | 0.01 | - | - |
| room 5 | - | 0.02 | - | 0.78 | - | 1 |
| room 7 | - | 0.01 | - | 0 | - | - |
| room 8 | - | 0.08 | - | 0.05 | - | - |
| room 9 | - | 0.88 | - | 0.16 | - | - |
| **his attacks, a game** |  |  |  |  |  |  |
| sword swings | 49.05 | 46.18 | 63.27 | 25.17 | - | 14.22 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| sword | 175.15 | 165.08 | 232.35 | 92.2 | - | 52.66 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 19.26 | 22.31 | 27.12 | 21.84 | - | 21.98 |
| cinder_shade | 5.84 | 6.63 | 12.68 | 5.83 | - | 3.91 |
| gnashing_coffer | 9.79 | 10.18 | 15.79 | 13.14 | - | 10.11 |
| hollow_warden | 14.07 | 20.1 | 15.42 | 3.74 | - | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 7 | 0.25 | 0.4 | 0.85 | 0.11 | - | - |
| doorways from room 8 | 0 | - | - | - | - | - |
| doorways from room 9 | 0 | - | 0.03 | - | - | - |
| room 2 from room 2 | 2.48 | 2.45 | 3.02 | 3.02 | - | 4.8 |
| room 3 from room 3 | 0.75 | 0.58 | 3.62 | 3.89 | - | 3.91 |
| room 4 from room 4 | 7.32 | 7.29 | 7.33 | 1.54 | - | - |
| room 4 from room 7 | 1.36 | 1.42 | 1.29 | 0.19 | - | - |
| room 4 from room 8 | 0.01 | - | 0.03 | - | - | - |
| room 5 from room 5 | 8.81 | 10.27 | 11.87 | 15.68 | - | 17.18 |
| room 5 from room 6 | 6.45 | 6.6 | 9.99 | 11.96 | - | 10.11 |
| room 7 from room 7 | 3.86 | 3.68 | 5.98 | 1.48 | - | - |
| room 7 from room 8 | 0.17 | 0.31 | 0.36 | 0.14 | - | - |
| room 7 from room 9 | - | - | 0.02 | - | - | - |
| room 8 from room 7 | 0.9 | 1.12 | 2.08 | 0.55 | - | - |
| room 8 from room 8 | 5.63 | 6.01 | 9.4 | 2.45 | - | - |
| room 8 from room 9 | 0.02 | - | 0.22 | 0.01 | - | - |
| room 9 from room 8 | 0.01 | - | 0.02 | 0.01 | - | - |
| room 9 from room 9 | 10.92 | 19.1 | 14.9 | 3.53 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 6.42 | 6.68 | 7.13 | 3.68 | - | 1.64 |
| cinder_shade | 2.76 | 2.16 | 3.24 | 1.29 | - | 1 |
| gnashing_coffer | 1.59 | 1.56 | 1.79 | 0.55 | - | 0.01 |
| hollow_warden | 2 | 1.16 | 2 | 0.23 | - | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 3 | 3.27 | 2.95 | 3.66 | - | 4 |
| most start rooms awake at once | 1.96 | 1.95 | 1.99 | 2 | - | 2 |
| most woken in one tick | 1 | 1 | 1 | 1 | - | 1 |
| woken in the game | 12.76 | 13.35 | 14.17 | 7.82 | - | 6 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.59 | 6.43 | 7.76 | 3.94 | - | 3.01 |
| hit points gained | 36.47 | 23.41 | 53.27 | 8.55 | - | - |
| hit points of potions wasted at full health | 0.33 | 0.19 | 0.25 | 0.01 | - | - |
| potions dropped | 5.59 | 4.48 | 5.77 | 2.73 | - | 2.01 |
| potions drunk | 3.07 | 1.97 | 4.46 | 0.71 | - | - |
| potions left on the floor at the end | 2.52 | 2.51 | 1.31 | 2.02 | - | 2.01 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 4.26 | 3.16 | 5.21 | 1.58 | - | 1.08 |
| room 1 | 3.07 | 3.07 | 3.07 | 3.07 | - | 3.07 |
| room 2 | 4.11 | 4.1 | 4.3 | 4.28 | - | 4.56 |
| room 3 | 8.86 | 8.87 | 9.59 | 9.71 | - | 10 |
| room 4 | 10.23 | 9.35 | 12.08 | 2.25 | - | - |
| room 5 | 14.28 | 11.9 | 18.16 | 6.95 | - | 3.04 |
| room 6 | 5.96 | 5.01 | 9.56 | 5.07 | - | 4.37 |
| room 7 | 9.15 | 7.28 | 9.63 | 1.9 | - | - |
| room 8 | 15.25 | 14.64 | 19.59 | 2.76 | - | - |
| room 9 | 11.51 | 7.07 | 13.36 | 1.18 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 23.52 | 0.2 | 18.25 | - | - | - |
| seconds | 86.68 | 74.46 | 104.55 | 38.76 | - | 26.12 |
| **time out: the last 30 s** |  |  |  |  |  |  |
| different tiles stood on | - | 0.01 | - | - | - | - |
| monsters left alive | - | 0.02 | - | - | - | - |
| **time out: where he stood** |  |  |  |  |  |  |
| room 8 | - | 0.01 | - | - | - | - |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 2.23 | 3.48 | 2.47 | 1.11 | - | 0.29 |
| warned blows that landed with no walk order | 4.36 | 4.54 | 5.75 | 3.66 | - | 2.33 |
| warnings followed by a walk order | 7.81 | 9 | 9.98 | 3.42 | - | 1.61 |
| warnings given | 16.23 | 17.48 | 21.03 | 9.28 | - | 6.28 |
| **weapons** |  |  |  |  |  |  |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 1 | 0.95 | 0.99 | 0.21 | - | - |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the sword in hand | 86.68 | 74.46 | 104.55 | 38.76 | - | 26.12 |

## fireball_only

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 744 | 256 | 144 | 856 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.07 | 0.07 | 0.04 | 0.01 | - | 0.01 |
| standing between swings or throws | 2.41 | 2.1 | 2.99 | 1.89 | - | 1.69 |
| standing ready | 0.19 | 0.15 | 0.13 | 0.02 | - | 0.1 |
| walking | 5.13 | 6.05 | 6.2 | 4.76 | - | 2.89 |
| winding up a fireball | 7.56 | 7.9 | 9.51 | 7.25 | - | 5.61 |
| **commands refused, a game** |  |  |  |  |  |  |
| OpenChest | 6.42 | 4.64 | 6.4 | 4.23 | - | 3.81 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 52.4 | 35.43 | 64.44 | 24.16 | - | 14.18 |
| InstantCast | 2.96 | 1.26 | 5.58 | 0.37 | - | 0 |
| MoveTo | 135.17 | 73.26 | 190.05 | 58.27 | - | 34.97 |
| OpenChest | 21.63 | 17.31 | 25.36 | 16.06 | - | 16.28 |
| SelectWeapon | 1 | 1 | 1 | 1 | - | 1 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.64 | - | 0.67 | - | 0.9 |
| cinder_shade | - | 0.49 | - | 0.21 | - | 0.02 |
| gnashing_coffer | - | 0.25 | - | 0.57 | - | 0.93 |
| hollow_warden | - | 0.23 | - | 0.1 | - | 0.01 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.86 | - | 1.24 | - | 2.38 |
| cinder_shade | - | 0.5 | - | 0.17 | - | 0.03 |
| gnashing_coffer | - | 0.19 | - | 0.32 | - | 0.7 |
| hollow_warden | - | 0.15 | - | 0.08 | - | 0.01 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.6 | - | 1.55 | - | 1.87 |
| start rooms they came from | - | 1.3 | - | 1.36 | - | 1.69 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.48 | - | 0.55 | - | 0.72 |
| cinder_shade | - | 0.29 | - | 0.11 | - | 0.03 |
| gnashing_coffer | - | 0.12 | - | 0.27 | - | 0.25 |
| hollow_warden | - | 0.1 | - | 0.07 | - | 0.01 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | 0.03 | - | 0.03 | - | 0.04 |
| room 1 | - | - | - | - | - | 0.03 |
| room 2 | - | - | - | - | - | 0 |
| room 3 | - | 0 | - | - | - | 0.03 |
| room 4 | - | 0.05 | - | 0.11 | - | 0.07 |
| room 5 | - | 0.02 | - | 0.38 | - | 0.79 |
| room 6 | - | 0 | - | 0 | - | 0.04 |
| room 7 | - | 0.22 | - | 0.12 | - | 0 |
| room 8 | - | 0.37 | - | 0.3 | - | 0 |
| room 9 | - | 0.3 | - | 0.05 | - | - |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 0.03 | 0.05 | 0.05 | 0.02 | - | - |
| fireballs that hurt nothing | 24.45 | 16.67 | 31.83 | 9.93 | - | 5.76 |
| fireballs wound up | 52.4 | 35.43 | 64.44 | 24.16 | - | 14.18 |
| instant casts | 2.96 | 1.26 | 5.58 | 0.37 | - | 0 |
| wind-ups cancelled by walking | 3.25 | 2.97 | 3.75 | 1.97 | - | 1.24 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 172.82 | 109.73 | 233.5 | 96.89 | - | 60.79 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 28.29 | 29.67 | 42.61 | 32.05 | - | 30.4 |
| cinder_shade | 6.1 | 6.42 | 8.38 | 4.7 | - | 3.79 |
| gnashing_coffer | 6.61 | 6.75 | 10.28 | 8.54 | - | 10.08 |
| hollow_warden | 1.24 | 2.09 | 0.94 | 0.84 | - | 0.02 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 3 | 0.05 | 0.06 | - | - | - | 0.17 |
| doorways from room 4 | - | 0.02 | 0.06 | 0.02 | - | - |
| doorways from room 5 | 0.15 | 0.22 | 0.04 | 0.08 | - | 0.04 |
| doorways from room 6 | 0.05 | 0.04 | 0.86 | 0.71 | - | 0.17 |
| doorways from room 7 | 0.16 | 0.18 | 0.12 | 0.16 | - | - |
| doorways from room 8 | 0.2 | 0.49 | 0.13 | 0.07 | - | - |
| doorways from room 9 | 0.06 | 0.09 | 0.18 | 0.06 | - | - |
| room 1 from room 2 | 7.21 | 7.48 | 8.88 | 10.02 | - | 17.36 |
| room 1 from room 6 | - | - | 0.04 | - | - | - |
| room 2 from room 6 | - | - | - | 0.01 | - | 0.02 |
| room 2 from room 7 | 0.02 | - | - | - | - | - |
| room 3 from room 3 | 1.64 | 1.93 | 1.68 | 2.46 | - | 3.5 |
| room 3 from room 5 | - | 0.03 | - | - | - | - |
| room 3 from room 6 | - | - | 0.03 | 0.01 | - | 0.12 |
| room 3 from room 7 | 0.02 | - | 0.16 | - | - | - |
| room 4 from room 4 | 0.86 | 0.99 | 0.82 | 0.67 | - | 0.02 |
| room 4 from room 5 | 0.5 | 0.85 | 0.15 | 0.16 | - | 0.1 |
| room 4 from room 6 | 0.17 | 0.27 | 0.19 | 0.28 | - | 0.14 |
| room 4 from room 7 | 1.74 | 0.61 | 2.79 | 0.28 | - | 0 |
| room 4 from room 8 | 0.09 | 0.01 | 0.49 | 0.34 | - | - |
| room 4 from room 9 | - | 0.01 | - | - | - | - |
| room 5 from room 5 | 6.38 | 6.81 | 11.89 | 12.92 | - | 12.82 |
| room 5 from room 6 | 1.48 | 1.42 | 2.1 | 1.66 | - | 3.59 |
| room 5 from room 7 | 0.16 | 0.07 | 0.19 | 0.02 | - | - |
| room 5 from room 8 | 0.44 | 0.31 | 2.54 | 0.7 | - | 0 |
| room 5 from room 9 | 0.01 | 0.02 | - | - | - | - |
| room 6 from room 3 | 0.05 | 0.04 | - | 0.01 | - | 0.11 |
| room 6 from room 5 | 0.17 | 0.32 | 0.03 | 0.12 | - | - |
| room 6 from room 6 | 0.35 | 0.65 | 3.25 | 4.03 | - | 6.05 |
| room 6 from room 7 | 0.1 | 0.01 | - | - | - | - |
| room 6 from room 8 | 0.03 | 0.03 | 0.09 | 0.05 | - | - |
| room 6 from room 9 | 0.01 | - | 0.02 | - | - | - |
| room 7 from room 4 | 0.01 | 0.04 | 0.06 | - | - | - |
| room 7 from room 5 | - | 0.03 | - | 0 | - | - |
| room 7 from room 6 | 0.01 | - | - | 0.01 | - | - |
| room 7 from room 7 | 3.92 | 4.88 | 5.71 | 2.06 | - | 0.01 |
| room 7 from room 8 | 1.09 | 1.45 | 1.06 | 0.17 | - | - |
| room 7 from room 9 | 0.02 | - | 0.09 | 0 | - | - |
| room 8 from room 4 | 0.02 | 0.02 | - | - | - | - |
| room 8 from room 5 | 0.37 | 0.91 | 0.03 | 0.5 | - | - |
| room 8 from room 6 | 0.06 | 0.11 | - | 0.03 | - | - |
| room 8 from room 7 | 2.38 | 2 | 2.85 | 1.69 | - | - |
| room 8 from room 8 | 6.52 | 8 | 8.76 | 5.93 | - | 0.07 |
| room 8 from room 9 | 1.07 | 0.25 | 2.02 | 0.11 | - | - |
| room 9 from room 6 | 0.01 | 0.04 | - | - | - | - |
| room 9 from room 7 | 0.02 | 0.2 | 0.03 | 0.02 | - | - |
| room 9 from room 8 | 0.43 | 1.18 | 0.19 | 0.21 | - | - |
| room 9 from room 9 | 4.21 | 2.87 | 4.67 | 0.59 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 6.31 | 4.98 | 7.65 | 4.32 | - | 1.84 |
| cinder_shade | 2.75 | 1.45 | 3.33 | 1.31 | - | 0.95 |
| gnashing_coffer | 1.54 | 1.16 | 1.5 | 0.57 | - | 0.01 |
| hollow_warden | 1.99 | 0.52 | 1.99 | 0.14 | - | 0 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 3.31 | 3.75 | 3.99 | 4.21 | - | 4.39 |
| most start rooms awake at once | 2.16 | 2.28 | 2.15 | 2.22 | - | 2 |
| most woken in one tick | 1.61 | 1.6 | 1.24 | 1.46 | - | 1.33 |
| woken in the game | 12.58 | 10.45 | 14.47 | 8.72 | - | 6.47 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.49 | 4.59 | 7.44 | 3.67 | - | 2.88 |
| hit points gained | 30.92 | 8.93 | 47.05 | 10.13 | - | 8.29 |
| hit points of potions wasted at full health | 1.48 | 0.49 | 0.28 | 0.04 | - | 0.01 |
| potions dropped | 5.51 | 3.36 | 5.45 | 2.61 | - | 1.88 |
| potions drunk | 2.7 | 0.79 | 3.94 | 0.85 | - | 0.69 |
| potions left on the floor at the end | 2.81 | 2.57 | 1.51 | 1.76 | - | 1.19 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.99 | 3.59 | 7.78 | 2.39 | - | 1.34 |
| room 1 | 16.73 | 16.87 | 14.34 | 14.73 | - | 15.92 |
| room 2 | 3.26 | 3.24 | 3.31 | 3.28 | - | 3.08 |
| room 3 | 6.91 | 6.8 | 8.08 | 6.89 | - | 6.98 |
| room 4 | 18.36 | 7.45 | 20.58 | 2.8 | - | 0.21 |
| room 5 | 18.74 | 13 | 33 | 11.42 | - | 2.9 |
| room 6 | 8.81 | 6.79 | 14.53 | 7.24 | - | 5.51 |
| room 7 | 11.37 | 4.44 | 14.68 | 1.28 | - | 0.01 |
| room 8 | 23.53 | 10.68 | 27.7 | 6.21 | - | 0.03 |
| room 9 | 14.77 | 3.85 | 17.27 | 0.58 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 24.69 | - | 20.83 | - | - | - |
| seconds | 129.47 | 76.71 | 161.26 | 56.81 | - | 35.98 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 1.07 | 1.73 | 0.9 | 0.68 | - | 0.39 |
| warned blows that landed with no walk order | 2.8 | 2.52 | 3.42 | 2.47 | - | 2.04 |
| warnings followed by a walk order | 14.77 | 13.36 | 17.62 | 7.45 | - | 2.68 |
| warnings given | 20.25 | 17.89 | 24.72 | 11.76 | - | 6.41 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 1 | 1 | 1 | 1 | - | 1 |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 0.98 | 0.23 | 0.99 | 0.06 | - | 0 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the fire staff in hand | 126.51 | 73.74 | 158.3 | 53.84 | - | 33.01 |
| seconds with the sword in hand | 2.97 | 2.97 | 2.97 | 2.97 | - | 2.97 |
