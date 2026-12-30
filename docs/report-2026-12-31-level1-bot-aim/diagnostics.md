# Balance check diagnostics

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=9ab5fe418f4bc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: eb6acfeed56fda0a2070299dc8c6cbaad5812be3
- Took: 824.5 s, up to 4 games at once

Each figure is an average over the games of its column: the games won, or those lost (died or timed out). So under a "death" heading a place or a killer reads as the share of the lost games. "-": nothing of the kind happened, or no game is in the column.

## beginner

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 856 | 144 | 61 | 939 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.02 | 0.04 | 0.02 | 0.02 | - | 0.03 |
| standing between swings or throws | 4.21 | 6.6 | 4.79 | 5.48 | - | 5.36 |
| standing ready | 0.16 | 0.14 | 0.08 | 0.13 | - | 0.31 |
| walking | 0.45 | 1.1 | 1.34 | 0.93 | - | 0.47 |
| winding up a fireball | 1.05 | 1.19 | 1.31 | 1.61 | - | 1.27 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 10.05 | 9.02 | 12.2 | 9.56 | - | 5.85 |
| InstantCast | 0 | - | 0.02 | - | - | - |
| OpenChest | 5.17 | 1.05 | 5.85 | 1.01 | - | 1 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 23.61 | 21.81 | 29 | 21.07 | - | 13.73 |
| InstantCast | 3.61 | - | 5.59 | - | - | - |
| MoveTo | 86.46 | 31.35 | 101.21 | 24.64 | - | 15.37 |
| OpenChest | 8.17 | 1.1 | 9.79 | 1.03 | - | 1 |
| SelectWeapon | 4.62 | 3.89 | 5.31 | 3.53 | - | 2.64 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.17 | - | 0.25 | - | 0.92 |
| cinder_shade | - | 0.1 | - | 0.12 | - | 0.22 |
| gnashing_coffer | - | 0.06 | - | 0.01 | - | 0.02 |
| hollow_warden | - | 0.76 | - | 0.74 | - | 0.02 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.36 | - | 0.48 | - | 1.36 |
| cinder_shade | - | 0.17 | - | 0.22 | - | 0.31 |
| gnashing_coffer | - | 0.06 | - | 0.01 | - | 0.01 |
| hollow_warden | - | 0.78 | - | 0.7 | - | 0.02 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.09 | - | 1.12 | - | 1.19 |
| start rooms they came from | - | 0.99 | - | 0.99 | - | 1 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.15 | - | 0.21 | - | 0.75 |
| cinder_shade | - | 0.12 | - | 0.11 | - | 0.22 |
| gnashing_coffer | - | 0.06 | - | 0.01 | - | 0.01 |
| hollow_warden | - | 0.67 | - | 0.66 | - | 0.02 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | 0.08 | - | 0.07 | - | 0.12 |
| room 4 | - | 0.16 | - | 0.23 | - | 0.01 |
| room 5 | - | - | - | - | - | 0.33 |
| room 7 | - | 0.08 | - | 0.1 | - | 0.1 |
| room 8 | - | 0.06 | - | 0.09 | - | 0.42 |
| room 9 | - | 0.62 | - | 0.5 | - | 0.03 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 0.65 | 0.92 | 0.05 | 0.15 | - | 0.07 |
| fireballs that hurt nothing | 0.65 | 0.92 | 0.05 | 0.16 | - | 0.36 |
| fireballs wound up | 16.86 | 13.38 | 20.43 | 14.21 | - | 9.27 |
| instant casts | 3.61 | - | 5.59 | - | - | - |
| sword swings | 15.36 | 17.34 | 17.62 | 14 | - | 11.9 |
| wind-ups cancelled by walking | 0.06 | 0.21 | 0.1 | 0.15 | - | 0.1 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 113.42 | 70.28 | 170.18 | 98.88 | - | 72.28 |
| sword | 54.36 | 60.7 | 62.87 | 50.5 | - | 43.25 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 6.65 | 12.17 | 10.03 | 13.43 | - | 20.46 |
| cinder_shade | 5.56 | 6.93 | 8.3 | 9.4 | - | 9.47 |
| gnashing_coffer | 1.3 | 0.27 | 4.93 | 0.12 | - | 0.01 |
| hollow_warden | 6.44 | 10.63 | 7.84 | 7.12 | - | 0.06 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.1 | 0.06 | 1.67 | 0.36 | - | 0.01 |
| doorways from room 5 | - | - | - | - | - | 0.04 |
| doorways from room 7 | 0.69 | 0.92 | 0.31 | 0.79 | - | 0.62 |
| doorways from room 8 | 0.34 | 0.36 | 2.03 | 2.04 | - | 0.47 |
| doorways from room 9 | 0.11 | 0.06 | 0.54 | 0.4 | - | 0.09 |
| room 1 from room 2 | - | - | - | - | - | 1.56 |
| room 3 from room 3 | 2.27 | 1.73 | 3.64 | 2.79 | - | 6.36 |
| room 4 from room 4 | 2.29 | 3.62 | 2.43 | 2.34 | - | 0.01 |
| room 5 from room 5 | 1.5 | 4.55 | 0.57 | 4.18 | - | 10.51 |
| room 5 from room 6 | - | - | 0.18 | - | - | - |
| room 5 from room 8 | - | - | - | - | - | 0.01 |
| room 6 from room 5 | - | - | - | - | - | 0 |
| room 6 from room 6 | 0.16 | - | 2.08 | - | - | - |
| room 7 from room 4 | - | - | 0.87 | 0.27 | - | 0.01 |
| room 7 from room 7 | 2.48 | 2.08 | 5.59 | 1.9 | - | 0.34 |
| room 7 from room 8 | - | - | - | 0.01 | - | 0.03 |
| room 8 from room 7 | 0.03 | - | - | 0 | - | 0.11 |
| room 8 from room 8 | 3.96 | 5.89 | 5.7 | 6.57 | - | 9.52 |
| room 8 from room 9 | 0.85 | 0.72 | 0.74 | 1.05 | - | 0.21 |
| room 9 from room 8 | - | 0.02 | - | 0.01 | - | - |
| room 9 from room 9 | 5.18 | 9.99 | 4.74 | 7.36 | - | 0.11 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.34 | 6.81 | 7.67 | 7.16 | - | 5.28 |
| cinder_shade | 2.74 | 2.94 | 3.26 | 2.87 | - | 1.77 |
| gnashing_coffer | 1.18 | - | 1.49 | 0 | - | 0 |
| hollow_warden | 2 | 0.62 | 2 | 0.37 | - | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.06 | 2.47 | 2.39 | 2.62 | - | 3 |
| most start rooms awake at once | 1.01 | 1.01 | 1 | 1.01 | - | 1.15 |
| most woken in one tick | 1.68 | 1.48 | 2.21 | 2.03 | - | 2.26 |
| woken in the game | 12.27 | 11.49 | 14.43 | 11.67 | - | 8.61 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 6.19 | 1 | 6.9 | 1.01 | - | 1 |
| hit points gained | 14.79 | - | 27.08 | 0.06 | - | - |
| hit points of potions wasted at full health | 3.45 | - | 5.87 | - | - | - |
| potions dropped | 4.44 | - | 5.05 | 0.01 | - | 0 |
| potions drunk | 1.82 | - | 3.3 | 0.01 | - | - |
| potions left on the floor at the end | 2.61 | - | 1.75 | - | - | 0 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.84 | 4.75 | 8.19 | 4.77 | - | 2.02 |
| room 1 | 6.5 | 6.5 | 6.5 | 6.5 | - | 7.25 |
| room 2 | 3.33 | 3.33 | 3.33 | 3.33 | - | 3.29 |
| room 3 | 5.83 | 5.81 | 5.86 | 5.64 | - | 6.58 |
| room 4 | 6.34 | 2.3 | 6.04 | 0.84 | - | 0.01 |
| room 5 | 10.07 | 5.94 | 11.64 | 5.88 | - | 4.46 |
| room 6 | 12.07 | 3.91 | 14.13 | 4.72 | - | 5.41 |
| room 7 | 13.24 | 3.68 | 18.44 | 4.03 | - | 0.29 |
| room 8 | 15.28 | 11.75 | 16.22 | 10.91 | - | 6.58 |
| room 9 | 9.77 | 4.93 | 11.83 | 4.49 | - | 0.08 |
| **the game** |  |  |  |  |  |  |
| hit points left | 24.83 | - | 25.98 | - | - | - |
| seconds | 89.28 | 52.9 | 102.18 | 51.1 | - | 35.97 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.14 | 0.3 | 0.67 | 0.4 | - | 0.3 |
| warned blows that landed with no walk order | 3.06 | 3.9 | 3.39 | 3.18 | - | 1.71 |
| warnings followed by a walk order | 2.25 | 1.53 | 4.33 | 1.76 | - | 1.36 |
| warnings given | 9.2 | 8.4 | 12.08 | 7.96 | - | 4.59 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 4.62 | 3.89 | 5.31 | 3.53 | - | 2.64 |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 0.75 | - | 0.85 | - | - | - |
| seconds until it was found, over all games | 2.1 | 2.1 | 2.1 | 2.1 | - | 2.1 |
| seconds with the fire staff in hand | 56.86 | 31.01 | 69.41 | 33.73 | - | 22.21 |
| seconds with the sword in hand | 32.41 | 21.9 | 32.77 | 17.38 | - | 13.77 |

## regular

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 994 | 6 | 906 | 94 | 265 | 735 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.02 | 0.03 | 0.04 | 0.04 | 0.07 | 0.05 |
| standing between swings or throws | 2.91 | 4.67 | 4.58 | 4.83 | 8.4 | 8.27 |
| standing ready | 0.04 | - | 0.03 | 0.02 | 0.07 | 0.02 |
| walking | 0.61 | 4.83 | 1.67 | 4.45 | 2.04 | 1.35 |
| winding up a fireball | 0.46 | 0.83 | 0.5 | 0.47 | 0.65 | 1 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 2.35 | 2.33 | 2.89 | 2.81 | 5.2 | 5.7 |
| OpenChest | 6.59 | 6.17 | 6.8 | 6.64 | 7 | 5.4 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 26.77 | 24.17 | 32.76 | 31.13 | 43.53 | 35.59 |
| InstantCast | 7.82 | 9.33 | 12.45 | 10.1 | 17.57 | 2.59 |
| MoveTo | 73.2 | 64.83 | 94.66 | 81.45 | 131.52 | 75.14 |
| OpenChest | 23.1 | 13.5 | 24.49 | 22.63 | 24.21 | 23.99 |
| SelectWeapon | 6.34 | 7 | 8.33 | 9.3 | 12.97 | 14.03 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | 0.11 | - | 0.24 |
| cinder_shade | - | 1 | - | 0.88 | - | 0.25 |
| gnashing_coffer | - | - | - | - | - | 0.58 |
| hollow_warden | - | 0.83 | - | 0.77 | - | 0.16 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.17 | - | 0.26 | - | 0.38 |
| cinder_shade | - | 0.83 | - | 0.83 | - | 0.2 |
| gnashing_coffer | - | - | - | 0.01 | - | 0.71 |
| hollow_warden | - | 0.67 | - | 0.53 | - | 0.1 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.83 | - | 1.76 | - | 1.23 |
| start rooms they came from | - | 1.67 | - | 1.36 | - | 1.06 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | 0.09 | - | 0.22 |
| cinder_shade | - | 0.83 | - | 0.56 | - | 0.12 |
| gnashing_coffer | - | - | - | - | - | 0.58 |
| hollow_warden | - | 0.17 | - | 0.35 | - | 0.07 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | 0.02 | - | 0.04 |
| room 4 | - | - | - | - | - | 0.02 |
| room 5 | - | - | - | - | - | 0.01 |
| room 6 | - | - | - | - | - | 0.01 |
| room 7 | - | - | - | 0.01 | - | 0.67 |
| room 8 | - | - | - | 0.03 | - | 0.08 |
| room 9 | - | 1 | - | 0.94 | - | 0.18 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 1.11 | 2 | 1.14 | 1.66 | 1.41 | 0.62 |
| fireballs that hurt nothing | 1.11 | 2 | 1.14 | 1.66 | 1.41 | 0.62 |
| fireballs wound up | 23.17 | 21.17 | 25.29 | 23.02 | 32.18 | 24.49 |
| instant casts | 7.82 | 9.33 | 12.45 | 10.1 | 17.57 | 2.59 |
| sword swings | 6.61 | 7.67 | 11.43 | 11.97 | 18.03 | 17.55 |
| wind-ups cancelled by walking | 2.62 | 2.5 | 2.73 | 3.22 | 3.93 | 2.54 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 152.43 | 146.33 | 206.48 | 177.84 | 282.65 | 180.89 |
| sword | 23.76 | 26.5 | 41.26 | 43.38 | 67.34 | 64.39 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 0.69 | 3.5 | 3.54 | 6.16 | 15.05 | 13.72 |
| cinder_shade | 6.04 | 17.5 | 10.15 | 15.85 | 17.86 | 11.24 |
| gnashing_coffer | 6.4 | 5.33 | 12.01 | 10.72 | 22.62 | 24.18 |
| hollow_warden | 0.82 | 11.33 | 5.57 | 10.61 | 3.2 | 9.8 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 3 | - | - | - | - | 0.82 | 0.87 |
| doorways from room 5 | - | - | - | - | 1.07 | 1.43 |
| doorways from room 7 | - | - | 0.02 | - | 0.16 | 0.25 |
| doorways from room 8 | 0.11 | 1.5 | 0.34 | 0.31 | 0.75 | 3.01 |
| doorways from room 9 | 0.1 | 1.83 | 0.21 | 0.81 | 0.3 | 0.19 |
| room 1 from room 2 | - | - | - | - | 1.43 | 1.61 |
| room 3 from room 3 | 1.75 | 3.17 | 2.36 | 2.21 | 2.6 | 2.87 |
| room 4 from room 4 | 0.59 | 2 | 5.15 | 4.56 | 2.92 | 9.09 |
| room 4 from room 8 | - | - | - | - | 0.06 | 0.01 |
| room 5 from room 5 | - | - | - | - | 0.76 | 0.66 |
| room 5 from room 8 | - | - | - | - | 0.29 | 0.15 |
| room 5 from room 9 | - | - | 0.01 | - | 0.04 | - |
| room 6 from room 3 | - | - | - | - | 0.62 | 0.59 |
| room 6 from room 6 | 3.96 | 4.5 | 6.99 | 6.6 | 12.45 | 13 |
| room 6 from room 8 | - | - | 0 | - | 0.08 | 0.07 |
| room 6 from room 9 | - | - | - | - | 0.08 | - |
| room 7 from room 7 | 2.44 | 0.83 | 5.11 | 4.17 | 10.37 | 11.43 |
| room 7 from room 8 | 1.4 | 2.17 | 1.4 | 2.14 | 3.72 | 0.67 |
| room 7 from room 9 | 0.01 | - | 0.03 | - | - | - |
| room 8 from room 7 | - | - | 0.17 | 0.04 | 0.94 | 2.72 |
| room 8 from room 8 | 1.56 | - | 5.25 | 3.07 | 11.54 | 7.12 |
| room 8 from room 9 | 0.93 | - | 1.91 | 0.47 | 3.76 | 0.13 |
| room 9 from room 8 | 0.36 | 4.67 | 0.42 | 2.64 | 0.22 | 0.4 |
| room 9 from room 9 | 0.74 | 17 | 1.89 | 16.32 | 3.74 | 2.66 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.48 | 7.5 | 8.26 | 8.18 | 10 | 7.75 |
| cinder_shade | 2.79 | 2.5 | 3.38 | 2.22 | 4 | 2.16 |
| gnashing_coffer | 1.59 | 1.17 | 1.8 | 1.66 | 2 | 1.36 |
| hollow_warden | 2 | 1.17 | 2 | 1.17 | 2 | 0.98 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.11 | 3.17 | 2.58 | 3.38 | 3.06 | 3.13 |
| most start rooms awake at once | 1.36 | 2 | 1.57 | 1.87 | 1.67 | 1.31 |
| most woken in one tick | 1.88 | 2.33 | 2.45 | 2.39 | 3 | 2.98 |
| woken in the game | 12.88 | 14.33 | 15.45 | 15.6 | 18 | 14.16 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.59 | 6.17 | 7.8 | 6.64 | 8 | 4.82 |
| hit points gained | 7.32 | 7.67 | 21.59 | 13.34 | 44.37 | 28.95 |
| hit points of potions wasted at full health | 5.12 | 2.33 | 2.92 | 2.62 | 1.22 | 0.3 |
| potions dropped | 5.59 | 4.17 | 5.8 | 4.65 | 6 | 3.58 |
| potions drunk | 1.24 | 1 | 2.45 | 1.6 | 4.56 | 2.93 |
| potions left on the floor at the end | 4.34 | 3.17 | 3.35 | 3.05 | 1.44 | 0.66 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.63 | 6.57 | 7.79 | 6.97 | 8.58 | 7.24 |
| room 1 | 6.03 | 6.03 | 6 | 6 | 6.32 | 6.35 |
| room 2 | 3.43 | 3.43 | 3.43 | 3.43 | 3.43 | 3.43 |
| room 3 | 6.82 | 5.89 | 6.82 | 6.79 | 5.7 | 5.96 |
| room 4 | 12.12 | 11.22 | 13.33 | 13.21 | 14.98 | 9.57 |
| room 5 | 5.31 | 5.18 | 7.5 | 6.03 | 14.14 | 13.7 |
| room 6 | 6.95 | 8.01 | 8.51 | 7.64 | 16.06 | 15.33 |
| room 7 | 9.93 | 8.31 | 12.57 | 11.3 | 18.6 | 6.92 |
| room 8 | 13.95 | 9.14 | 21.59 | 12.13 | 24.34 | 11.38 |
| room 9 | 10.22 | 14.63 | 12.25 | 11.44 | 18.36 | 1.45 |
| **the game** |  |  |  |  |  |  |
| hit points left | 23.38 | - | 20.33 | - | 15.65 | - |
| seconds | 81.4 | 78.42 | 99.79 | 84.94 | 130.49 | 81.33 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.36 | 4.67 | 0.85 | 3.34 | 0.71 | 0.97 |
| warned blows that landed with no walk order | 3.39 | 4.33 | 4.75 | 4.43 | 6.68 | 6.17 |
| warnings followed by a walk order | 4.55 | 12.83 | 6.58 | 14.39 | 10.01 | 6.47 |
| warnings given | 8.95 | 19 | 13.21 | 20.56 | 18.66 | 13.97 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 6.34 | 7 | 8.33 | 9.3 | 12.97 | 14.03 |
| games the fire staff was found | 1 | 1 | 1 | 1 | 1 | 1 |
| games the instant cast was found | 1 | 1 | 1 | 0.99 | 1 | 0.24 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 |
| seconds with the fire staff in hand | 66.6 | 62.81 | 80.5 | 66.43 | 100.02 | 49.23 |
| seconds with the sword in hand | 14.8 | 15.62 | 19.29 | 18.51 | 30.47 | 32.1 |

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
| games | 995 | 5 | 784 | 216 | 693 | 307 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.02 | - | 0.03 | 0.03 | 0.05 | 0.02 |
| standing between swings or throws | 1.23 | 0.6 | 1.71 | 2.06 | 2.61 | 2.12 |
| standing ready | 0.07 | - | 0.05 | 0.01 | 0.04 | 0 |
| walking | 0.57 | 7.8 | 0.86 | 3.93 | 2.17 | 3.78 |
| winding up a fireball | 1.66 | 2 | 4.03 | 4.5 | 3.82 | 4.26 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 0 | - | 0 | - | 0.01 | - |
| OpenChest | 6.58 | 7 | 6.79 | 6.77 | 6.94 | 6.72 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 31.43 | 33 | 38.32 | 35.59 | 51.26 | 35.7 |
| InstantCast | 2.48 | 7.2 | 3.95 | 6.17 | 6.71 | 6.1 |
| MoveTo | 84.18 | 99 | 104.16 | 94.96 | 143.92 | 92.37 |
| OpenChest | 23.04 | 26.4 | 24.15 | 21.74 | 23.63 | 21.99 |
| SelectWeapon | 1 | 1 | 1 | 1 | 1 | 1 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | 0.08 | - | 0.56 |
| cinder_shade | - | 0.6 | - | 1.25 | - | 1.01 |
| gnashing_coffer | - | - | - | - | - | 0.01 |
| hollow_warden | - | 0.6 | - | 0.77 | - | 0.09 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | - | - | 0.2 | - | 0.72 |
| cinder_shade | - | 1.2 | - | 1.07 | - | 0.67 |
| gnashing_coffer | - | - | - | - | - | 0.01 |
| hollow_warden | - | 0.6 | - | 0.31 | - | 0.03 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.2 | - | 2.1 | - | 1.67 |
| start rooms they came from | - | 1 | - | 1.58 | - | 1.11 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | 0.05 | - | 0.48 |
| cinder_shade | - | 0.8 | - | 0.72 | - | 0.5 |
| gnashing_coffer | - | - | - | - | - | 0 |
| hollow_warden | - | 0.2 | - | 0.24 | - | 0.02 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | - | - | 0.01 |
| room 5 | - | - | - | - | - | 0.07 |
| room 7 | - | - | - | - | - | 0.04 |
| room 8 | - | - | - | 0.02 | - | 0.73 |
| room 9 | - | 1 | - | 0.98 | - | 0.15 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 1.09 | 2.4 | 1.21 | 2.22 | 1.83 | 1.58 |
| fireballs that hurt nothing | 1.09 | 2.4 | 1.21 | 2.22 | 1.83 | 1.58 |
| fireballs wound up | 31.43 | 33 | 38.32 | 35.59 | 51.26 | 35.7 |
| instant casts | 2.48 | 7.2 | 3.95 | 6.17 | 6.71 | 6.1 |
| wind-ups cancelled by walking | 2.94 | 5.8 | 3.97 | 5.43 | 4.95 | 2.94 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 176.17 | 188.4 | 245.4 | 223.77 | 350 | 253.66 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 1.1 | 3.6 | 4.09 | 8.18 | 12.79 | 20.24 |
| cinder_shade | 6.15 | 18.6 | 9.68 | 17.33 | 15.78 | 9.12 |
| gnashing_coffer | 4.03 | 4 | 13.97 | 13.89 | 14.67 | 18.74 |
| hollow_warden | 0.14 | 9.2 | 0.15 | 2.49 | - | 0.21 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 3 | - | - | - | - | 0.92 | 0.75 |
| doorways from room 6 | - | - | - | - | 0.82 | 0.79 |
| doorways from room 8 | 0.08 | - | 0.15 | 0.43 | 0.37 | 3.07 |
| doorways from room 9 | 0.13 | - | 0.14 | 1.25 | 0.19 | 0.26 |
| room 3 from room 3 | 1.76 | 1.4 | 2.28 | 2.6 | 3.01 | 2.84 |
| room 3 from room 6 | - | - | 5 | 5.04 | 6.96 | 6.4 |
| room 4 from room 7 | - | - | - | - | 0.38 | 4.78 |
| room 4 from room 8 | - | - | - | - | 0.01 | - |
| room 5 from room 8 | - | - | - | - | 0.13 | 0.35 |
| room 5 from room 9 | - | - | 0 | - | 0.03 | - |
| room 6 from room 3 | - | - | - | - | 0.47 | 0.62 |
| room 6 from room 6 | 4.03 | 4 | 5.05 | 4.98 | 6.38 | 6.47 |
| room 6 from room 8 | - | - | - | - | 0.02 | - |
| room 7 from room 7 | - | - | 3.93 | 3.87 | 0.68 | 3.74 |
| room 7 from room 8 | 1.26 | 0.6 | 2.23 | 2.51 | 3.66 | 0.98 |
| room 7 from room 9 | 0 | - | 0.02 | - | 0.06 | - |
| room 8 from room 7 | - | - | - | - | - | 0.01 |
| room 8 from room 8 | 1.91 | 2 | 4.52 | 3.03 | 11.19 | 14.63 |
| room 8 from room 9 | 1.01 | - | 1.62 | 0.11 | 3.6 | 0.31 |
| room 9 from room 8 | 0.45 | 7.2 | 0.85 | 3.82 | 0.02 | 0.45 |
| room 9 from room 9 | 0.8 | 20.2 | 2.11 | 14.23 | 4.34 | 1.88 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.48 | 8 | 8.17 | 8.52 | 10 | 8.42 |
| cinder_shade | 2.8 | 2.2 | 3.3 | 2.1 | 4 | 1.39 |
| gnashing_coffer | 1.58 | 2 | 1.79 | 1.77 | 2 | 1.91 |
| hollow_warden | 2 | 1.4 | 2 | 1.2 | 2 | 1 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.1 | 3.4 | 2.59 | 3.68 | 3.07 | 3.88 |
| most start rooms awake at once | 1.24 | 2 | 1.27 | 2 | 1.33 | 1.31 |
| most woken in one tick | 1.88 | 2.4 | 2.44 | 2.47 | 3 | 3 |
| woken in the game | 12.87 | 15.2 | 15.27 | 16.2 | 18 | 15.2 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.58 | 7 | 7.79 | 6.77 | 8 | 6.78 |
| hit points gained | 6.19 | 5.4 | 17.49 | 11.88 | 32.53 | 18.31 |
| hit points of potions wasted at full health | 4.21 | 4.6 | 3.76 | 3.77 | 1.34 | 0.58 |
| potions dropped | 5.58 | 5 | 5.79 | 4.77 | 6 | 4.79 |
| potions drunk | 1.04 | 1 | 2.13 | 1.56 | 3.39 | 1.89 |
| potions left on the floor at the end | 4.54 | 4 | 3.66 | 3.21 | 2.61 | 2.9 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.6 | 5.71 | 7.27 | 6.5 | 8.56 | 7.05 |
| room 1 | 6.03 | 6.03 | 6 | 6 | 6.74 | 6.77 |
| room 2 | 3.43 | 3.43 | 3.43 | 3.43 | 3.36 | 3.36 |
| room 3 | 9.66 | 10.43 | 11.38 | 11.22 | 12.27 | 11.93 |
| room 4 | 12.81 | 12.7 | 12.49 | 12.32 | 14.01 | 16.07 |
| room 5 | 5.98 | 5.95 | 9.75 | 8.35 | 15.45 | 12.63 |
| room 6 | 9.65 | 10.85 | 10.62 | 10.32 | 15.13 | 14.08 |
| room 7 | 10.55 | 11.93 | 16.4 | 14.84 | 22.58 | 12.09 |
| room 8 | 11.85 | 9.35 | 16.91 | 11.21 | 27.16 | 8.88 |
| room 9 | 10.32 | 18.11 | 12.04 | 12.19 | 13.64 | 1.3 |
| **the game** |  |  |  |  |  |  |
| hit points left | 24.76 | - | 19.59 | - | 19.28 | - |
| seconds | 86.89 | 94.49 | 106.29 | 96.39 | 138.91 | 94.16 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.39 | 7 | 0.46 | 3 | 0.41 | 0.88 |
| warned blows that landed with no walk order | 2.69 | 1.8 | 4.81 | 4.77 | 4.99 | 4.08 |
| warnings followed by a walk order | 6.84 | 22 | 6.57 | 15.45 | 12.66 | 12.71 |
| warnings given | 10.63 | 24.6 | 13.57 | 22.61 | 20.02 | 18.65 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 1 | 1 | 1 | 1 | 1 | 1 |
| games the fire staff was found | 1 | 1 | 1 | 1 | 1 | 1 |
| games the instant cast was found | 1 | 1 | 1 | 1 | 1 | 0.99 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 | 1.77 |
| seconds with the fire staff in hand | 83.93 | 91.53 | 103.33 | 93.42 | 135.94 | 91.19 |
| seconds with the sword in hand | 2.97 | 2.97 | 2.97 | 2.97 | 2.97 | 2.97 |
