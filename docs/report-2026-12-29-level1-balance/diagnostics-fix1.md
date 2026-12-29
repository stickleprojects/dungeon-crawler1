# Balance check diagnostics, with the chest-refusal fault fixed (fix1)

**Run at hero.hp 36 and potion 12, which were not kept (30 Dec). The shipped numbers are 30 and 10.**

Scratch copy of the bots (see `experiments.md`), shipped numbers on this branch, seeds 20001 to 21000. One section a bot. For how to read the figures see the top of `diagnostics.md`.

## beginner

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 82 | 918 | 0 | 1000 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.05 | 0.06 | - | 0.07 | - | 0.06 |
| standing between swings or throws | 7 | 4.52 | - | 5.7 | - | 4.38 |
| standing ready | 0.05 | 0.04 | - | 0.01 | - | 0.01 |
| walking | 1.39 | 2.1 | - | 1.21 | - | 0.54 |
| winding up a fireball | 4.28 | 7.12 | - | 5.14 | - | 4.22 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 8.66 | 5.72 | - | 4.6 | - | 2.05 |
| OpenChest | 5.38 | 1 | - | 1 | - | 1 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 40.95 | 28.2 | - | 21.22 | - | 15.49 |
| InstantCast | 0.7 | - | - | - | - | - |
| MoveTo | 117.1 | 34.82 | - | 25.24 | - | 17.58 |
| OpenChest | 9.38 | 1 | - | 1 | - | 1 |
| SelectWeapon | 7.96 | 5.25 | - | 4.27 | - | 3.35 |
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
| fireballs that hurt nothing | 18.57 | 13.69 | - | 9.96 | - | 7.28 |
| fireballs wound up | 28.7 | 20.23 | - | 14.93 | - | 12.13 |
| instant casts | 0.7 | - | - | - | - | - |
| sword swings | 24.44 | 13.71 | - | 11.82 | - | 6.14 |
| wind-ups cancelled by walking | 0.15 | 0.2 | - | 0.13 | - | 0.09 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 71.72 | 39.58 | - | 37.05 | - | 40.45 |
| sword | 84.01 | 45.35 | - | 40.78 | - | 21.38 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 20.79 | 29.15 | - | 32.19 | - | 31.16 |
| cinder_shade | 2.93 | 3.94 | - | 3.71 | - | 4.84 |
| gnashing_coffer | 7.49 | 0.07 | - | 0.02 | - | - |
| hollow_warden | 9.09 | 2.86 | - | 0.08 | - | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.15 | 0.04 | - | - | - | - |
| doorways from room 5 | 1.01 | 0.86 | - | 1.56 | - | 1.68 |
| doorways from room 7 | 0.12 | 0.55 | - | 0.14 | - | - |
| doorways from room 8 | 0.35 | 0.2 | - | 0.17 | - | - |
| doorways from room 9 | - | 0.06 | - | 0.05 | - | - |
| room 1 from room 2 | 9.62 | 10.13 | - | 15.66 | - | 22.15 |
| room 3 from room 3 | 1.56 | 1.08 | - | 2.19 | - | 4.83 |
| room 4 from room 4 | 3.6 | 0.61 | - | 0.03 | - | - |
| room 4 from room 7 | - | 0.09 | - | - | - | - |
| room 5 from room 4 | 0.07 | 0.03 | - | - | - | - |
| room 5 from room 5 | 2.05 | 2.13 | - | 3.1 | - | 1.5 |
| room 5 from room 6 | 2.46 | - | - | - | - | - |
| room 5 from room 8 | 0.06 | 0.05 | - | 0.02 | - | - |
| room 6 from room 5 | 2.04 | 7.3 | - | 7.87 | - | 5.67 |
| room 6 from room 6 | 3.26 | - | - | - | - | - |
| room 7 from room 4 | 1.33 | 0.24 | - | 0 | - | - |
| room 7 from room 7 | 3.95 | 1.22 | - | 0.22 | - | - |
| room 7 from room 8 | - | 0.24 | - | 0.07 | - | - |
| room 8 from room 7 | 0.12 | 1.7 | - | 0.2 | - | - |
| room 8 from room 8 | 3.24 | 5.53 | - | 4.38 | - | 0.17 |
| room 8 from room 9 | 2.2 | 0.62 | - | 0.13 | - | - |
| room 9 from room 9 | 3.1 | 3.34 | - | 0.22 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 5.59 | 5.01 | - | 4.56 | - | 2.15 |
| cinder_shade | 2.26 | 2.24 | - | 1.49 | - | 1 |
| gnashing_coffer | 1.21 | 0.01 | - | - | - | - |
| hollow_warden | 2 | 0.2 | - | 0 | - | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.04 | 2.24 | - | 2.4 | - | 2.72 |
| most start rooms awake at once | 1 | 1.12 | - | 1.08 | - | 1 |
| most woken in one tick | 1.6 | 1.61 | - | 2 | - | 2.32 |
| woken in the game | 11.05 | 8.78 | - | 7.42 | - | 5.02 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 6.41 | 1.01 | - | 1 | - | 1 |
| hit points gained | 34.17 | 0.03 | - | - | - | - |
| hit points of potions wasted at full health | 6.51 | - | - | - | - | - |
| potions dropped | 4.61 | 0.01 | - | - | - | - |
| potions drunk | 3.39 | 0 | - | - | - | - |
| potions left on the floor at the end | 1.22 | 0 | - | - | - | - |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.84 | 4.16 | - | 2.48 | - | 1.11 |
| room 1 | 16.63 | 16.73 | - | 16.73 | - | 16.83 |
| room 2 | 3.15 | 3.14 | - | 3.23 | - | 3.23 |
| room 3 | 6.9 | 6.36 | - | 6.63 | - | 7.5 |
| room 4 | 6.65 | 0.52 | - | 0.01 | - | - |
| room 5 | 14.62 | 4.37 | - | 3.49 | - | 0.65 |
| room 6 | 16.66 | 11.35 | - | 10.98 | - | 7.75 |
| room 7 | 14.01 | 2.32 | - | 0.25 | - | - |
| room 8 | 15.09 | 10.38 | - | 4.44 | - | 0.1 |
| room 9 | 11.24 | 2.89 | - | 0.18 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 29.88 | 0 | - | - | - | - |
| seconds | 111.78 | 62.23 | - | 48.43 | - | 37.17 |
| **time out: the last 30 s** |  |  |  |  |  |  |
| different tiles stood on | - | 0 | - | - | - | - |
| monsters left alive | - | 0 | - | - | - | - |
| **time out: where he stood** |  |  |  |  |  |  |
| room 8 | - | 0 | - | - | - | - |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.15 | 0.34 | - | 0.19 | - | 0.18 |
| warned blows that landed with no walk order | 4.1 | 1.61 | - | 0.85 | - | 0.79 |
| warnings followed by a walk order | 4.79 | 1.47 | - | 0.91 | - | 0.66 |
| warnings given | 12.28 | 6 | - | 3.79 | - | 2.32 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 7.96 | 5.25 | - | 4.27 | - | 3.35 |
| games the fire staff was found | 1 | 1 | - | 1 | - | 1 |
| games the instant cast was found | 0.8 | - | - | - | - | - |
| seconds until it was found, over all games | 2.1 | 2.1 | - | 2.1 | - | 2.1 |
| seconds with the fire staff in hand | 51.26 | 31.58 | - | 23.84 | - | 20.62 |
| seconds with the sword in hand | 60.52 | 30.65 | - | 24.59 | - | 16.54 |

## regular

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 1000 | 0 | 960 | 40 | 3 | 997 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.06 | - | 0.06 | 0.07 | 0.22 | 0.05 |
| standing between swings or throws | 10.46 | - | 14.13 | 14.48 | 16.33 | 13.4 |
| standing ready | - | - | 0.01 | 0.03 | - | 0.01 |
| walking | 0.46 | - | 1.2 | 1.85 | 2 | 0.64 |
| winding up a fireball | 0.11 | - | 0.47 | 0.48 | 0.33 | 0.64 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 10.05 | - | 11.68 | 10.13 | 12.33 | 8.12 |
| OpenChest | 6.59 | - | 6.79 | 6.13 | 7 | 5.06 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 47.21 | - | 55.58 | 50.65 | 72.33 | 40.92 |
| MoveTo | 74.44 | - | 118.94 | 88.55 | 146.67 | 70.51 |
| OpenChest | 19.29 | - | 22.67 | 19.18 | 29.33 | 21.68 |
| SelectWeapon | 18.17 | - | 21.21 | 20.3 | 24.67 | 15.82 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | 0.18 | - | 0.34 |
| cinder_shade | - | - | - | 0.08 | - | 0.11 |
| gnashing_coffer | - | - | - | - | - | 0.36 |
| hollow_warden | - | - | - | 0.8 | - | 0.2 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | - | - | 0.2 | - | 0.57 |
| cinder_shade | - | - | - | 0.1 | - | 0.15 |
| gnashing_coffer | - | - | - | 0.15 | - | 0.37 |
| hollow_warden | - | - | - | 0.8 | - | 0.2 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | - | - | 1.05 | - | 1.01 |
| start rooms they came from | - | - | - | 1.03 | - | 1 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | 0.15 | - | 0.33 |
| cinder_shade | - | - | - | 0.08 | - | 0.11 |
| gnashing_coffer | - | - | - | - | - | 0.36 |
| hollow_warden | - | - | - | 0.78 | - | 0.2 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | 0.05 | - | 0.02 |
| room 4 | - | - | - | 0.05 | - | 0.17 |
| room 7 | - | - | - | 0.13 | - | 0.42 |
| room 8 | - | - | - | 0.03 | - | 0.33 |
| room 9 | - | - | - | 0.75 | - | 0.06 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hurt nothing | 13.92 | - | 15.12 | 14.38 | 15.67 | 10.46 |
| fireballs wound up | 29.69 | - | 33.09 | 30.65 | 37.67 | 24.45 |
| sword swings | 24.93 | - | 37.91 | 34.83 | 55.67 | 31.91 |
| wind-ups cancelled by walking | 2.1 | - | 2.63 | 2.23 | 4 | 1.84 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 93.91 | - | 113.73 | 103.63 | 143.33 | 100.54 |
| sword | 82.45 | - | 134.05 | 121.88 | 206.67 | 114.2 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 16.73 | - | 27.21 | 28.18 | 44 | 35.69 |
| cinder_shade | 5.19 | - | 9.1 | 11.3 | 11 | 8.21 |
| gnashing_coffer | 6.49 | - | 13.14 | 12.1 | 25.33 | 17.26 |
| hollow_warden | 6.41 | - | 15.35 | 21.95 | 10.67 | 11.78 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 2 | 2.48 | - | - | - | - | - |
| doorways from room 3 | 0.43 | - | 0.54 | 0.65 | - | 0.05 |
| doorways from room 5 | 3.19 | - | 5.33 | 5.3 | 4.67 | 9.04 |
| doorways from room 7 | 1.58 | - | 2.06 | 2.35 | - | 0.22 |
| doorways from room 8 | 0 | - | 1.34 | 1.3 | 8 | 5.03 |
| doorways from room 9 | - | - | 0.59 | 0.4 | - | 0.01 |
| room 1 from room 2 | - | - | 3.02 | 3.1 | 6.33 | 5.81 |
| room 3 from room 3 | 1.33 | - | 1.82 | 2.18 | 4 | 3.88 |
| room 4 from room 4 | 2.79 | - | 5.45 | 10.1 | - | 11.33 |
| room 4 from room 7 | - | - | - | - | 3 | 2.05 |
| room 5 from room 5 | 2.01 | - | 2.71 | 3.18 | 5 | 5.54 |
| room 5 from room 7 | 0.04 | - | - | - | - | - |
| room 5 from room 9 | - | - | 0 | 0.13 | - | - |
| room 6 from room 3 | 0.09 | - | 0.37 | 0.43 | - | - |
| room 6 from room 6 | 4.12 | - | 6.94 | 7.23 | 13.67 | 12.99 |
| room 6 from room 8 | - | - | 0.01 | 0.13 | - | - |
| room 7 from room 7 | 2.76 | - | 8.13 | 6.45 | 19 | 5.95 |
| room 7 from room 8 | 0.98 | - | 0.98 | 1.7 | - | 0.39 |
| room 8 from room 7 | - | - | 1.54 | 1.8 | - | 2.96 |
| room 8 from room 8 | 5.77 | - | 9.22 | 10.13 | 13 | 6.75 |
| room 8 from room 9 | 1.1 | - | 1.92 | 1.93 | - | 0.23 |
| room 9 from room 8 | - | - | 0.01 | 0.08 | - | - |
| room 9 from room 9 | 6.17 | - | 12.81 | 15 | 14.33 | 0.72 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.49 | - | 8.26 | 7.98 | 10 | 7.05 |
| cinder_shade | 2.81 | - | 3.4 | 3.18 | 4 | 1.94 |
| gnashing_coffer | 1.59 | - | 1.79 | 1.6 | 2 | 1.14 |
| hollow_warden | 2 | - | 2 | 0.95 | 2 | 0.84 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 1.88 | - | 2.47 | 2.58 | 3 | 2.94 |
| most start rooms awake at once | 1 | - | 1.3 | 1.33 | 1 | 1.09 |
| most woken in one tick | 1.8 | - | 2.31 | 2.28 | 3 | 2.76 |
| woken in the game | 12.88 | - | 15.46 | 14.8 | 18 | 12.07 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.59 | - | 7.79 | 6.13 | 8 | 4.7 |
| hit points gained | 23.33 | - | 49.67 | 37.53 | 60 | 36.94 |
| hit points of potions wasted at full health | 6.8 | - | 1.77 | 0.88 | - | 0 |
| potions dropped | 5.59 | - | 5.79 | 4.35 | 6 | 3.29 |
| potions drunk | 2.51 | - | 4.29 | 3.2 | 5 | 3.08 |
| potions left on the floor at the end | 3.08 | - | 1.5 | 1.15 | 1 | 0.21 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 9.73 | - | 11.49 | 9.62 | 10.74 | 8.32 |
| room 1 | 6.87 | - | 7.88 | 7.89 | 8.27 | 8.26 |
| room 2 | 3.57 | - | 3.43 | 3.43 | 3.43 | 3.43 |
| room 3 | 5.62 | - | 5.69 | 5.52 | 7.87 | 7.11 |
| room 4 | 14.49 | - | 15.88 | 15.36 | 21.99 | 13.67 |
| room 5 | 7.66 | - | 15.4 | 14.08 | 16.16 | 13.61 |
| room 6 | 8.1 | - | 13.68 | 12.22 | 15.42 | 14.95 |
| room 7 | 10.64 | - | 12.54 | 9.93 | 13.71 | 3.54 |
| room 8 | 15.48 | - | 23.53 | 16.9 | 23.83 | 9.31 |
| room 9 | 11.67 | - | 12.7 | 6.77 | 13.56 | 0.41 |
| **the game** |  |  |  |  |  |  |
| hit points left | 24.51 | - | 20.86 | - | 5 | - |
| seconds | 93.81 | - | 122.21 | 101.72 | 134.98 | 82.63 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.51 | - | 1.27 | 2.08 | 2 | 0.68 |
| warned blows that landed with no walk order | 3.85 | - | 5.45 | 5.65 | 5.33 | 4.94 |
| warnings followed by a walk order | 4.47 | - | 6.31 | 6.18 | 12.33 | 4.5 |
| warnings given | 9.99 | - | 14.08 | 13.85 | 18.67 | 10.19 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 18.17 | - | 21.21 | 20.3 | 24.67 | 15.82 |
| games the fire staff was found | 1 | - | 1 | 1 | 1 | 1 |
| games the instant cast was found | 1 | - | 1 | 0.78 | 1 | 0.41 |
| seconds until it was found, over all games | 1.77 | - | 1.77 | 1.77 | 1.77 | 1.77 |
| seconds with the fire staff in hand | 44.51 | - | 51.56 | 46.65 | 56.08 | 34.17 |
| seconds with the sword in hand | 49.3 | - | 70.65 | 55.07 | 78.9 | 48.46 |

## expert

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 1000 | 0 | 999 | 1 | 943 | 57 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.03 | - | 0.02 | - | 0.05 | 0.05 |
| standing between swings or throws | 2.26 | - | 3.21 | 4 | 5.83 | 6.39 |
| standing ready | 0.01 | - | 0.01 | - | 0.01 | - |
| walking | 0.12 | - | 0.19 | 6 | 1.6 | 2.33 |
| winding up a fireball | 0.11 | - | 0.13 | 3 | 0.36 | 1.11 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 6.52 | - | 8.15 | 6 | 9.32 | 6.4 |
| OpenChest | 5.07 | - | 5.19 | 1 | 4.15 | 1.16 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 40.81 | - | 56.37 | 39 | 62.35 | 40.51 |
| MoveTo | 101.53 | - | 113.2 | 62 | 105.86 | 52.07 |
| OpenChest | 48.76 | - | 45.48 | 26 | 35.65 | 26.44 |
| SelectWeapon | 9.74 | - | 11.82 | 10 | 17.9 | 15.11 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | - | - | 1 | - | 0.68 |
| cinder_shade | - | - | - | - | - | 0.44 |
| gnashing_coffer | - | - | - | - | - | 0.23 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | - | - | 1 | - | 0.88 |
| cinder_shade | - | - | - | - | - | 0.4 |
| gnashing_coffer | - | - | - | 1 | - | 0.18 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | - | - | 1 | - | 1.35 |
| start rooms they came from | - | - | - | 1 | - | 0.98 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | - | - | 1 | - | 0.61 |
| cinder_shade | - | - | - | - | - | 0.28 |
| gnashing_coffer | - | - | - | - | - | 0.11 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | - | - | 0.05 |
| room 7 | - | - | - | 1 | - | 0.46 |
| room 8 | - | - | - | - | - | 0.49 |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 0.87 | - | 0.95 | - | 1.66 | 0.72 |
| fireballs that hurt nothing | 0.87 | - | 0.95 | - | 1.66 | 0.72 |
| fireballs wound up | 27.42 | - | 30.74 | 26 | 33.75 | 22.28 |
| sword swings | 11.19 | - | 19.36 | 15 | 31.29 | 18.79 |
| wind-ups cancelled by walking | 4.31 | - | 4.12 | 14 | 4.3 | 3.95 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 139.29 | - | 181.92 | 91 | 205.89 | 132.25 |
| sword | 35.74 | - | 66.06 | 58 | 113.03 | 66.54 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 5.13 | - | 8.78 | 20 | 27.58 | 30.98 |
| cinder_shade | 0.97 | - | 1.59 | 8 | 3.43 | 7.65 |
| gnashing_coffer | 0.35 | - | 0.49 | 18 | 0.74 | 2.16 |
| hollow_warden | 0.24 | - | 0.89 | - | 0.89 | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 4 | 0.09 | - | 0.41 | - | 0.28 | - |
| doorways from room 5 | 0.73 | - | 1.75 | - | 0.26 | 0.49 |
| doorways from room 7 | 0 | - | - | - | 0.02 | 0.53 |
| doorways from room 8 | 0.37 | - | 0.01 | 4 | 0.04 | 0.95 |
| doorways from room 9 | 0.01 | - | - | - | 0 | - |
| room 1 from room 2 | - | - | - | - | 1.51 | 2.4 |
| room 3 from room 3 | 0.34 | - | 0.37 | 4 | 0.53 | 1.16 |
| room 3 from room 5 | 1.3 | - | 3.39 | 6 | 9.19 | 9.98 |
| room 4 from room 4 | 0.01 | - | 0.06 | - | 0.12 | - |
| room 4 from room 7 | - | - | - | - | 0.3 | - |
| room 4 from room 9 | 0.05 | - | 0.34 | - | - | - |
| room 5 from room 5 | - | - | - | - | 1.57 | 1.67 |
| room 5 from room 8 | 0.01 | - | - | - | 0.08 | - |
| room 5 from room 9 | 0.02 | - | - | - | 0.2 | 0.74 |
| room 6 from room 5 | 0.91 | - | 0.32 | - | 0.13 | 0.18 |
| room 6 from room 6 | 0.24 | - | 0.29 | - | 0.51 | 0.81 |
| room 6 from room 8 | 0.01 | - | - | - | 0.07 | - |
| room 6 from room 9 | - | - | - | - | 0.64 | - |
| room 7 from room 7 | 0.11 | - | 0.26 | 32 | 1.24 | 3.67 |
| room 7 from room 8 | 0.04 | - | 0.01 | - | 0.03 | 0.33 |
| room 7 from room 9 | 0.02 | - | 0.01 | - | - | - |
| room 8 from room 7 | - | - | 0.03 | - | 0.74 | 2.61 |
| room 8 from room 8 | 2.15 | - | 4.02 | - | 12.35 | 15.21 |
| room 8 from room 9 | 0.03 | - | 0.01 | - | - | - |
| room 9 from room 8 | 0.02 | - | - | - | - | - |
| room 9 from room 9 | 0.23 | - | 0.47 | - | 2.83 | 0.07 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.46 | - | 8.28 | 5 | 9.53 | 7.37 |
| cinder_shade | 2.8 | - | 3.41 | 2 | 4 | 2.77 |
| gnashing_coffer | 1.57 | - | 1.78 | 2 | 1.66 | 1.26 |
| hollow_warden | 1.98 | - | 2 | - | 1.66 | - |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.88 | - | 3.45 | 4 | 4 | 4.05 |
| most start rooms awake at once | 1.97 | - | 2 | 2 | 2 | 2 |
| most woken in one tick | 1.88 | - | 2.45 | 2 | 3 | 3 |
| woken in the game | 12.81 | - | 15.48 | 12 | 16.85 | 13.56 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.48 | - | 7.77 | 3 | 6.59 | 2.26 |
| hit points gained | 5.83 | - | 11.05 | 10 | 26.56 | 4.79 |
| hit points of potions wasted at full health | 9.93 | - | 11.44 | 2 | 4.62 | 0.05 |
| potions dropped | 5.5 | - | 5.77 | 2 | 4.94 | 1.26 |
| potions drunk | 1.31 | - | 1.87 | 1 | 2.6 | 0.4 |
| potions left on the floor at the end | 4.19 | - | 3.89 | 1 | 2.34 | 0.86 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 6.67 | - | 7.92 | 1.67 | 8.25 | 2.57 |
| room 1 | 5.73 | - | 5.7 | 5.7 | 6.08 | 6.31 |
| room 2 | 6.58 | - | 6.96 | 6.93 | 7.08 | 7.09 |
| room 3 | 8.34 | - | 7.86 | 8.1 | 10.54 | 10.32 |
| room 4 | 7.03 | - | 6.16 | - | 5.05 | - |
| room 5 | 12.41 | - | 14.49 | 6.53 | 17.82 | 9 |
| room 6 | 11.74 | - | 12.68 | 6.43 | 16.1 | 7.74 |
| room 7 | 10.18 | - | 12.74 | 14.33 | 9.4 | 3.22 |
| room 8 | 16.69 | - | 20.87 | 7.77 | 22.56 | 12.79 |
| room 9 | 8.65 | - | 9.34 | - | 11.02 | 0.03 |
| **the game** |  |  |  |  |  |  |
| hit points left | 35.14 | - | 35.3 | - | 29.91 | - |
| seconds | 94.01 | - | 104.73 | 57.47 | 113.9 | 59.08 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 0.07 | - | 0.12 | 2 | 0.31 | 0.89 |
| warned blows that landed with no walk order | 0.38 | - | 0.48 | 4 | 0.56 | 1.07 |
| warnings followed by a walk order | 8 | - | 10.34 | 19 | 16.33 | 14.07 |
| warnings given | 9.06 | - | 11.94 | 25 | 17.81 | 15.98 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 9.74 | - | 11.82 | 10 | 17.9 | 15.11 |
| games the fire staff was found | 1 | - | 1 | 1 | 1 | 1 |
| games the instant cast was found | 0.98 | - | 1 | - | 0.65 | - |
| seconds until it was found, over all games | 1.6 | - | 1.6 | 1.6 | 1.6 | 1.6 |
| seconds with the fire staff in hand | 62.97 | - | 69.06 | 42.2 | 71.59 | 38.88 |
| seconds with the sword in hand | 31.04 | - | 35.67 | 15.27 | 42.3 | 20.2 |

## sword_only

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 883 | 117 | 418 | 582 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0 | - | 0 | 0 | - | 0 |
| standing between swings or throws | 10.07 | 10.94 | 14.17 | 14.13 | - | 11.75 |
| standing ready | - | - | - | 0 | - | - |
| walking | 2.82 | 4.37 | 3.55 | 4.25 | - | 0.51 |
| **commands refused, a game** |  |  |  |  |  |  |
| Attack | 12.65 | 11.37 | 14.98 | 12.78 | - | 5.39 |
| OpenChest | 6.58 | 6.37 | 6.81 | 6.3 | - | 4.43 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 37.41 | 39.65 | 45.78 | 40.81 | - | 15.28 |
| MoveTo | 90.85 | 70.03 | 122.95 | 87.92 | - | 24.97 |
| OpenChest | 15.32 | 13.04 | 17.36 | 14.62 | - | 9.46 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.07 | - | 0.19 | - | 1.18 |
| cinder_shade | - | 0.68 | - | 0.46 | - | 0.09 |
| gnashing_coffer | - | - | - | 0.01 | - | 0.01 |
| hollow_warden | - | 0.8 | - | 0.75 | - | 0.02 |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.42 | - | 0.48 | - | 2.5 |
| cinder_shade | - | 0.59 | - | 0.51 | - | 0.09 |
| gnashing_coffer | - | 0.01 | - | 0.02 | - | 0.01 |
| hollow_warden | - | 0.84 | - | 0.71 | - | 0.02 |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.56 | - | 1.41 | - | 1.31 |
| start rooms they came from | - | 0.99 | - | 1 | - | 1 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.06 | - | 0.14 | - | 0.92 |
| cinder_shade | - | 0.32 | - | 0.26 | - | 0.05 |
| gnashing_coffer | - | - | - | 0.01 | - | 0.01 |
| hollow_warden | - | 0.62 | - | 0.58 | - | 0.02 |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | - | - | - | - | 0 |
| room 4 | - | - | - | 0.01 | - | 0.01 |
| room 5 | - | - | - | 0.06 | - | 0.8 |
| room 7 | - | 0.01 | - | 0.03 | - | 0.09 |
| room 8 | - | 0.03 | - | 0.09 | - | 0.09 |
| room 9 | - | 0.97 | - | 0.82 | - | 0.02 |
| **his attacks, a game** |  |  |  |  |  |  |
| sword swings | 49.33 | 46.59 | 66.49 | 57.06 | - | 31.23 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| sword | 175.66 | 166.72 | 244.05 | 208.41 | - | 116.24 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 17.65 | 20 | 28.94 | 30.03 | - | 34.07 |
| cinder_shade | 5.55 | 6.47 | 12.44 | 12.77 | - | 4.82 |
| gnashing_coffer | 6.44 | 5.87 | 12.01 | 11.53 | - | 14.45 |
| hollow_warden | 15.25 | 22.35 | 21.09 | 21.52 | - | 1.55 |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 7 | 0.01 | - | 0 | 0 | - | - |
| doorways from room 8 | 0 | - | - | 0.01 | - | 0.01 |
| doorways from room 9 | - | - | 0.01 | - | - | 0.01 |
| room 2 from room 2 | 2.47 | 2.52 | 3.03 | 3.02 | - | 4.8 |
| room 3 from room 3 | 0.74 | 0.68 | 3.77 | 3.92 | - | 3.91 |
| room 4 from room 4 | 8.4 | 8.44 | 12.34 | 10.88 | - | 1.5 |
| room 4 from room 8 | 0 | - | - | - | - | - |
| room 5 from room 5 | 7.35 | 7.24 | 13.33 | 14.57 | - | 25.97 |
| room 5 from room 8 | - | - | 0.01 | 0.01 | - | - |
| room 5 from room 9 | - | - | 0.02 | 0.01 | - | - |
| room 6 from room 6 | 4.05 | 4 | 6.67 | 7.15 | - | 12.94 |
| room 7 from room 7 | 5.35 | 5.17 | 10.22 | 8.78 | - | 3.65 |
| room 7 from room 8 | 0.06 | 0.03 | 0.06 | 0.21 | - | 0.01 |
| room 8 from room 7 | - | - | 0.01 | 0.02 | - | - |
| room 8 from room 8 | 5.37 | 5.35 | 9.47 | 10.24 | - | 2.01 |
| room 8 from room 9 | 0 | - | 0.09 | 0.02 | - | - |
| room 9 from room 8 | 0.01 | - | 0.1 | 0.09 | - | 0 |
| room 9 from room 9 | 11.06 | 21.26 | 15.34 | 16.93 | - | 0.09 |
| **kills** |  |  |  |  |  |  |
| banshee | 6.45 | 6.66 | 8.09 | 7.7 | - | 3.23 |
| cinder_shade | 2.76 | 2.24 | 3.2 | 2.56 | - | 1.09 |
| gnashing_coffer | 1.6 | 1.47 | 1.83 | 1.65 | - | 1.11 |
| hollow_warden | 2 | 1.16 | 2 | 0.97 | - | 0.2 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.46 | 2.89 | 2.76 | 2.98 | - | 3.04 |
| most start rooms awake at once | 1.06 | 1.07 | 1.11 | 1.16 | - | 1.01 |
| most woken in one tick | 1 | 1 | 1 | 1 | - | 1 |
| woken in the game | 12.81 | 13.41 | 15.12 | 14.66 | - | 7.41 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.6 | 6.42 | 7.82 | 6.35 | - | 4.42 |
| hit points gained | 32.63 | 18.69 | 54 | 39.86 | - | 18.9 |
| hit points of potions wasted at full health | 5.64 | 5.41 | 1.52 | 1.24 | - | 0.01 |
| potions dropped | 5.6 | 4.43 | 5.82 | 4.48 | - | 3.22 |
| potions drunk | 3.19 | 2.01 | 4.63 | 3.42 | - | 1.58 |
| potions left on the floor at the end | 2.41 | 2.42 | 1.2 | 1.05 | - | 1.65 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 3.99 | 2.94 | 4.89 | 3.59 | - | 1.36 |
| room 1 | 3.07 | 3.07 | 3.07 | 3.07 | - | 3.07 |
| room 2 | 4.11 | 4.11 | 4.3 | 4.28 | - | 4.56 |
| room 3 | 8.9 | 8.56 | 9.69 | 9.7 | - | 10 |
| room 4 | 8.81 | 8.9 | 10.39 | 8.8 | - | 1.95 |
| room 5 | 10.1 | 8.3 | 16.24 | 12.86 | - | 5.82 |
| room 6 | 7.46 | 6.55 | 12.26 | 9.99 | - | 8.22 |
| room 7 | 9.89 | 8.18 | 11.57 | 9.12 | - | 1.45 |
| room 8 | 14.92 | 10.02 | 18.33 | 13.67 | - | 0.98 |
| room 9 | 11.58 | 7.64 | 12.3 | 5.73 | - | 0.05 |
| **the game** |  |  |  |  |  |  |
| hit points left | 23.73 | - | 15.53 | - | - | - |
| seconds | 82.81 | 68.26 | 103.04 | 80.79 | - | 37.46 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 2.27 | 3.59 | 2.88 | 3.54 | - | 0.43 |
| warned blows that landed with no walk order | 3.56 | 3.69 | 5.16 | 4.8 | - | 2.94 |
| warnings followed by a walk order | 7.69 | 9.36 | 9.69 | 9.12 | - | 2.52 |
| warnings given | 13.6 | 15.27 | 17.73 | 16.39 | - | 6.22 |
| **weapons** |  |  |  |  |  |  |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 1 | 0.99 | 1 | 0.87 | - | 0.19 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the sword in hand | 82.81 | 68.26 | 103.04 | 80.79 | - | 37.46 |

## fireball_only

| Figure | easy won | easy lost | medium won | medium lost | hard won | hard lost |
| --- | --- | --- | --- | --- | --- | --- |
| games | 831 | 169 | 227 | 773 | 0 | 1000 |
| **blows taken, by what he was doing** |  |  |  |  |  |  |
| seconds standing ready, not moving, within 1 s of a blow | 0.07 | 0.06 | 0.04 | 0.01 | - | 0.01 |
| standing between swings or throws | 1.76 | 1.52 | 1.89 | 0.87 | - | 0.93 |
| standing ready | 0.17 | 0.18 | 0.07 | 0.08 | - | 0.1 |
| walking | 3.34 | 4.88 | 3.59 | 3.22 | - | 0.54 |
| winding up a fireball | 11.52 | 13.34 | 14.78 | 15.15 | - | 6.68 |
| **commands refused, a game** |  |  |  |  |  |  |
| OpenChest | 6.13 | 4.54 | 6.33 | 4.33 | - | 2.06 |
| **commands sent, a game** |  |  |  |  |  |  |
| Attack | 62.27 | 53.4 | 76.78 | 48.22 | - | 16.42 |
| InstantCast | 2.65 | 1.21 | 6.31 | 0.68 | - | - |
| MoveTo | 164.26 | 119.28 | 209.91 | 118.04 | - | 36.66 |
| OpenChest | 22.9 | 20.12 | 24.17 | 19.9 | - | 14.88 |
| SelectWeapon | 1 | 1 | 1 | 1 | - | 1 |
| **death: monsters awake, by kind** |  |  |  |  |  |  |
| banshee | - | 0.57 | - | 0.69 | - | 0.09 |
| cinder_shade | - | 0.44 | - | 0.31 | - | 0.02 |
| gnashing_coffer | - | 0.17 | - | 0.25 | - | 0.88 |
| hollow_warden | - | 0.27 | - | 0.07 | - | - |
| **death: monsters that hurt him in the last 3 s** |  |  |  |  |  |  |
| banshee | - | 0.76 | - | 0.81 | - | 0.1 |
| cinder_shade | - | 0.51 | - | 0.27 | - | 0.08 |
| gnashing_coffer | - | 0.14 | - | 0.22 | - | 0.88 |
| hollow_warden | - | 0.19 | - | 0.03 | - | - |
| **death: the crowd** |  |  |  |  |  |  |
| monsters awake | - | 1.46 | - | 1.32 | - | 1 |
| start rooms they came from | - | 1.18 | - | 1.14 | - | 1 |
| **death: the killing blow** |  |  |  |  |  |  |
| banshee | - | 0.49 | - | 0.6 | - | 0.09 |
| cinder_shade | - | 0.28 | - | 0.18 | - | 0.03 |
| gnashing_coffer | - | 0.08 | - | 0.19 | - | 0.88 |
| hollow_warden | - | 0.15 | - | 0.02 | - | - |
| **death: where he stood** |  |  |  |  |  |  |
| doorways | - | 0.01 | - | 0.01 | - | 0.01 |
| room 1 | - | - | - | - | - | 0.04 |
| room 3 | - | 0.01 | - | 0.03 | - | 0.77 |
| room 4 | - | 0.01 | - | 0.01 | - | 0 |
| room 5 | - | 0.04 | - | 0.23 | - | 0.03 |
| room 6 | - | 0.01 | - | 0.01 | - | 0.14 |
| room 7 | - | 0.15 | - | 0.12 | - | 0 |
| room 8 | - | 0.31 | - | 0.42 | - | 0.01 |
| room 9 | - | 0.46 | - | 0.16 | - | - |
| **his attacks, a game** |  |  |  |  |  |  |
| fireballs that hit a wall | 0.05 | 0.07 | 0.07 | 0.02 | - | - |
| fireballs that hurt nothing | 32.09 | 28.7 | 42.11 | 26.59 | - | 7.64 |
| fireballs wound up | 62.27 | 53.4 | 76.78 | 48.22 | - | 16.42 |
| instant casts | 2.65 | 1.21 | 6.31 | 0.68 | - | - |
| wind-ups cancelled by walking | 3.16 | 3.47 | 3.96 | 2.96 | - | 1.37 |
| **hit points dealt, by weapon** |  |  |  |  |  |  |
| fireball | 174.13 | 133.64 | 235.03 | 125.77 | - | 43.36 |
| **hit points taken, by monster** |  |  |  |  |  |  |
| banshee | 31.19 | 36.86 | 44.68 | 43.84 | - | 19.31 |
| cinder_shade | 6.52 | 7.51 | 8.73 | 6.26 | - | 3.82 |
| gnashing_coffer | 7.97 | 8.77 | 15.21 | 14.37 | - | 14.53 |
| hollow_warden | 0.29 | 1.75 | 0.27 | 0.23 | - | - |
| **hit points taken: the room he was in, from a monster that started in** |  |  |  |  |  |  |
| doorways from room 3 | 0.05 | 0.05 | - | - | - | 0.17 |
| doorways from room 5 | 0.1 | 0.23 | 0.28 | 0.14 | - | - |
| doorways from room 6 | 0.02 | - | - | - | - | 0.16 |
| doorways from room 7 | 0.04 | 0.06 | 0.04 | 0.08 | - | - |
| doorways from room 8 | 0.26 | 0.79 | 0.17 | 0.23 | - | 0 |
| doorways from room 9 | 0.11 | 0.22 | 0.18 | 0.06 | - | - |
| room 1 from room 2 | 7.27 | 7.31 | 9.22 | 10.04 | - | 17.36 |
| room 1 from room 3 | - | - | - | - | - | 0.01 |
| room 1 from room 6 | - | - | - | - | - | 0.05 |
| room 2 from room 3 | - | - | - | - | - | 0.01 |
| room 2 from room 6 | - | - | - | - | - | 0.05 |
| room 3 from room 3 | 1.69 | 1.81 | 2.44 | 2.32 | - | 3.51 |
| room 3 from room 5 | 0.1 | 0.37 | 0.05 | 0.05 | - | 0.01 |
| room 3 from room 6 | 1.47 | 1.96 | 6.98 | 7.39 | - | 8.44 |
| room 3 from room 8 | - | - | - | 0.02 | - | - |
| room 4 from room 4 | - | 0.01 | - | 0.1 | - | - |
| room 4 from room 5 | - | 0.04 | - | - | - | - |
| room 4 from room 7 | 1.29 | 0.41 | 2.82 | 0.5 | - | 0 |
| room 4 from room 8 | - | - | 0.83 | 0.42 | - | 0.03 |
| room 5 from room 4 | - | - | 0.04 | - | - | - |
| room 5 from room 5 | 1.25 | 1.47 | 4.62 | 8.24 | - | 0.69 |
| room 5 from room 6 | - | - | - | 0 | - | - |
| room 5 from room 7 | 0.06 | 0.12 | 0.09 | 0.05 | - | - |
| room 5 from room 8 | 0.38 | 0.37 | 3.47 | 4.32 | - | 0.08 |
| room 5 from room 9 | 0.02 | - | - | 0.01 | - | - |
| room 6 from room 3 | 0.05 | 0.03 | - | 0.01 | - | 0.11 |
| room 6 from room 5 | 7.61 | 9.6 | 7.63 | 7.68 | - | 0.97 |
| room 6 from room 6 | 3.98 | 3.95 | 4.98 | 5 | - | 5.83 |
| room 6 from room 8 | 0.01 | 0.01 | 0.29 | 0.96 | - | - |
| room 6 from room 9 | 0.03 | - | - | 0 | - | - |
| room 7 from room 4 | - | - | 0.08 | - | - | - |
| room 7 from room 7 | 2.52 | 3.37 | 4.49 | 1.87 | - | 0.02 |
| room 7 from room 8 | 1.2 | 1.24 | 1.36 | 0.35 | - | 0.01 |
| room 7 from room 9 | 0.05 | - | 0.02 | 0.01 | - | - |
| room 8 from room 7 | 2.61 | 3.51 | 3.46 | 4.05 | - | 0.01 |
| room 8 from room 8 | 7.52 | 9.71 | 7.87 | 8.91 | - | 0.14 |
| room 8 from room 9 | 1.03 | 0.22 | 2.06 | 0.19 | - | - |
| room 9 from room 7 | 0.13 | 0.54 | 0.07 | 0.14 | - | - |
| room 9 from room 8 | 0.48 | 2.2 | 0.22 | 0.38 | - | - |
| room 9 from room 9 | 4.62 | 5.28 | 5.13 | 1.19 | - | - |
| **kills** |  |  |  |  |  |  |
| banshee | 6.39 | 5.36 | 7.78 | 5.6 | - | 1.15 |
| cinder_shade | 2.79 | 1.57 | 3.36 | 1.65 | - | 0.94 |
| gnashing_coffer | 1.52 | 1.31 | 1.56 | 1.02 | - | 0.06 |
| hollow_warden | 2 | 1.08 | 1.95 | 0.28 | - | 0.01 |
| **monsters awake** |  |  |  |  |  |  |
| most awake at once | 2.66 | 3.49 | 2.74 | 2.99 | - | 1.12 |
| most start rooms awake at once | 1.52 | 1.95 | 1.59 | 1.89 | - | 1.03 |
| most woken in one tick | 1.82 | 1.75 | 2.25 | 2.25 | - | 1.1 |
| woken in the game | 12.7 | 11.54 | 14.65 | 10.5 | - | 3.2 |
| **potions and chests, a game** |  |  |  |  |  |  |
| chests opened (a killed Coffer counts) | 7.25 | 4.66 | 7.37 | 4.12 | - | 1.18 |
| hit points gained | 33.86 | 18.9 | 50.42 | 28.7 | - | 1.66 |
| hit points of potions wasted at full health | 2.82 | 2.54 | 0.27 | 0.05 | - | - |
| potions dropped | 5.39 | 3.46 | 5.44 | 2.99 | - | 0.17 |
| potions drunk | 3.06 | 1.79 | 4.22 | 2.4 | - | 0.14 |
| potions left on the floor at the end | 2.33 | 1.67 | 1.22 | 0.6 | - | 0.04 |
| **seconds in each room** |  |  |  |  |  |  |
| doorways | 8.46 | 6.12 | 8.59 | 4.04 | - | 1.2 |
| room 1 | 16.77 | 16.73 | 14.35 | 14.73 | - | 15.97 |
| room 2 | 3.19 | 3.17 | 3.23 | 3.23 | - | 3.15 |
| room 3 | 14.71 | 14.98 | 20.74 | 20.17 | - | 11.82 |
| room 4 | 14.82 | 8.23 | 16.48 | 3.57 | - | 0.08 |
| room 5 | 20.68 | 18.6 | 31.82 | 21.63 | - | 0.74 |
| room 6 | 24.61 | 24.77 | 27.79 | 23.37 | - | 3.27 |
| room 7 | 10.19 | 3.33 | 15.66 | 1.88 | - | 0 |
| room 8 | 25.17 | 14.09 | 27.73 | 11.21 | - | 0.05 |
| room 9 | 15.02 | 6.34 | 17.79 | 1.23 | - | - |
| **the game** |  |  |  |  |  |  |
| hit points left | 23.89 | - | 17.54 | - | - | - |
| seconds | 153.62 | 116.36 | 184.18 | 105.07 | - | 36.28 |
| **warned blows, a game** |  |  |  |  |  |  |
| warned blows that landed after a walk order | 1.03 | 2 | 1.2 | 1.35 | - | 0.32 |
| warned blows that landed with no walk order | 3.22 | 3.07 | 4.05 | 3.25 | - | 3.07 |
| warnings followed by a walk order | 12.68 | 14.17 | 16.78 | 12.35 | - | 3.47 |
| warnings given | 17.24 | 18.13 | 22.85 | 16.42 | - | 6.85 |
| **weapons** |  |  |  |  |  |  |
| changes of weapon | 1 | 1 | 1 | 1 | - | 1 |
| games the fire staff was found | 1 | 1 | 1 | 1 | - | 1 |
| games the instant cast was found | 0.87 | 0.21 | 0.92 | 0.12 | - | 0 |
| seconds until it was found, over all games | 1.77 | 1.77 | 1.77 | 1.77 | - | 1.77 |
| seconds with the fire staff in hand | 150.65 | 113.39 | 181.21 | 102.1 | - | 33.31 |
| seconds with the sword in hand | 2.97 | 2.97 | 2.97 | 2.97 | - | 2.97 |
