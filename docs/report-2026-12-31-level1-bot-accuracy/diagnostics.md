# Balance check diagnostics

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=9ab5fe418f4bc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: c4b865c601a1a3bbb018de4eb5765a695b281a2c
- Took: 943.8 s, up to 4 games at once

Each figure is an average over the games of its column: the games won, or those lost (died or timed out). So under a "death" heading a place or a killer reads as the share of the lost games. "-": nothing of the kind happened, or no game is in the column.

## beginner

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 458 | 542 | 17 | 983 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.04 | 0.06 | 0.04 | 0.05 | - | 0.04 |
| standing between swings or throws | 4.98 | 6.51 | 5.88 | 5.77 | - | 5.39 |
| standing ready | 0.29 | 0.28 | 0.18 | 0.26 | - | 0.35 |
| walking | 0.57 | 1.26 | 1 | 1.13 | - | 0.45 |
| winding up a fireball | 1.1 | 1.67 | 1.06 | 1.68 | - | 1.21 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 8.14 | 7.06 | 10.29 | 6.83 | - | 4.01 |
| OpenChest | 5.21 | 1.02 | 6.06 | 1 | - | 1 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 28.17 | 25.2 | 35.29 | 22.13 | - | 14.07 |
| InstantCast | 3.95 | - | 4.47 | - | - | - |
| MoveTo | 91.93 | 30.72 | 105.53 | 22.35 | - | 13.89 |
| OpenChest | 8.53 | 1.04 | 10.71 | 1.01 | - | 1 |
| SelectWeapon | 5.02 | 4.1 | 6.18 | 3.54 | - | 2.38 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.24 | - | 0.44 | - | 1.02 |
| cinder_shade | - | 0.11 | - | 0.23 | - | 0.15 |
| gnashing_coffer | - | 0.02 | - | 0.01 | - | 0.01 |
| hollow_warden | - | 0.71 | - | 0.45 | - | 0 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.42 | - | 0.65 | - | 1.65 |
| cinder_shade | - | 0.16 | - | 0.37 | - | 0.2 |
| gnashing_coffer | - | 0.03 | - | 0.01 | - | 0 |
| hollow_warden | - | 0.7 | - | 0.39 | - | 0 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.07 | - | 1.13 | - | 1.18 |
| start rooms they came from | - | 0.99 | - | 0.98 | - | 0.99 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.23 | - | 0.38 | - | 0.85 |
| cinder_shade | - | 0.1 | - | 0.23 | - | 0.15 |
| gnashing_coffer | - | 0.02 | - | 0.01 | - | 0 |
| hollow_warden | - | 0.65 | - | 0.38 | - | 0 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | 0.09 | - | 0.09 | - | 0.06 |
| room 3 | - | - | - | - | - | 0.01 |
| room 4 | - | 0.17 | - | 0.08 | - | 0 |
| room 5 | - | 0.01 | - | 0.01 | - | 0.45 |
| room 6 | - | - | - | 0.01 | - | 0.03 |
| room 7 | - | 0.09 | - | 0.1 | - | 0.06 |
| room 8 | - | 0.1 | - | 0.29 | - | 0.4 |
| room 9 | - | 0.54 | - | 0.43 | - | 0.01 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 2.84 | 3.12 | 2.47 | 2.51 | - | 1.51 |
| fireballs that hurt nothing | 6.68 | 6.51 | 6.53 | 5.29 | - | 3.35 |
| fireballs wound up | 20.79 | 17.49 | 25.35 | 15.88 | - | 9.95 |
| instant casts | 3.95 | - | 4.47 | - | - | - |
| sword swings | 17.05 | 15.51 | 21.71 | 13.36 | - | 10.01 |
| wind-ups cancelled by walking | 0.24 | 0.42 | 0.29 | 0.31 | - | 0.18 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 102.73 | 61.85 | 154.82 | 72.75 | - | 55.91 |
| sword | 59.97 | 53.78 | 76.47 | 47.61 | - | 35.96 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 8 | 12.75 | 10.12 | 15.9 | - | 20.55 |
| cinder_shade | 6.58 | 9.4 | 9.18 | 11.03 | - | 9.43 |
| gnashing_coffer | 1.33 | 0.16 | 5.88 | 0.09 | - | 0.02 |
| hollow_warden | 7.59 | 7.73 | 7.47 | 3.03 | - | 0 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.65 | 0.6 | 0.53 | 0.29 | - | - |
| doorways from room 5 | 0.14 | 0.17 | 0.12 | 0.28 | - | 0.66 |
| doorways from room 7 | 0.43 | 0.7 | 0.18 | 0.49 | - | 0.1 |
| doorways from room 8 | 0.17 | 0.18 | 0.94 | 1.32 | - | 0.23 |
| doorways from room 9 | 0.22 | 0.13 | 1.47 | 0.27 | - | 0.01 |
| room 1 from room 2 | 0.25 | 0.4 | 0.29 | 0.67 | - | 3.87 |
| room 3 from room 3 | 3.48 | 3.61 | 5.29 | 4.93 | - | 8.2 |
| room 4 from room 4 | 2.07 | 2.19 | 1.88 | 0.56 | - | 0 |
| room 4 from room 7 | - | 0.01 | - | - | - | - |
| room 5 from room 4 | 0.02 | 0.03 | - | 0 | - | - |
| room 5 from room 5 | 1.79 | 4.26 | 0.88 | 6.1 | - | 10.44 |
| room 5 from room 6 | - | - | 0.29 | - | - | - |
| room 5 from room 8 | - | 0.02 | - | - | - | 0 |
| room 6 from room 5 | 0.04 | 0.15 | 0.12 | 0.17 | - | 1.21 |
| room 6 from room 6 | 0.28 | - | 0.53 | - | - | - |
| room 7 from room 4 | 0.27 | 0.17 | 1.65 | 0.27 | - | - |
| room 7 from room 7 | 2.61 | 1.49 | 8.59 | 1.28 | - | 0.18 |
| room 7 from room 8 | 0.04 | 0.05 | - | 0.03 | - | 0.03 |
| room 8 from room 7 | 0.18 | 0.27 | - | 0.18 | - | 0.05 |
| room 8 from room 8 | 4.23 | 7.46 | 5.29 | 8.04 | - | 4.97 |
| room 8 from room 9 | 0.71 | 1.04 | 0.24 | 0.94 | - | 0.04 |
| room 9 from room 9 | 5.93 | 7.14 | 4.35 | 4.23 | - | 0.01 |
| **kills** |  |  |  |  |  |  |
| banshee | 6 | 6.13 | 7.29 | 6.31 | - | 4.18 |
| cinder_shade | 2.56 | 2.71 | 3.24 | 2.46 | - | 1.34 |
| gnashing_coffer | 1.19 | 0.01 | 1.65 | 0.01 | - | 0 |
| hollow_warden | 2 | 0.52 | 2 | 0.15 | - | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.04 | 2.38 | 2.24 | 2.62 | - | 2.98 |
| most start rooms awake at once | 1.01 | 1.03 | 1 | 1.03 | - | 1.08 |
| most woken in one tick | 1.63 | 1.47 | 2.18 | 1.88 | - | 2.11 |
| woken in the game | 11.75 | 10.6 | 14.18 | 10.27 | - | 7.15 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 6.22 | 1.01 | 7.18 | 1.01 | - | 1 |
| hit points gained | 17.9 | 0.04 | 29.24 | 0.06 | - | - |
| hit points of potions wasted at full health | 3.62 | - | 4.88 | - | - | - |
| potions dropped | 4.46 | 0.01 | 5.29 | 0.01 | - | 0 |
| potions drunk | 2.15 | 0 | 3.41 | 0.01 | - | - |
| potions left on the floor at the end | 2.31 | 0.01 | 1.88 | - | - | 0 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.84 | 4.41 | 8.21 | 3.68 | - | 1.51 |
| room 1 | 8.14 | 8.26 | 7.58 | 8.18 | - | 9.18 |
| room 2 | 3.31 | 3.3 | 3.31 | 3.3 | - | 3.27 |
| room 3 | 6.7 | 7.02 | 6.78 | 6.83 | - | 7.63 |
| room 4 | 6.29 | 1.52 | 5.37 | 0.26 | - | 0 |
| room 5 | 10.72 | 5.85 | 11.48 | 6.54 | - | 4.08 |
| room 6 | 12.91 | 4.35 | 15.8 | 5.04 | - | 5.68 |
| room 7 | 14.76 | 4.46 | 21.52 | 2.81 | - | 0.1 |
| room 8 | 15.56 | 13.06 | 15.48 | 10.52 | - | 3.39 |
| room 9 | 10.76 | 4.8 | 13.19 | 2.64 | - | 0.01 |
| **the game** |  |  |  |  |  |  |
| hit points left | 24.4 | - | 26.59 | - | - | - |
| seconds | 95.98 | 57.03 | 108.73 | 49.8 | - | 34.84 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.23 | 0.43 | 0.41 | 0.36 | - | 0.25 |
| warned blows that landed with no walk order | 3.51 | 4.16 | 4.12 | 3.06 | - | 1.71 |
| warnings followed by a walk order | 2.72 | 2.02 | 4.59 | 1.87 | - | 1.08 |
| warnings given | 9.59 | 8.44 | 13.35 | 7.07 | - | 3.66 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 5.02 | 4.1 | 6.18 | 3.54 | - | 2.38 |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 0.76 | - | 0.88 | - | - | - |
| seconds until it was found, over all games | 2.1 | 2.1 | 2.1 | 2.1 | - | 2.1 |
| seconds with the fire staff in hand | 61.65 | 35.38 | 67.82 | 32.94 | - | 21.98 |
| seconds with the sword in hand | 34.33 | 21.65 | 40.91 | 16.86 | - | 12.85 |

## regular

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 991 | 9 | 871 | 129 | 198 | 802 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.03 | 0.09 | 0.05 | 0.05 | 0.08 | 0.06 |
| standing between swings or throws | 3.43 | 5.11 | 5.12 | 5.63 | 8.99 | 8.16 |
| standing ready | 0.04 | - | 0.04 | 0.02 | 0.07 | 0.03 |
| walking | 0.76 | 5.33 | 1.83 | 4.21 | 2.08 | 1.46 |
| winding up a fireball | 0.44 | 0.33 | 0.51 | 0.45 | 0.69 | 0.74 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 2.88 | 3.78 | 3.5 | 3.41 | 5.21 | 5.34 |
| OpenChest | 6.59 | 6.56 | 6.8 | 6.57 | 6.96 | 5.02 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 30.64 | 30.89 | 35.72 | 33.66 | 47.68 | 35.47 |
| InstantCast | 8.75 | 8.44 | 13.49 | 9.88 | 19.16 | 2.55 |
| MoveTo | 78.32 | 72.89 | 99.24 | 84.16 | 140.53 | 68.73 |
| OpenChest | 23.68 | 19.22 | 25.01 | 23.51 | 24.58 | 22.78 |
| SelectWeapon | 7.31 | 10.89 | 9.4 | 10.32 | 12.77 | 12.9 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | 0.12 | - | 0.19 |
| cinder_shade | - | 0.89 | - | 0.71 | - | 0.28 |
| gnashing_coffer | - | - | - | 0.02 | - | 0.47 |
| hollow_warden | - | 0.67 | - | 0.77 | - | 0.27 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.22 | - | 0.28 | - | 0.39 |
| cinder_shade | - | 1 | - | 0.78 | - | 0.25 |
| gnashing_coffer | - | - | - | 0.02 | - | 0.5 |
| hollow_warden | - | 0.56 | - | 0.57 | - | 0.22 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.56 | - | 1.61 | - | 1.22 |
| start rooms they came from | - | 1.22 | - | 1.25 | - | 1.07 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | 0.09 | - | 0.15 |
| cinder_shade | - | 0.67 | - | 0.47 | - | 0.17 |
| gnashing_coffer | - | - | - | 0.02 | - | 0.47 |
| hollow_warden | - | 0.33 | - | 0.42 | - | 0.22 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | 0.01 | - | 0.03 |
| room 4 | - | - | - | 0.02 | - | 0.16 |
| room 5 | - | - | - | - | - | 0 |
| room 6 | - | - | - | 0.01 | - | 0.03 |
| room 7 | - | - | - | 0.02 | - | 0.43 |
| room 8 | - | 0.11 | - | 0.06 | - | 0.19 |
| room 9 | - | 0.89 | - | 0.89 | - | 0.15 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 2.46 | 3 | 2.63 | 2.84 | 3.24 | 1.82 |
| fireballs that hurt nothing | 4.61 | 4.78 | 4.81 | 4.79 | 5.59 | 3.93 |
| fireballs wound up | 25.46 | 24.22 | 27.52 | 24.85 | 34.99 | 24.5 |
| instant casts | 8.75 | 8.44 | 13.49 | 9.88 | 19.16 | 2.55 |
| sword swings | 7.66 | 9.56 | 12.64 | 13.05 | 18.65 | 17.08 |
| wind-ups cancelled by walking | 2.66 | 4 | 2.71 | 3.11 | 3.97 | 2.48 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 148.99 | 135.22 | 201.74 | 168.03 | 280.93 | 158.17 |
| sword | 27.17 | 33.33 | 45.97 | 47.58 | 69.06 | 62.05 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 1.24 | 5.22 | 4.78 | 7.4 | 16.27 | 14.85 |
| cinder_shade | 6.95 | 17.33 | 11.49 | 16.33 | 19.96 | 11.85 |
| gnashing_coffer | 6.41 | 6.33 | 11.99 | 11.18 | 22.37 | 19.06 |
| hollow_warden | 1.5 | 10.33 | 5.18 | 10.63 | 2.54 | 11.04 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 2 | 0.05 | - | - | - | - | - |
| doorways from room 3 | 0.18 | 0.44 | 0.2 | 0.16 | 0.79 | 0.82 |
| doorways from room 5 | 0.08 | - | 0.11 | 0.25 | 2.08 | 2.96 |
| doorways from room 7 | - | - | 0.04 | - | 0.16 | 0.18 |
| doorways from room 8 | 0.12 | 0.33 | 0.32 | 0.34 | 0.77 | 2.66 |
| doorways from room 9 | 0.11 | 0.67 | 0.19 | 0.59 | 0.35 | 0.18 |
| room 1 from room 2 | - | - | 0.45 | 0.48 | 1.63 | 2.02 |
| room 3 from room 3 | 1.94 | 2.22 | 2.61 | 2.44 | 2.98 | 3.57 |
| room 4 from room 4 | 1.29 | 3.33 | 4.78 | 4.61 | 2.32 | 10.57 |
| room 4 from room 8 | - | - | - | - | 0.06 | 0.01 |
| room 5 from room 5 | 0.05 | - | 0.07 | 0.02 | 1.18 | 1.13 |
| room 5 from room 8 | - | - | 0 | - | 0.19 | 0.09 |
| room 5 from room 9 | - | - | 0.02 | - | 0.05 | - |
| room 6 from room 3 | 0.09 | - | 0.22 | 0.53 | 0.89 | 0.75 |
| room 6 from room 6 | 3.96 | 4.22 | 6.99 | 7.07 | 12.44 | 12.8 |
| room 6 from room 8 | - | - | 0.01 | 0.09 | 0.03 | 0.03 |
| room 6 from room 9 | - | - | - | - | 0.05 | - |
| room 7 from room 7 | 2.45 | 2.11 | 5.1 | 4.17 | 10.13 | 6.42 |
| room 7 from room 8 | 1.51 | 1.33 | 1.73 | 1.84 | 4.83 | 1 |
| room 7 from room 9 | 0.01 | - | 0.02 | - | - | - |
| room 8 from room 7 | - | - | 0.21 | 0.23 | 0.84 | 2.32 |
| room 8 from room 8 | 2.06 | 3.78 | 5.91 | 4.02 | 11.22 | 6.59 |
| room 8 from room 9 | 1.1 | 1.33 | 2.14 | 0.72 | 4.52 | 0.29 |
| room 9 from room 8 | 0.38 | 3.78 | 0.37 | 2.31 | 0.21 | 0.3 |
| room 9 from room 9 | 0.73 | 15.67 | 1.92 | 15.66 | 3.43 | 2.09 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.48 | 7.11 | 8.26 | 7.98 | 10 | 7.08 |
| cinder_shade | 2.79 | 2.44 | 3.39 | 2.16 | 3.99 | 1.93 |
| gnashing_coffer | 1.59 | 1.56 | 1.8 | 1.65 | 2 | 1.21 |
| hollow_warden | 2 | 1.22 | 2 | 1.13 | 2 | 0.81 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.14 | 3.56 | 2.59 | 3.34 | 3.04 | 3.06 |
| most start rooms awake at once | 1.38 | 1.89 | 1.59 | 1.8 | 1.72 | 1.31 |
| most woken in one tick | 1.88 | 2 | 2.46 | 2.35 | 3 | 2.94 |
| woken in the game | 12.87 | 14.22 | 15.44 | 15.28 | 18 | 12.65 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.59 | 6.56 | 7.8 | 6.56 | 7.99 | 4.6 |
| hit points gained | 8.71 | 9.22 | 23.47 | 15.53 | 45.85 | 26.8 |
| hit points of potions wasted at full health | 5.04 | 4.11 | 2.67 | 2.22 | 0.91 | 0.23 |
| potions dropped | 5.59 | 4.56 | 5.8 | 4.6 | 5.99 | 3.36 |
| potions drunk | 1.38 | 1.33 | 2.61 | 1.78 | 4.68 | 2.7 |
| potions left on the floor at the end | 4.21 | 3.22 | 3.18 | 2.82 | 1.32 | 0.66 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 7.25 | 6.78 | 8.04 | 6.92 | 9.43 | 6.85 |
| room 1 | 6.44 | 6.23 | 6.42 | 6.44 | 6.74 | 6.83 |
| room 2 | 3.44 | 3.43 | 3.43 | 3.43 | 3.43 | 3.43 |
| room 3 | 7.07 | 6.04 | 7.08 | 6.91 | 5.95 | 6.59 |
| room 4 | 13.11 | 13.24 | 14.29 | 14.15 | 16.4 | 10.02 |
| room 5 | 5.75 | 5.95 | 8.39 | 7.08 | 14.13 | 11.89 |
| room 6 | 7.57 | 7.65 | 9.36 | 8.78 | 16.55 | 14.61 |
| room 7 | 10.59 | 9.87 | 13.19 | 11.6 | 21.17 | 5.94 |
| room 8 | 15.09 | 12.17 | 22.94 | 12.48 | 25.6 | 9.79 |
| room 9 | 10.8 | 10.39 | 12.76 | 10.27 | 18.48 | 1.22 |
| **the game** |  |  |  |  |  |  |
| hit points left | 22.62 | - | 20.04 | - | 14.72 | - |
| seconds | 87.1 | 81.75 | 105.9 | 88.06 | 137.88 | 77.17 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.41 | 4.11 | 0.87 | 3.09 | 0.78 | 1.06 |
| warned blows that landed with no walk order | 3.75 | 4.56 | 5.04 | 4.76 | 6.91 | 5.56 |
| warnings followed by a walk order | 5.31 | 15.22 | 7.12 | 13.71 | 11.12 | 6.66 |
| warnings given | 10.05 | 20.78 | 14 | 20.13 | 20.08 | 13.23 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 7.31 | 10.89 | 9.4 | 10.32 | 12.77 | 12.9 |
| games the fire staff was found | 1 | 1 | 1 | 1 | 1 | 1 |
| games the instant cast was found | 1 | 1 | 1 | 0.96 | 1 | 0.24 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 |
| seconds with the fire staff in hand | 70.34 | 63.17 | 84.78 | 67.47 | 107.52 | 46.52 |
| seconds with the sword in hand | 16.76 | 18.58 | 21.12 | 20.59 | 30.36 | 30.65 |

## expert

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 1000 | 0 | 999 | 1 | 831 | 169 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.03 | - | 0.02 | - | 0.04 | 0.04 |
| standing between swings or throws | 2.23 | - | 3.14 | 3 | 5.31 | 6 |
| standing ready | 0.01 | - | 0.01 | - | 0.01 | 0.01 |
| walking | 0.14 | - | 0.21 | 6 | 1.56 | 2.13 |
| winding up a fireball | 0.11 | - | 0.13 | 2 | 0.34 | 0.65 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 5.67 | - | 7.16 | 5 | 8.15 | 6.26 |
| OpenChest | 5.07 | - | 5.19 | 1 | 4.29 | 1.18 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 37.85 | - | 49.98 | 35 | 58.47 | 36.57 |
| InstantCast | 2 | - | 3.45 | - | 4.29 | - |
| MoveTo | 104.17 | - | 117.62 | 59 | 117.61 | 46.33 |
| OpenChest | 48.51 | - | 45.46 | 26 | 36.92 | 25.83 |
| SelectWeapon | 8.88 | - | 10.83 | 9 | 17.1 | 12.74 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | 1 | - | 0.63 |
| cinder_shade | - | - | - | - | - | 0.44 |
| gnashing_coffer | - | - | - | 1 | - | 0.18 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | - | - | 1 | - | 0.76 |
| cinder_shade | - | - | - | - | - | 0.37 |
| gnashing_coffer | - | - | - | 1 | - | 0.12 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | - | - | 2 | - | 1.25 |
| start rooms they came from | - | - | - | 1 | - | 0.94 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | - | - | 0.59 |
| cinder_shade | - | - | - | - | - | 0.3 |
| gnashing_coffer | - | - | - | 1 | - | 0.11 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | - | - | 0.05 |
| room 3 | - | - | - | - | - | 0.01 |
| room 7 | - | - | - | 1 | - | 0.28 |
| room 8 | - | - | - | - | - | 0.66 |
| room 9 | - | - | - | - | - | 0.01 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 0.87 | - | 0.95 | - | 1.72 | 0.76 |
| fireballs that hurt nothing | 0.87 | - | 0.95 | - | 1.72 | 0.76 |
| fireballs wound up | 26.35 | - | 29.72 | 24 | 33.74 | 20.61 |
| instant casts | 2 | - | 3.45 | - | 4.29 | - |
| sword swings | 10.8 | - | 17.46 | 12 | 27.08 | 19.01 |
| wind-ups cancelled by walking | 4.31 | - | 4.14 | 12 | 4.44 | 3.09 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 140.19 | - | 187.96 | 91 | 223.79 | 124.37 |
| sword | 34.8 | - | 59.99 | 47 | 97.28 | 68.04 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 5.14 | - | 8.77 | 19 | 25.79 | 28.15 |
| cinder_shade | 0.97 | - | 1.59 | 8 | 2.93 | 6.62 |
| gnashing_coffer | 0.35 | - | 0.49 | 13 | 0.52 | 1.85 |
| hollow_warden | 0.14 | - | 0.47 | - | 0.63 | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.09 | - | 0.41 | - | 0.31 | - |
| doorways from room 5 | 0.73 | - | 1.75 | - | 0.21 | 0.59 |
| doorways from room 7 | 0 | - | - | - | - | 0.14 |
| doorways from room 8 | 0.37 | - | 0.01 | 4 | 0.03 | 0.39 |
| doorways from room 9 | 0.01 | - | - | - | 0 | - |
| room 1 from room 2 | - | - | - | - | 1.45 | 2.12 |
| room 3 from room 3 | 0.34 | - | 0.37 | 4 | 0.44 | 1.18 |
| room 3 from room 5 | 1.3 | - | 3.39 | 6 | 8.97 | 10.57 |
| room 4 from room 4 | 0.01 | - | 0.06 | - | 0.13 | - |
| room 4 from room 9 | 0.05 | - | 0.33 | - | - | - |
| room 5 from room 5 | - | - | - | - | 1.57 | 1.57 |
| room 5 from room 8 | 0.01 | - | - | - | 0.16 | - |
| room 5 from room 9 | 0.02 | - | - | - | 0.19 | 0.43 |
| room 6 from room 5 | 0.91 | - | 0.32 | - | 0.11 | 0.27 |
| room 6 from room 6 | 0.24 | - | 0.29 | - | 0.38 | 1.24 |
| room 6 from room 8 | 0.01 | - | - | - | 0.09 | - |
| room 6 from room 9 | - | - | - | - | 0.04 | - |
| room 7 from room 7 | 0.11 | - | 0.26 | 26 | 1.01 | 1.43 |
| room 7 from room 8 | 0.04 | - | 0.02 | - | 0.02 | 0.09 |
| room 7 from room 9 | 0.02 | - | 0.01 | - | - | - |
| room 8 from room 7 | - | - | 0.03 | - | 0.57 | 1.57 |
| room 8 from room 8 | 2.15 | - | 4.01 | - | 11.66 | 15 |
| room 8 from room 9 | 0.03 | - | 0.01 | - | - | - |
| room 9 from room 8 | 0.02 | - | - | - | 0 | - |
| room 9 from room 9 | 0.15 | - | 0.06 | - | 2.52 | 0.01 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.46 | - | 8.28 | 5 | 9.52 | 7.13 |
| cinder_shade | 2.8 | - | 3.41 | 2 | 4 | 2.86 |
| gnashing_coffer | 1.57 | - | 1.78 | 1 | 1.7 | 1.12 |
| hollow_warden | 1.97 | - | 2 | - | 1.69 | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.88 | - | 3.45 | 4 | 4 | 4.01 |
| most start rooms awake at once | 1.97 | - | 2 | 2 | 2 | 2 |
| most woken in one tick | 1.88 | - | 2.45 | 2 | 3 | 3 |
| woken in the game | 12.8 | - | 15.47 | 12 | 16.9 | 12.96 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.47 | - | 7.76 | 2 | 6.73 | 2.12 |
| hit points gained | 5.82 | - | 10.99 | 10 | 25.17 | 6.61 |
| hit points of potions wasted at full health | 7.41 | - | 8.13 | - | 2.56 | 0.02 |
| potions dropped | 5.5 | - | 5.76 | 1 | 5.04 | 1.12 |
| potions drunk | 1.32 | - | 1.91 | 1 | 2.77 | 0.66 |
| potions left on the floor at the end | 4.18 | - | 3.85 | - | 2.27 | 0.46 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 7.58 | - | 9.58 | 1.67 | 9.16 | 2.33 |
| room 1 | 5.73 | - | 5.7 | 5.7 | 6.07 | 6.24 |
| room 2 | 6.58 | - | 6.96 | 6.93 | 7.08 | 7.08 |
| room 3 | 8.34 | - | 7.86 | 8.1 | 10.67 | 9.83 |
| room 4 | 7.03 | - | 6.15 | - | 6.2 | - |
| room 5 | 12.41 | - | 14.5 | 6.53 | 18.31 | 8.64 |
| room 6 | 11.74 | - | 12.68 | 6.43 | 16.34 | 7.53 |
| room 7 | 10.16 | - | 12.77 | 11.5 | 9.74 | 1.52 |
| room 8 | 16.92 | - | 24.08 | 7.77 | 26.21 | 12.98 |
| room 9 | 8.91 | - | 8.46 | - | 10.42 | 0.02 |
| **the game** |  |  |  |  |  |  |
| hit points left | 29.22 | - | 29.66 | - | 25.3 | - |
| seconds | 95.4 | - | 108.75 | 54.63 | 120.19 | 56.17 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.07 | - | 0.12 | 2 | 0.26 | 0.74 |
| warned blows that landed with no walk order | 0.36 | - | 0.43 | 3 | 0.46 | 0.96 |
| warnings followed by a walk order | 7.76 | - | 9.42 | 18 | 15.72 | 11.92 |
| warnings given | 8.55 | - | 10.98 | 22 | 17.21 | 13.6 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 8.88 | - | 10.83 | 9 | 17.1 | 12.74 |
| games the fire staff was found | 1 | - | 1 | 1 | 1 | 1 |
| games the instant cast was found | 0.97 | - | 1 | - | 0.69 | - |
| seconds until it was found, over all games | 1.6 | - | 1.6 | 1.6 | 1.6 | 1.6 |
| seconds with the fire staff in hand | 66.91 | - | 76.91 | 40.5 | 83.54 | 37.64 |
| seconds with the sword in hand | 28.49 | - | 31.85 | 14.13 | 36.65 | 18.53 |

## sword_only

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 803 | 197 | 201 | 799 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0 | 0 | 0 | 0 | - | 0.01 |
| standing between swings or throws | 9.92 | 10.68 | 13.06 | 12.94 | - | 8.99 |
| walking | 2.72 | 3.81 | 2.65 | 3.41 | - | 0.31 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 12.57 | 11.26 | 14.44 | 11.87 | - | 3.94 |
| OpenChest | 6.58 | 6.35 | 6.81 | 5.96 | - | 4.02 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 36.77 | 37.49 | 43.24 | 34.09 | - | 10.25 |
| MoveTo | 100.02 | 70.7 | 117.94 | 81.38 | - | 16.92 |
| OpenChest | 15.55 | 13.24 | 17.61 | 14.53 | - | 8.82 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.13 | - | 0.28 | - | 1.23 |
| cinder_shade | - | 0.43 | - | 0.37 | - | 0.01 |
| gnashing_coffer | - | - | - | 0.08 | - | 0.01 |
| hollow_warden | - | 0.84 | - | 0.65 | - | 0.02 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.43 | - | 0.6 | - | 2.62 |
| cinder_shade | - | 0.59 | - | 0.45 | - | 0.01 |
| gnashing_coffer | - | 0.01 | - | 0.1 | - | 0.01 |
| hollow_warden | - | 0.83 | - | 0.6 | - | 0.02 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.4 | - | 1.38 | - | 1.26 |
| start rooms they came from | - | 1 | - | 1 | - | 1 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.13 | - | 0.21 | - | 0.97 |
| cinder_shade | - | 0.2 | - | 0.25 | - | 0.01 |
| gnashing_coffer | - | - | - | 0.08 | - | 0.01 |
| hollow_warden | - | 0.67 | - | 0.47 | - | 0.02 |
| **death: where he stood** |  |  |  |  |  |  |
| room 4 | - | 0.01 | - | 0.06 | - | 0.02 |
| room 5 | - | - | - | 0.06 | - | 0.96 |
| room 6 | - | - | - | - | - | 0.01 |
| room 7 | - | 0.01 | - | 0.11 | - | 0.01 |
| room 8 | - | 0.05 | - | 0.12 | - | 0.01 |
| room 9 | - | 0.93 | - | 0.65 | - | - |
| **his attacks, a game** |  |  |  |  |  |  |
| sword swings | 49.04 | 45.63 | 64.51 | 51.37 | - | 22.73 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| sword | 174.82 | 163.2 | 237.11 | 187.39 | - | 84.46 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 17.48 | 19.35 | 26.22 | 28.1 | - | 24.35 |
| cinder_shade | 5.22 | 6.06 | 10.13 | 10.49 | - | 3.96 |
| gnashing_coffer | 6.46 | 5.87 | 11.47 | 10.84 | - | 13.04 |
| hollow_warden | 14.7 | 19.06 | 16.54 | 15.58 | - | 0.22 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 7 | 0.02 | 0.01 | - | 0 | - | - |
| doorways from room 8 | 0 | - | 0.02 | 0.01 | - | - |
| doorways from room 9 | - | - | - | 0.02 | - | - |
| room 2 from room 2 | 2.48 | 2.45 | 3.03 | 3.02 | - | 4.8 |
| room 3 from room 3 | 0.74 | 0.69 | 3.79 | 3.87 | - | 3.91 |
| room 4 from room 4 | 8.54 | 7.7 | 10.55 | 10.08 | - | 0.22 |
| room 5 from room 5 | 7.3 | 7.49 | 11.69 | 14.49 | - | 19.31 |
| room 5 from room 8 | 0 | - | 0.02 | - | - | - |
| room 5 from room 9 | 0 | - | 0.02 | 0 | - | - |
| room 6 from room 6 | 4.07 | 3.94 | 6.44 | 7.08 | - | 12.94 |
| room 7 from room 7 | 5.34 | 5.11 | 9.52 | 7.83 | - | 0.28 |
| room 7 from room 8 | 0.04 | 0.07 | - | 0.08 | - | - |
| room 8 from room 7 | - | - | - | 0.01 | - | - |
| room 8 from room 8 | 5.31 | 5.49 | 7.89 | 9.18 | - | 0.1 |
| room 8 from room 9 | 0.01 | - | 0.04 | 0.04 | - | - |
| room 9 from room 8 | - | 0.04 | 0.04 | 0.05 | - | - |
| room 9 from room 9 | 10 | 17.35 | 11.29 | 9.24 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 6.4 | 6.56 | 7.69 | 7.22 | - | 2.08 |
| cinder_shade | 2.71 | 2.28 | 3.02 | 2.37 | - | 1 |
| gnashing_coffer | 1.6 | 1.49 | 1.83 | 1.54 | - | 1 |
| hollow_warden | 2 | 1.09 | 2 | 0.8 | - | 0.02 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.42 | 2.89 | 2.63 | 2.9 | - | 2.99 |
| most start rooms awake at once | 1.05 | 1.09 | 1.11 | 1.12 | - | 1 |
| most woken in one tick | 1 | 1 | 1 | 1 | - | 1 |
| woken in the game | 12.72 | 13.35 | 14.54 | 13.73 | - | 6.11 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.6 | 6.39 | 7.81 | 5.93 | - | 4.01 |
| hit points gained | 33.13 | 20.33 | 46.21 | 35.01 | - | 11.57 |
| hit points of potions wasted at full health | 3.46 | 3.63 | 0.66 | 0.39 | - | 0 |
| potions dropped | 5.6 | 4.42 | 5.82 | 4.2 | - | 2.99 |
| potions drunk | 3.66 | 2.4 | 4.69 | 3.54 | - | 1.16 |
| potions left on the floor at the end | 1.94 | 2.02 | 1.13 | 0.66 | - | 1.83 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 4.34 | 3.09 | 4.65 | 3.44 | - | 1.11 |
| room 1 | 3.07 | 3.07 | 3.07 | 3.07 | - | 3.07 |
| room 2 | 4.1 | 4.12 | 4.3 | 4.28 | - | 4.56 |
| room 3 | 8.92 | 8.61 | 9.55 | 9.74 | - | 10 |
| room 4 | 9.24 | 8.63 | 10.53 | 7.9 | - | 0.2 |
| room 5 | 11.91 | 8.83 | 15.8 | 13.14 | - | 3.69 |
| room 6 | 8.77 | 6.89 | 12.11 | 10.72 | - | 7.29 |
| room 7 | 10.15 | 8.58 | 11.14 | 7.84 | - | 0.11 |
| room 8 | 15.24 | 10.62 | 16.26 | 12.25 | - | 0.05 |
| room 9 | 11.2 | 6.65 | 11.31 | 3.25 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 19.26 | - | 11.85 | - | - | - |
| seconds | 86.95 | 69.1 | 98.72 | 75.63 | - | 30.08 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 2.15 | 3.14 | 2.1 | 2.78 | - | 0.3 |
| warned blows that landed with no walk order | 3.48 | 3.63 | 4.72 | 4.15 | - | 2.53 |
| warnings followed by a walk order | 7.52 | 8.44 | 8.89 | 7.42 | - | 1.67 |
| warnings given | 13.32 | 14.42 | 16.37 | 13.84 | - | 4.82 |
| **weapons** |  |  |  |  |  |  |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 1 | 0.97 | 1 | 0.73 | - | 0.02 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the sword in hand | 86.95 | 69.1 | 98.72 | 75.63 | - | 30.08 |

## fireball_only

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 985 | 15 | 805 | 195 | 236 | 764 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.03 | 0.05 | 0.04 | 0.03 | 0.07 | 0.02 |
| standing between swings or throws | 1.49 | 2.6 | 1.96 | 1.88 | 3.08 | 1.37 |
| standing ready | 0.06 | 0.07 | 0.05 | 0.02 | 0.05 | 0 |
| walking | 0.95 | 6.13 | 1.39 | 3.88 | 2.78 | 3.09 |
| winding up a fireball | 2.09 | 2.6 | 4.5 | 4.55 | 4.78 | 4.75 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 0 | - | 0.01 | - | 0.02 | - |
| OpenChest | 6.56 | 6.47 | 6.63 | 5.78 | 6.86 | 4.71 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 36.33 | 35.8 | 44.34 | 37.29 | 56.76 | 33.37 |
| InstantCast | 2.61 | 5.13 | 3.89 | 3.96 | 7.57 | 2.25 |
| MoveTo | 92.74 | 94.13 | 117.88 | 88.99 | 168.78 | 73.55 |
| OpenChest | 23.96 | 23.2 | 25.24 | 22.75 | 25.1 | 20.15 |
| SelectWeapon | 1 | 1 | 1 | 1 | 1 | 1 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.07 | - | 0.24 | - | 0.8 |
| cinder_shade | - | 1.27 | - | 1.09 | - | 0.74 |
| gnashing_coffer | - | - | - | 0.02 | - | 0.13 |
| hollow_warden | - | 0.53 | - | 0.5 | - | 0.03 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.07 | - | 0.36 | - | 1.16 |
| cinder_shade | - | 1.6 | - | 1.02 | - | 0.54 |
| gnashing_coffer | - | - | - | 0.02 | - | 0.13 |
| hollow_warden | - | 0.33 | - | 0.18 | - | 0.01 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.87 | - | 1.85 | - | 1.71 |
| start rooms they came from | - | 1.47 | - | 1.37 | - | 1.1 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | 0.17 | - | 0.53 |
| cinder_shade | - | 0.8 | - | 0.65 | - | 0.34 |
| gnashing_coffer | - | - | - | 0.02 | - | 0.12 |
| hollow_warden | - | 0.2 | - | 0.16 | - | 0.01 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | 0.01 | - | 0.02 |
| room 3 | - | - | - | 0.01 | - | 0.1 |
| room 5 | - | - | - | - | - | 0.02 |
| room 6 | - | - | - | - | - | 0.01 |
| room 7 | - | - | - | 0.01 | - | 0.02 |
| room 8 | - | - | - | 0.32 | - | 0.75 |
| room 9 | - | 1 | - | 0.66 | - | 0.08 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 2.95 | 3.6 | 3.51 | 3.49 | 4.44 | 2.91 |
| fireballs that hurt nothing | 6.01 | 6.13 | 6.99 | 6.56 | 8.25 | 5.84 |
| fireballs wound up | 36.33 | 35.8 | 44.34 | 37.29 | 56.76 | 33.37 |
| instant casts | 2.61 | 5.13 | 3.89 | 3.96 | 7.57 | 2.25 |
| wind-ups cancelled by walking | 3.06 | 5.8 | 4.16 | 5.15 | 4.95 | 3.07 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 176.09 | 172.6 | 246.04 | 197.97 | 350 | 193.48 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 2.24 | 5.93 | 6.84 | 10 | 18.35 | 17.67 |
| cinder_shade | 7.25 | 20.47 | 10.9 | 15.43 | 18.39 | 9.61 |
| gnashing_coffer | 4.96 | 5 | 14.34 | 13.15 | 15.54 | 16.45 |
| hollow_warden | 0.18 | 5.47 | 0.06 | 1.45 | 0.04 | 0.05 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 3 | 0.06 | - | 0.03 | 0.02 | 0.78 | 0.8 |
| doorways from room 6 | - | - | 0.07 | 0.07 | 0.96 | 0.65 |
| doorways from room 7 | - | - | 0.04 | 0.02 | - | 0.01 |
| doorways from room 8 | 0.09 | 0.13 | 0.07 | 0.31 | 0.44 | 0.54 |
| doorways from room 9 | 0.14 | 1.33 | 0.09 | 0.73 | 0.26 | 0.11 |
| room 1 from room 2 | 0.01 | - | 0.07 | 0.14 | 0.44 | 0.65 |
| room 2 from room 3 | - | - | - | - | 0.04 | 0.01 |
| room 3 from room 3 | 2.08 | 2.2 | 2.78 | 2.9 | 3.46 | 3.67 |
| room 3 from room 6 | 0.79 | 0.87 | 5.24 | 5.26 | 7.27 | 8.01 |
| room 4 from room 7 | - | - | 0.03 | 0.05 | 0.31 | 1.12 |
| room 5 from room 5 | 0 | - | 0 | - | 0.37 | 0.7 |
| room 5 from room 7 | 0 | - | - | - | - | 0.01 |
| room 5 from room 8 | 0.01 | - | 0.23 | - | 0.35 | 0.08 |
| room 5 from room 9 | - | - | 0.03 | - | 0.02 | - |
| room 6 from room 3 | 0.01 | - | - | 0.02 | 0.77 | 0.57 |
| room 6 from room 5 | - | - | 0.01 | - | 0.61 | 0.71 |
| room 6 from room 6 | 4.05 | 3.87 | 5.04 | 5.01 | 6.53 | 6.32 |
| room 6 from room 8 | - | - | 0 | - | 0.06 | 0.01 |
| room 6 from room 9 | - | - | 0.01 | - | 0.02 | - |
| room 7 from room 7 | 0.31 | 0.47 | 3.97 | 2.77 | 1.35 | 1.22 |
| room 7 from room 8 | 1.29 | 1.67 | 2.21 | 2.05 | 4.32 | 0.73 |
| room 7 from room 9 | 0.01 | - | 0.02 | 0.05 | 0.15 | 0.02 |
| room 8 from room 7 | 0.03 | - | 0.6 | 0.45 | 0.27 | 0.56 |
| room 8 from room 8 | 2.94 | 3.2 | 6.62 | 8.36 | 13.77 | 16.09 |
| room 8 from room 9 | 1.15 | 0.27 | 2.23 | 0.25 | 4.24 | 0.22 |
| room 9 from room 7 | - | - | 0.01 | 0.02 | - | - |
| room 9 from room 8 | 0.46 | 7.8 | 0.41 | 2.57 | 0.04 | 0.13 |
| room 9 from room 9 | 1.21 | 15.07 | 2.34 | 8.98 | 5.49 | 0.85 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.48 | 6.6 | 8.2 | 7.55 | 10 | 6.14 |
| cinder_shade | 2.78 | 2.2 | 3.33 | 1.91 | 4 | 1.25 |
| gnashing_coffer | 1.59 | 1.47 | 1.78 | 1.52 | 2 | 1.21 |
| hollow_warden | 2 | 1.47 | 2 | 1.11 | 2 | 0.88 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.17 | 3.73 | 2.6 | 3.49 | 3.05 | 3.34 |
| most start rooms awake at once | 1.26 | 2 | 1.36 | 1.82 | 1.32 | 1.4 |
| most woken in one tick | 1.88 | 1.93 | 2.43 | 2.49 | 3 | 2.78 |
| woken in the game | 12.86 | 13.87 | 15.32 | 14.53 | 18 | 12.27 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.57 | 6.47 | 7.64 | 5.77 | 7.99 | 4.63 |
| hit points gained | 8.04 | 6.87 | 21.9 | 10.02 | 40.2 | 13.78 |
| hit points of potions wasted at full health | 3.86 | 3.8 | 1.93 | 1.01 | 1.03 | 0.28 |
| potions dropped | 5.58 | 4.47 | 5.71 | 4.13 | 6 | 3.3 |
| potions drunk | 1.19 | 1.07 | 2.38 | 1.1 | 4.12 | 1.41 |
| potions left on the floor at the end | 4.38 | 3.4 | 3.33 | 3.03 | 1.87 | 1.89 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 7.46 | 7.11 | 7.93 | 5.67 | 9.33 | 4.52 |
| room 1 | 6.67 | 6.71 | 6.61 | 6.63 | 7.4 | 7.59 |
| room 2 | 3.4 | 3.41 | 3.4 | 3.4 | 3.42 | 3.44 |
| room 3 | 11.21 | 10.51 | 12.99 | 13.35 | 13.75 | 13.79 |
| room 4 | 13.7 | 13.49 | 12.29 | 10.51 | 14.91 | 8.73 |
| room 5 | 7.72 | 7.56 | 13.51 | 11.21 | 17.83 | 13.65 |
| room 6 | 10.28 | 10.38 | 11.68 | 11.24 | 18.15 | 13.69 |
| room 7 | 10.73 | 9.32 | 15.66 | 10.26 | 24.98 | 5.13 |
| room 8 | 14.01 | 9.77 | 22.01 | 11.74 | 30.34 | 7.29 |
| room 9 | 11.2 | 15.98 | 12.46 | 8.34 | 14.89 | 0.49 |
| **the game** |  |  |  |  |  |  |
| hit points left | 23.4 | - | 19.75 | - | 17.88 | - |
| seconds | 96.38 | 94.25 | 118.55 | 92.34 | 155 | 78.32 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.48 | 5.07 | 0.61 | 2.51 | 0.59 | 1.09 |
| warned blows that landed with no walk order | 3.21 | 3.93 | 4.99 | 4.44 | 5.51 | 3.53 |
| warnings followed by a walk order | 8.07 | 20.4 | 8.62 | 14.55 | 14.58 | 10.07 |
| warnings given | 12.28 | 25.93 | 15.66 | 20.6 | 22.61 | 14.71 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 1 | 1 | 1 | 1 | 1 | 1 |
| games the fire staff was found | 1 | 1 | 1 | 1 | 1 | 1 |
| games the instant cast was found | 0.99 | 1 | 0.93 | 0.64 | 1 | 0.33 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 |
| seconds with the fire staff in hand | 93.41 | 91.28 | 115.58 | 89.37 | 152.03 | 75.36 |
| seconds with the sword in hand | 2.97 | 2.97 | 2.97 | 2.97 | 2.97 | 2.97 |
