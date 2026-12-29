# Balance check diagnostics

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=9ab5fe418f4bc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: 4761b26f7300a0f4cdda4017d6f8542249064450
- Took: 886.1 s, up to 4 games at once

Each figure is an average over the games of its column: the games won, or those lost (died or timed out). So under a "death" heading a place or a killer reads as the share of the lost games. "-": nothing of the kind happened, or no game is in the column.

## beginner

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 19 | 981 | 0 | 1000 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.05 | 0.05 | - | 0.07 | - | 0.04 |
| standing between swings or throws | 6.26 | 3.89 | - | 4.51 | - | 3.19 |
| standing ready | 0.05 | 0.03 | - | 0.01 | - | 0.01 |
| walking | 1.21 | 1.82 | - | 1.04 | - | 0.44 |
| winding up a fireball | 3.74 | 6.05 | - | 4.58 | - | 4.02 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 8.21 | 5.14 | - | 3.24 | - | 1.4 |
| OpenChest | 5.32 | 1 | - | 1 | - | 1 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 39.84 | 24.91 | - | 18.21 | - | 12.99 |
| InstantCast | 0.74 | - | - | - | - | - |
| MoveTo | 122.37 | 30.9 | - | 22.14 | - | 15.04 |
| OpenChest | 9.84 | 1 | - | 1 | - | 1 |
| SelectWeapon | 8.05 | 4.76 | - | 3.66 | - | 2.87 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.6 | - | 0.95 | - | 0.74 |
| cinder_shade | - | 0.2 | - | 0.12 | - | 0.24 |
| gnashing_coffer | - | 0.01 | - | 0 | - | - |
| hollow_warden | - | 0.25 | - | 0 | - | - |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.8 | - | 1.23 | - | 0.97 |
| cinder_shade | - | 0.24 | - | 0.12 | - | 0.3 |
| gnashing_coffer | - | 0.01 | - | 0 | - | - |
| hollow_warden | - | 0.24 | - | 0 | - | - |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.07 | - | 1.07 | - | 0.98 |
| start rooms they came from | - | 1 | - | 1 | - | 0.95 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.57 | - | 0.89 | - | 0.71 |
| cinder_shade | - | 0.19 | - | 0.11 | - | 0.3 |
| gnashing_coffer | - | 0.01 | - | 0 | - | - |
| hollow_warden | - | 0.23 | - | 0 | - | - |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | 0.07 | - | 0.07 | - | 0.12 |
| room 3 | - | - | - | - | - | 0.3 |
| room 4 | - | 0.08 | - | 0 | - | - |
| room 5 | - | 0.03 | - | 0.2 | - | 0.09 |
| room 6 | - | 0.01 | - | 0.34 | - | 0.49 |
| room 7 | - | 0.11 | - | 0.01 | - | - |
| room 8 | - | 0.47 | - | 0.36 | - | 0.01 |
| room 9 | - | 0.23 | - | 0.01 | - | - |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hurt nothing | 18.11 | 12.09 | - | 9.07 | - | 6.51 |
| fireballs wound up | 28.11 | 17.73 | - | 13.5 | - | 10.61 |
| instant casts | 0.74 | - | - | - | - | - |
| sword swings | 23.11 | 11.9 | - | 8.01 | - | 4.32 |
| wind-ups cancelled by walking | 0.05 | 0.15 | - | 0.07 | - | 0.09 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 68.53 | 35.35 | - | 33.98 | - | 31.27 |
| sword | 79.16 | 39 | - | 27.55 | - | 15.08 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 19.05 | 25.48 | - | 27.4 | - | 25.62 |
| cinder_shade | 1.95 | 2.97 | - | 2.58 | - | 4.38 |
| gnashing_coffer | 6.84 | 0.02 | - | 0 | - | - |
| hollow_warden | 7.95 | 1.54 | - | 0.01 | - | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | - | 0.02 | - | - | - | - |
| doorways from room 5 | 0.63 | 0.87 | - | 1.45 | - | 0.51 |
| doorways from room 7 | - | 0.3 | - | 0.02 | - | - |
| doorways from room 8 | 0.84 | 0.15 | - | 0.05 | - | - |
| doorways from room 9 | - | 0.03 | - | 0.02 | - | - |
| room 1 from room 2 | 9.74 | 10.1 | - | 15.66 | - | 22.15 |
| room 3 from room 3 | 1.47 | 1.11 | - | 2.19 | - | 4.38 |
| room 4 from room 4 | 1.63 | 0.45 | - | 0.01 | - | - |
| room 4 from room 7 | - | 0.03 | - | - | - | - |
| room 5 from room 4 | - | 0.02 | - | - | - | - |
| room 5 from room 5 | 2.32 | 2.08 | - | 2.03 | - | 0.58 |
| room 5 from room 6 | 2.11 | - | - | - | - | - |
| room 5 from room 8 | 0.26 | 0.03 | - | 0.01 | - | - |
| room 6 from room 5 | 0.84 | 6.97 | - | 6.73 | - | 2.37 |
| room 6 from room 6 | 2.84 | - | - | - | - | - |
| room 7 from room 4 | 2.16 | 0.17 | - | - | - | - |
| room 7 from room 7 | 4.11 | 0.81 | - | 0.04 | - | - |
| room 7 from room 8 | - | 0.06 | - | 0 | - | - |
| room 8 from room 7 | - | 0.61 | - | 0.04 | - | - |
| room 8 from room 8 | 2 | 4.23 | - | 1.71 | - | 0.01 |
| room 8 from room 9 | 1.47 | 0.4 | - | 0.03 | - | - |
| room 9 from room 9 | 3.37 | 1.57 | - | 0.03 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 4.84 | 4.62 | - | 3.36 | - | 1.37 |
| cinder_shade | 2.11 | 1.9 | - | 1.19 | - | 0.76 |
| gnashing_coffer | 1.26 | 0 | - | - | - | - |
| hollow_warden | 2 | 0.1 | - | - | - | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 1.58 | 2.15 | - | 2.34 | - | 2.22 |
| most start rooms awake at once | 1 | 1.07 | - | 1.01 | - | 1 |
| most woken in one tick | 1.21 | 1.61 | - | 2 | - | 1.92 |
| woken in the game | 10.21 | 7.91 | - | 5.89 | - | 3.98 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 6.37 | 1 | - | 1 | - | 1 |
| hit points gained | 29.32 | 0.01 | - | - | - | - |
| hit points of potions wasted at full health | 3.32 | - | - | - | - | - |
| potions dropped | 4.58 | 0 | - | - | - | - |
| potions drunk | 3.26 | 0 | - | - | - | - |
| potions left on the floor at the end | 1.32 | - | - | - | - | - |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.81 | 3.71 | - | 2.06 | - | 0.81 |
| room 1 | 16.48 | 16.72 | - | 16.73 | - | 16.83 |
| room 2 | 3.16 | 3.14 | - | 3.23 | - | 3.23 |
| room 3 | 6.84 | 6.4 | - | 6.63 | - | 6.61 |
| room 4 | 5.89 | 0.36 | - | 0.01 | - | - |
| room 5 | 15.11 | 4.28 | - | 2.25 | - | 0.18 |
| room 6 | 14.89 | 11.05 | - | 9.78 | - | 4.9 |
| room 7 | 16.37 | 1.59 | - | 0.03 | - | - |
| room 8 | 13.98 | 6.85 | - | 1.71 | - | 0 |
| room 9 | 11.17 | 1.72 | - | 0.02 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 23.53 | - | - | - | - | - |
| seconds | 110.68 | 55.83 | - | 42.46 | - | 32.57 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.05 | 0.23 | - | 0.13 | - | 0.18 |
| warned blows that landed with no walk order | 3.47 | 1.18 | - | 0.57 | - | 0.76 |
| warnings followed by a walk order | 4.05 | 1.16 | - | 0.61 | - | 0.64 |
| warnings given | 10.79 | 4.96 | - | 2.79 | - | 2.22 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 8.05 | 4.76 | - | 3.66 | - | 2.87 |
| games the fire staff was found | 1 | 1 | - | 1 | - | 1 |
| games the instant cast was found | 0.79 | - | - | - | - | - |
| seconds until it was found, over all games | 2.1 | 2.1 | - | 2.1 | - | 2.1 |
| seconds with the fire staff in hand | 51.51 | 27.99 | - | 21.76 | - | 17.67 |
| seconds with the sword in hand | 59.17 | 27.83 | - | 20.7 | - | 14.91 |

## regular

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 998 | 2 | 707 | 293 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.06 | 0.05 | 0.06 | 0.06 | - | 0.04 |
| standing between swings or throws | 10.5 | 12 | 13.68 | 13.47 | - | 11.24 |
| standing ready | 0 | - | 0.01 | 0.02 | - | 0.01 |
| walking | 0.47 | 2 | 1 | 1.39 | - | 0.49 |
| winding up a fireball | 0.11 | 0.5 | 0.45 | 0.5 | - | 0.31 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 10.04 | 10.5 | 11.5 | 9.69 | - | 6.81 |
| OpenChest | 6.59 | 6 | 6.79 | 5.94 | - | 4.86 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 47.26 | 51.5 | 55.3 | 47.02 | - | 35.06 |
| MoveTo | 81.16 | 65 | 126.51 | 90.27 | - | 55.7 |
| OpenChest | 19.44 | 21 | 23.35 | 21.07 | - | 18.73 |
| SelectWeapon | 18.21 | 21 | 20.95 | 19.3 | - | 13.31 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | 0.16 | - | 0.48 |
| cinder_shade | - | - | - | 0.01 | - | 0.09 |
| gnashing_coffer | - | - | - | 0.16 | - | 0.17 |
| hollow_warden | - | 1 | - | 0.68 | - | 0.27 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | - | - | 0.2 | - | 0.6 |
| cinder_shade | - | 0.5 | - | 0.02 | - | 0.11 |
| gnashing_coffer | - | - | - | 0.26 | - | 0.18 |
| hollow_warden | - | 1 | - | 0.68 | - | 0.27 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1 | - | 1 | - | 1.01 |
| start rooms they came from | - | 1 | - | 1 | - | 1.01 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | 0.15 | - | 0.46 |
| cinder_shade | - | - | - | 0.01 | - | 0.09 |
| gnashing_coffer | - | - | - | 0.16 | - | 0.17 |
| hollow_warden | - | 1 | - | 0.68 | - | 0.27 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | 0.02 | - | 0.02 |
| room 4 | - | - | - | 0.09 | - | 0.33 |
| room 6 | - | - | - | - | - | 0.05 |
| room 7 | - | - | - | 0.26 | - | 0.31 |
| room 8 | - | - | - | 0.03 | - | 0.29 |
| room 9 | - | 1 | - | 0.61 | - | 0.01 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hurt nothing | 13.94 | 14 | 14.87 | 13.38 | - | 9.3 |
| fireballs wound up | 29.67 | 28 | 32.86 | 29.13 | - | 20.8 |
| sword swings | 25 | 28 | 37.17 | 31.8 | - | 26.89 |
| wind-ups cancelled by walking | 2.1 | 2.5 | 2.61 | 2.29 | - | 1.25 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 93.56 | 83 | 114.1 | 99.71 | - | 87.31 |
| sword | 82.77 | 92 | 131.64 | 111.41 | - | 96.2 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 16.77 | 20 | 26.25 | 25.85 | - | 29.14 |
| cinder_shade | 5.26 | 9.5 | 8.79 | 8.71 | - | 5.57 |
| gnashing_coffer | 6.55 | 5 | 12.89 | 13.44 | - | 15.62 |
| hollow_warden | 6.42 | 12 | 12.93 | 16.47 | - | 9.82 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 2 | 2.48 | 2.5 | - | - | - | - |
| doorways from room 3 | 0.43 | 2 | 0.51 | 0.61 | - | 0.05 |
| doorways from room 5 | 3.18 | 5.5 | 5.08 | 5.91 | - | 8.61 |
| doorways from room 7 | 1.58 | 1.5 | 1.96 | 1.52 | - | 0.04 |
| doorways from room 8 | 0 | - | 1.65 | 1.93 | - | 1.98 |
| doorways from room 9 | 0 | - | 0.65 | 0.27 | - | - |
| room 1 from room 2 | - | - | 2.97 | 3.14 | - | 5.81 |
| room 3 from room 3 | 1.33 | - | 1.78 | 1.96 | - | 3.88 |
| room 4 from room 4 | 2.79 | 3 | 4.2 | 8.92 | - | 9.79 |
| room 4 from room 7 | - | - | - | - | - | 2.43 |
| room 5 from room 5 | 2.01 | 2 | 2.64 | 2.92 | - | 5.25 |
| room 5 from room 7 | 0.1 | - | - | - | - | - |
| room 5 from room 9 | - | - | 0.01 | - | - | - |
| room 6 from room 3 | 0.09 | - | 0.33 | 0.46 | - | - |
| room 6 from room 6 | 4.12 | 3.5 | 6.7 | 7.54 | - | 12.95 |
| room 6 from room 8 | - | - | 0.02 | 0.07 | - | - |
| room 7 from room 7 | 2.8 | 1.5 | 8 | 7.47 | - | 4.93 |
| room 7 from room 8 | 0.9 | - | 0.71 | 0.54 | - | 0.45 |
| room 8 from room 7 | 0 | - | 1.68 | 2.37 | - | 0.83 |
| room 8 from room 8 | 5.92 | 10 | 8.53 | 7.56 | - | 3.08 |
| room 8 from room 9 | 1.12 | - | 1.87 | 1.38 | - | 0.03 |
| room 9 from room 8 | - | 3.5 | 0.01 | 0.02 | - | - |
| room 9 from room 9 | 6.14 | 11.5 | 11.54 | 9.88 | - | 0.05 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.49 | 8.5 | 8.14 | 7.59 | - | 5.97 |
| cinder_shade | 2.81 | 2 | 3.36 | 2.88 | - | 1.37 |
| gnashing_coffer | 1.59 | 1.5 | 1.79 | 1.54 | - | 1.09 |
| hollow_warden | 2 | 1 | 2 | 0.91 | - | 0.67 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 1.9 | 3 | 2.47 | 2.52 | - | 2.85 |
| most start rooms awake at once | 1.01 | 1.5 | 1.32 | 1.29 | - | 1.03 |
| most woken in one tick | 1.8 | 2.5 | 2.31 | 2.3 | - | 2.68 |
| woken in the game | 12.88 | 14.5 | 15.29 | 14.03 | - | 10.13 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.59 | 6 | 7.79 | 5.78 | - | 4.69 |
| hit points gained | 25.05 | 16.5 | 45.15 | 34.47 | - | 30.15 |
| hit points of potions wasted at full health | 3.67 | 3.5 | 0.77 | 0.41 | - | - |
| potions dropped | 5.59 | 4 | 5.79 | 4.14 | - | 3.18 |
| potions drunk | 2.87 | 2 | 4.59 | 3.49 | - | 3.02 |
| potions left on the floor at the end | 2.71 | 2 | 1.19 | 0.65 | - | 0.17 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 10.13 | 9.42 | 11.62 | 10.38 | - | 6.93 |
| room 1 | 6.87 | 6.88 | 7.88 | 7.89 | - | 8.26 |
| room 2 | 3.57 | 3.57 | 3.43 | 3.43 | - | 3.43 |
| room 3 | 5.62 | 4.53 | 5.72 | 5.58 | - | 7.12 |
| room 4 | 14.58 | 15.07 | 15.95 | 13.56 | - | 13.43 |
| room 5 | 9.04 | 10.55 | 16.67 | 14.75 | - | 10.59 |
| room 6 | 8.65 | 9.77 | 14.8 | 13.67 | - | 12.78 |
| room 7 | 10.8 | 4.1 | 12.36 | 7.92 | - | 3.79 |
| room 8 | 16.74 | 10.65 | 23.51 | 15.72 | - | 3.51 |
| room 9 | 11.72 | 7.75 | 12.5 | 5.16 | - | 0.03 |
| **the game** |  |  |  |  |  |  |
| hit points left | 20.05 | - | 14.28 | - | - | - |
| seconds | 97.72 | 82.28 | 124.44 | 98.05 | - | 69.87 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.52 | 2 | 1.06 | 1.48 | - | 0.54 |
| warned blows that landed with no walk order | 3.88 | 4.5 | 5.27 | 5.45 | - | 4.07 |
| warnings followed by a walk order | 4.57 | 8 | 6.3 | 5.37 | - | 3.35 |
| warnings given | 10.1 | 13.5 | 13.89 | 12.61 | - | 7.92 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 18.21 | 21 | 20.95 | 19.3 | - | 13.31 |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 1 | 1 | 1 | 0.64 | - | 0.51 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the fire staff in hand | 45.41 | 38.98 | 52.25 | 44.28 | - | 28.85 |
| seconds with the sword in hand | 52.31 | 43.3 | 72.19 | 53.77 | - | 41.02 |

## expert

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 1000 | 0 | 999 | 1 | 831 | 169 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.03 | - | 0.02 | - | 0.05 | 0.04 |
| standing between swings or throws | 2.26 | - | 3.21 | 3 | 5.62 | 6 |
| standing ready | 0.01 | - | 0.01 | - | 0.01 | 0.01 |
| walking | 0.12 | - | 0.19 | 6 | 1.48 | 2.13 |
| winding up a fireball | 0.11 | - | 0.13 | 2 | 0.34 | 0.65 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 6.52 | - | 8.15 | 5 | 9.21 | 6.26 |
| OpenChest | 5.07 | - | 5.19 | 1 | 4.29 | 1.18 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 40.81 | - | 56.36 | 35 | 62.95 | 36.57 |
| MoveTo | 101.5 | - | 113.17 | 59 | 108.44 | 46.33 |
| OpenChest | 48.75 | - | 45.46 | 26 | 36.87 | 25.83 |
| SelectWeapon | 9.74 | - | 11.82 | 9 | 17.95 | 12.74 |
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
| fireballs that hit a wall | 0.87 | - | 0.95 | - | 1.64 | 0.76 |
| fireballs that hurt nothing | 0.87 | - | 0.95 | - | 1.64 | 0.76 |
| fireballs wound up | 27.41 | - | 30.74 | 24 | 34.04 | 20.61 |
| sword swings | 11.18 | - | 19.36 | 12 | 31.35 | 19.01 |
| wind-ups cancelled by walking | 4.31 | - | 4.12 | 12 | 4.43 | 3.09 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 139.26 | - | 181.9 | 91 | 207.79 | 124.37 |
| sword | 35.73 | - | 66.05 | 47 | 113.28 | 68.04 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 5.14 | - | 8.78 | 19 | 26.62 | 28.15 |
| cinder_shade | 0.97 | - | 1.59 | 8 | 2.92 | 6.62 |
| gnashing_coffer | 0.35 | - | 0.49 | 13 | 0.53 | 1.85 |
| hollow_warden | 0.24 | - | 0.89 | - | 0.96 | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.09 | - | 0.41 | - | 0.31 | - |
| doorways from room 5 | 0.73 | - | 1.75 | - | 0.21 | 0.59 |
| doorways from room 7 | 0 | - | - | - | - | 0.14 |
| doorways from room 8 | 0.37 | - | 0.01 | 4 | 0.03 | 0.39 |
| doorways from room 9 | 0.01 | - | - | - | 0.01 | - |
| room 1 from room 2 | - | - | - | - | 1.45 | 2.12 |
| room 3 from room 3 | 0.34 | - | 0.37 | 4 | 0.44 | 1.18 |
| room 3 from room 5 | 1.3 | - | 3.39 | 6 | 8.97 | 10.57 |
| room 4 from room 4 | 0.01 | - | 0.06 | - | 0.13 | - |
| room 4 from room 7 | - | - | - | - | 0.31 | - |
| room 4 from room 9 | 0.05 | - | 0.33 | - | - | - |
| room 5 from room 5 | - | - | - | - | 1.57 | 1.57 |
| room 5 from room 8 | 0.01 | - | - | - | 0.16 | - |
| room 5 from room 9 | 0.02 | - | - | - | 0.19 | 0.43 |
| room 6 from room 5 | 0.91 | - | 0.32 | - | 0.11 | 0.27 |
| room 6 from room 6 | 0.24 | - | 0.29 | - | 0.38 | 1.24 |
| room 6 from room 8 | 0.01 | - | - | - | 0.09 | - |
| room 6 from room 9 | - | - | - | - | 0.62 | - |
| room 7 from room 7 | 0.11 | - | 0.26 | 26 | 1.02 | 1.43 |
| room 7 from room 8 | 0.04 | - | 0.01 | - | 0.02 | 0.09 |
| room 7 from room 9 | 0.02 | - | 0.01 | - | - | - |
| room 8 from room 7 | - | - | 0.03 | - | 0.57 | 1.57 |
| room 8 from room 8 | 2.15 | - | 4.02 | - | 11.65 | 15 |
| room 8 from room 9 | 0.03 | - | 0.01 | - | - | - |
| room 9 from room 8 | 0.02 | - | - | - | - | - |
| room 9 from room 9 | 0.24 | - | 0.47 | - | 2.8 | 0.01 |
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
| hit points gained | 5.82 | - | 11 | 10 | 25.63 | 6.61 |
| hit points of potions wasted at full health | 7.41 | - | 8.13 | - | 3.18 | 0.02 |
| potions dropped | 5.5 | - | 5.76 | 1 | 5.04 | 1.12 |
| potions drunk | 1.32 | - | 1.91 | 1 | 2.88 | 0.66 |
| potions left on the floor at the end | 4.18 | - | 3.85 | - | 2.16 | 0.46 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.67 | - | 7.92 | 1.67 | 8.4 | 2.33 |
| room 1 | 5.73 | - | 5.7 | 5.7 | 6.07 | 6.24 |
| room 2 | 6.58 | - | 6.96 | 6.93 | 7.08 | 7.08 |
| room 3 | 8.34 | - | 7.86 | 8.1 | 10.67 | 9.83 |
| room 4 | 7.03 | - | 6.15 | - | 5.44 | - |
| room 5 | 12.41 | - | 14.5 | 6.53 | 18.06 | 8.64 |
| room 6 | 11.74 | - | 12.68 | 6.43 | 16.35 | 7.53 |
| room 7 | 10.16 | - | 12.74 | 11.5 | 9.52 | 1.52 |
| room 8 | 16.69 | - | 20.88 | 7.77 | 22.35 | 12.98 |
| room 9 | 8.65 | - | 9.34 | - | 11.01 | 0.02 |
| **the game** |  |  |  |  |  |  |
| hit points left | 29.13 | - | 29.25 | - | 24.6 | - |
| seconds | 94.01 | - | 104.74 | 54.63 | 114.95 | 56.17 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.07 | - | 0.12 | 2 | 0.26 | 0.74 |
| warned blows that landed with no walk order | 0.38 | - | 0.48 | 3 | 0.49 | 0.96 |
| warnings followed by a walk order | 8 | - | 10.34 | 18 | 16.43 | 11.92 |
| warnings given | 9.07 | - | 11.94 | 22 | 17.84 | 13.6 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 9.74 | - | 11.82 | 9 | 17.95 | 12.74 |
| games the fire staff was found | 1 | - | 1 | 1 | 1 | 1 |
| games the instant cast was found | 0.97 | - | 1 | - | 0.69 | - |
| seconds until it was found, over all games | 1.6 | - | 1.6 | 1.6 | 1.6 | 1.6 |
| seconds with the fire staff in hand | 62.98 | - | 69.03 | 40.5 | 72.49 | 37.64 |
| seconds with the sword in hand | 31.03 | - | 35.71 | 14.13 | 42.46 | 18.53 |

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
| games | 679 | 321 | 92 | 908 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.06 | 0.06 | 0.04 | 0.01 | - | 0.01 |
| standing between swings or throws | 1.62 | 1.56 | 1.76 | 0.65 | - | 0.58 |
| standing ready | 0.17 | 0.18 | 0.09 | 0.05 | - | 0.09 |
| walking | 2.96 | 4.1 | 3.23 | 2.28 | - | 0.38 |
| winding up a fireball | 11.23 | 12.45 | 12.97 | 12.03 | - | 5.91 |
| **commands refused, a game** |  |  |  |  |  |  |
| OpenChest | 6.18 | 4.71 | 6.27 | 3.87 | - | 1.87 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 61.26 | 52 | 73.28 | 39.56 | - | 13.4 |
| InstantCast | 2.62 | 1.29 | 6.68 | 0.56 | - | - |
| MoveTo | 167.68 | 116.89 | 199.08 | 95.04 | - | 29.53 |
| OpenChest | 22.85 | 19.83 | 23.29 | 17.93 | - | 14.05 |
| SelectWeapon | 1 | 1 | 1 | 1 | - | 1 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.62 | - | 0.66 | - | 0.09 |
| cinder_shade | - | 0.42 | - | 0.2 | - | 0.09 |
| gnashing_coffer | - | 0.24 | - | 0.31 | - | 0.81 |
| hollow_warden | - | 0.13 | - | 0.03 | - | - |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.84 | - | 0.74 | - | 0.09 |
| cinder_shade | - | 0.44 | - | 0.17 | - | 0.17 |
| gnashing_coffer | - | 0.21 | - | 0.29 | - | 0.81 |
| hollow_warden | - | 0.09 | - | 0.01 | - | - |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.42 | - | 1.2 | - | 0.99 |
| start rooms they came from | - | 1.2 | - | 1.08 | - | 0.98 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.52 | - | 0.6 | - | 0.09 |
| cinder_shade | - | 0.27 | - | 0.11 | - | 0.1 |
| gnashing_coffer | - | 0.14 | - | 0.28 | - | 0.81 |
| hollow_warden | - | 0.06 | - | 0.01 | - | - |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | 0.02 | - | 0.01 | - | 0.03 |
| room 1 | - | - | - | - | - | 0.07 |
| room 3 | - | 0 | - | 0.2 | - | 0.66 |
| room 4 | - | 0.01 | - | 0.02 | - | - |
| room 5 | - | 0.05 | - | 0.23 | - | 0.01 |
| room 6 | - | 0.02 | - | 0.06 | - | 0.23 |
| room 7 | - | 0.18 | - | 0.08 | - | - |
| room 8 | - | 0.37 | - | 0.33 | - | 0 |
| room 9 | - | 0.35 | - | 0.07 | - | - |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 0.06 | 0.07 | 0.04 | 0.01 | - | - |
| fireballs that hurt nothing | 31.56 | 28.12 | 39.72 | 21.92 | - | 5.89 |
| fireballs wound up | 61.26 | 52 | 73.28 | 39.56 | - | 13.4 |
| instant casts | 2.62 | 1.29 | 6.68 | 0.56 | - | - |
| wind-ups cancelled by walking | 3.03 | 3.03 | 3.86 | 2.25 | - | 1.19 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 172 | 128.54 | 230.78 | 101.29 | - | 35.86 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 29.7 | 34.34 | 38.59 | 33.2 | - | 17.62 |
| cinder_shade | 6.06 | 6.38 | 7.93 | 4.45 | - | 3.5 |
| gnashing_coffer | 7.54 | 8.17 | 13.78 | 12.73 | - | 9.34 |
| hollow_warden | 0.22 | 0.72 | 0.17 | 0.15 | - | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 3 | 0.05 | 0.05 | - | - | - | 0.14 |
| doorways from room 5 | 0.09 | 0.13 | 0.29 | 0.08 | - | - |
| doorways from room 6 | 0.01 | 0.02 | - | - | - | 0.08 |
| doorways from room 7 | 0.03 | 0.06 | 0.02 | 0.05 | - | - |
| doorways from room 8 | 0.24 | 0.6 | 0.1 | 0.14 | - | 0 |
| doorways from room 9 | 0.11 | 0.11 | 0.09 | 0.05 | - | - |
| room 1 from room 2 | 7.22 | 7.39 | 8.15 | 10.03 | - | 17.09 |
| room 1 from room 3 | - | - | - | - | - | 0.01 |
| room 1 from room 6 | - | - | - | - | - | 0.04 |
| room 2 from room 3 | - | - | - | - | - | 0.01 |
| room 2 from room 6 | - | - | - | - | - | 0.05 |
| room 3 from room 3 | 1.65 | 1.84 | 2.3 | 2.35 | - | 3.25 |
| room 3 from room 5 | 0.04 | 0.3 | - | 0.02 | - | 0 |
| room 3 from room 6 | 1.49 | 1.7 | 6.23 | 6.94 | - | 4.31 |
| room 4 from room 4 | - | - | - | 0.08 | - | - |
| room 4 from room 5 | - | 0.01 | - | - | - | - |
| room 4 from room 7 | 1.31 | 0.84 | 2.65 | 0.52 | - | - |
| room 4 from room 8 | - | 0.02 | 0.73 | 0.31 | - | - |
| room 5 from room 4 | - | - | - | 0.01 | - | - |
| room 5 from room 5 | 1.23 | 1.45 | 4.35 | 6.45 | - | 0.14 |
| room 5 from room 7 | 0.05 | 0.16 | 0.02 | 0.01 | - | - |
| room 5 from room 8 | 0.4 | 0.53 | 2.63 | 2.56 | - | 0.02 |
| room 5 from room 9 | 0.01 | 0.01 | - | - | - | - |
| room 6 from room 3 | 0.05 | 0.04 | - | 0 | - | 0.09 |
| room 6 from room 5 | 7.5 | 8.91 | 7.15 | 6.04 | - | 0.32 |
| room 6 from room 6 | 3.96 | 4 | 5.07 | 4.95 | - | 4.85 |
| room 6 from room 8 | 0.03 | 0.01 | 0.05 | 0.68 | - | - |
| room 6 from room 9 | 0.01 | - | - | 0 | - | - |
| room 7 from room 4 | - | - | 0.17 | 0.01 | - | - |
| room 7 from room 7 | 2.18 | 2.91 | 4.21 | 1.06 | - | - |
| room 7 from room 8 | 1.06 | 1.25 | 1.68 | 0.25 | - | - |
| room 7 from room 9 | 0.03 | 0.01 | 0.05 | 0 | - | - |
| room 8 from room 7 | 2.37 | 2.99 | 2.04 | 1.72 | - | - |
| room 8 from room 8 | 6.81 | 9.3 | 6.92 | 5.52 | - | 0.04 |
| room 8 from room 9 | 1.09 | 0.24 | 1.57 | 0.11 | - | - |
| room 9 from room 7 | 0.07 | 0.31 | - | 0.03 | - | - |
| room 9 from room 8 | 0.38 | 0.95 | 0.08 | 0.15 | - | - |
| room 9 from room 9 | 4.03 | 3.43 | 3.91 | 0.4 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 6.25 | 5.25 | 7.47 | 4.3 | - | 0.99 |
| cinder_shade | 2.75 | 1.66 | 3.27 | 1.38 | - | 0.84 |
| gnashing_coffer | 1.5 | 1.21 | 1.55 | 0.82 | - | 0.02 |
| hollow_warden | 2 | 1.03 | 1.97 | 0.25 | - | 0 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.55 | 3.2 | 2.6 | 2.46 | - | 1.05 |
| most start rooms awake at once | 1.47 | 1.81 | 1.54 | 1.59 | - | 1.01 |
| most woken in one tick | 1.81 | 1.78 | 2.24 | 2 | - | 1.03 |
| woken in the game | 12.51 | 11.26 | 14.26 | 8.36 | - | 2.85 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.28 | 4.7 | 7.4 | 3.57 | - | 1.06 |
| hit points gained | 32.86 | 19.61 | 43.4 | 20.54 | - | 0.45 |
| hit points of potions wasted at full health | 1.42 | 1.29 | 0.08 | 0.02 | - | - |
| potions dropped | 5.39 | 3.41 | 5.48 | 2.44 | - | 0.06 |
| potions drunk | 3.43 | 2.09 | 4.35 | 2.06 | - | 0.05 |
| potions left on the floor at the end | 1.96 | 1.32 | 1.13 | 0.39 | - | 0.01 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 8.65 | 5.82 | 8.2 | 3.25 | - | 1.02 |
| room 1 | 16.74 | 16.83 | 13.86 | 14.73 | - | 15.77 |
| room 2 | 3.19 | 3.18 | 3.23 | 3.23 | - | 3.02 |
| room 3 | 14.73 | 14.95 | 19.94 | 18.47 | - | 8.77 |
| room 4 | 15.18 | 9.5 | 17.23 | 3.28 | - | 0.02 |
| room 5 | 21 | 18.78 | 31.36 | 16.85 | - | 0.17 |
| room 6 | 24.86 | 24.6 | 25.92 | 19.05 | - | 2.06 |
| room 7 | 10.4 | 3.99 | 16.25 | 1.45 | - | - |
| room 8 | 25.22 | 13.71 | 24.96 | 6.3 | - | 0.01 |
| room 9 | 14.52 | 4 | 16.29 | 0.47 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 19.34 | - | 12.92 | - | - | - |
| seconds | 154.49 | 115.35 | 177.25 | 87.06 | - | 30.85 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.89 | 1.41 | 0.87 | 0.9 | - | 0.19 |
| warned blows that landed with no walk order | 3.11 | 3.02 | 4.04 | 2.91 | - | 2.34 |
| warnings followed by a walk order | 11.91 | 12.25 | 14.73 | 9.25 | - | 2.25 |
| warnings given | 16.29 | 16.22 | 20.78 | 12.8 | - | 4.84 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 1 | 1 | 1 | 1 | - | 1 |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 0.9 | 0.29 | 0.92 | 0.13 | - | - |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the fire staff in hand | 151.52 | 112.38 | 174.28 | 84.09 | - | 27.89 |
| seconds with the sword in hand | 2.97 | 2.97 | 2.97 | 2.97 | - | 2.97 |
