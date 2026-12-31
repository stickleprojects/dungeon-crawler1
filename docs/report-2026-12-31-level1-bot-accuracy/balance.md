# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=9ab5fe418f4bc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: c4b865c601a1a3bbb018de4eb5765a695b281a2c
- Took: 943.8 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | reported only | 45.8 | 42.7 to 48.9 | - |
| beginner | medium | reported only | 1.7 | 1.1 to 2.7 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 99.1 | 98.3 to 99.5 | missed |
| regular | medium | 60% to 70% | 87.1 | 84.9 to 89.0 | missed |
| regular | hard | 30% to 40% | 19.8 | 17.4 to 22.4 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.9 | 99.4 to 100.0 | met |
| expert | hard | at least 60% | 83.1 | 80.7 to 85.3 | met |
| sword_only | easy | at most 60% | 80.3 | 77.7 to 82.6 | missed |
| sword_only | medium | at most 30% | 20.1 | 17.7 to 22.7 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 98.5 | 97.5 to 99.1 | missed |
| fireball_only | medium | at most 30% | 80.5 | 77.9 to 82.8 | missed |
| fireball_only | hard | at most 10% | 23.6 | 21.1 to 26.3 | missed |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 458 | 542 | 0 | 45.8 | 96.0 | 24.4 | 2.7 |
| beginner | medium | 1000 | 17 | 983 | 0 | 1.7 | 108.7 | 26.6 | 2.5 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 1.6 |
| regular | easy | 1000 | 991 | 9 | 0 | 99.1 | 87.1 | 22.6 | 1.6 |
| regular | medium | 1000 | 871 | 129 | 0 | 87.1 | 105.9 | 20.0 | 1.8 |
| regular | hard | 1000 | 198 | 802 | 0 | 19.8 | 137.9 | 14.7 | 1.6 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 95.4 | 29.2 | 1.6 |
| expert | medium | 1000 | 999 | 1 | 0 | 99.9 | 108.8 | 29.7 | 1.8 |
| expert | hard | 1000 | 831 | 169 | 0 | 83.1 | 120.2 | 25.3 | 2.0 |
| sword_only | easy | 1000 | 803 | 197 | 0 | 80.3 | 87.0 | 19.3 | 0.0 |
| sword_only | medium | 1000 | 201 | 799 | 0 | 20.1 | 98.7 | 11.9 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 985 | 15 | 0 | 98.5 | 96.4 | 23.4 | 2.3 |
| fireball_only | medium | 1000 | 805 | 195 | 0 | 80.5 | 118.5 | 19.8 | 2.8 |
| fireball_only | hard | 1000 | 236 | 764 | 0 | 23.6 | 155.0 | 17.9 | 2.4 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.2 | 0 | 0 | 0.3 | 0.0 | 100.0 | banshee 0.3, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.9 | 0 | 0 | 3.5 | 16.2 | 83.9 | cinder_shade 3.5, 0 |
| 4 | 3.7 | 93 | 0 | 2.1 | 67.6 | 32.4 | banshee 0.0, 0; hollow_warden 2.1, 93 |
| 5 | 8.1 | 3 | 0 | 3.2 | 68.2 | 31.8 | banshee 3.1, 0; hollow_warden 0.0, 3; cinder_shade 0.0, 0 |
| 6 | 8.3 | 0 | 0 | 0.2 | 2.5 | 97.5 | banshee 0.1, 0; gnashing_coffer 0.1, 0 |
| 7 | 9.2 | 51 | 0 | 2.3 | 37.2 | 62.8 | banshee 1.5, 30; hollow_warden 0.2, 8; cinder_shade 0.0, 1; gnashing_coffer 0.6, 12 |
| 8 | 14.2 | 52 | 0 | 7.1 | 54.1 | 45.9 | banshee 3.2, 18; hollow_warden 0.0, 0; cinder_shade 3.8, 34; gnashing_coffer 0.0, 0 |
| 9 | 7.5 | 294 | 0 | 6.6 | 61.1 | 38.9 | banshee 1.4, 67; hollow_warden 4.6, 209; cinder_shade 0.6, 18 |
| doorways | 5.5 | 49 | 0 | 1.7 | 17.1 | 82.9 | banshee 0.9, 11; hollow_warden 0.7, 37; cinder_shade 0.1, 1 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.2 | 0 | 0 | 0.7 | 0.0 | 100.0 | banshee 0.7, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.8 | 0 | 0 | 4.9 | 10.6 | 89.4 | cinder_shade 4.9, 0 |
| 4 | 0.4 | 79 | 0 | 0.6 | 79.2 | 20.8 | hollow_warden 0.6, 79 |
| 5 | 6.6 | 13 | 0 | 6.0 | 67.0 | 33.0 | banshee 6.0, 12; hollow_warden 0.0, 1; gnashing_coffer 0.0, 0 |
| 6 | 5.2 | 6 | 0 | 0.2 | 1.1 | 98.9 | banshee 0.2, 6; gnashing_coffer 0.0, 0 |
| 7 | 3.1 | 97 | 0 | 1.7 | 44.9 | 55.1 | banshee 1.2, 75; hollow_warden 0.3, 14; cinder_shade 0.0, 0; gnashing_coffer 0.2, 8 |
| 8 | 10.6 | 285 | 0 | 9.1 | 62.8 | 37.2 | banshee 4.0, 118; hollow_warden 0.0, 1; cinder_shade 5.1, 166 |
| 9 | 2.8 | 418 | 0 | 4.2 | 51.8 | 48.2 | banshee 1.5, 107; hollow_warden 1.9, 258; cinder_shade 0.8, 53 |
| doorways | 3.8 | 85 | 0 | 2.7 | 24.2 | 75.8 | banshee 2.2, 57; hollow_warden 0.3, 20; cinder_shade 0.1, 8 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 9.2 | 0 | 0 | 3.9 | 0.2 | 99.8 | banshee 3.9, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.6 | 9 | 0 | 8.2 | 23.9 | 76.1 | cinder_shade 8.2, 9 |
| 4 | 0.0 | 2 | 0 | 0.0 | 100.0 | 0.0 | hollow_warden 0.0, 2 |
| 5 | 4.1 | 446 | 0 | 10.4 | 88.0 | 12.0 | banshee 10.4, 446 |
| 6 | 5.7 | 25 | 0 | 1.2 | 3.7 | 96.3 | banshee 1.2, 25 |
| 7 | 0.1 | 57 | 0 | 0.2 | 15.4 | 84.6 | banshee 0.2, 55; gnashing_coffer 0.0, 2 |
| 8 | 3.4 | 400 | 0 | 5.1 | 83.1 | 16.9 | banshee 3.8, 262; cinder_shade 1.2, 136; gnashing_coffer 0.0, 2 |
| 9 | 0.0 | 6 | 0 | 0.0 | 68.4 | 31.6 | banshee 0.0, 4; cinder_shade 0.0, 2 |
| doorways | 1.5 | 55 | 0 | 1.0 | 42.4 | 57.6 | banshee 1.0, 53; cinder_shade 0.0, 2 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.1 | 0 | 0 | 1.9 | 0.0 | 100.0 | cinder_shade 1.9, 0 |
| 4 | 13.1 | 0 | 0 | 1.3 | 9.5 | 90.5 | hollow_warden 1.3, 0 |
| 5 | 5.7 | 0 | 0 | 0.1 | 0.8 | 99.2 | banshee 0.1, 0 |
| 6 | 7.6 | 0 | 0 | 4.0 | 65.8 | 34.2 | cinder_shade 0.1, 0; gnashing_coffer 4.0, 0 |
| 7 | 10.6 | 0 | 0 | 4.0 | 37.1 | 62.9 | cinder_shade 1.5, 0; gnashing_coffer 2.4, 0 |
| 8 | 15.1 | 1 | 0 | 3.2 | 2.7 | 97.3 | banshee 0.8, 0; cinder_shade 2.3, 1 |
| 9 | 10.8 | 8 | 0 | 1.3 | 2.0 | 98.0 | banshee 0.2, 0; hollow_warden 0.3, 3; cinder_shade 0.7, 5 |
| doorways | 7.2 | 0 | 0 | 0.5 | 1.2 | 98.8 | banshee 0.1, 0; cinder_shade 0.4, 0 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.4 | 0 | 0 | 0.5 | 0.8 | 99.2 | banshee 0.5, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.1 | 0 | 0 | 2.6 | 0.0 | 100.0 | cinder_shade 2.6, 0 |
| 4 | 14.3 | 2 | 0 | 4.8 | 21.2 | 78.8 | hollow_warden 4.8, 2 |
| 5 | 8.2 | 0 | 0 | 0.1 | 1.0 | 99.0 | banshee 0.1, 0; cinder_shade 0.0, 0 |
| 6 | 9.3 | 1 | 0 | 7.3 | 56.2 | 43.8 | cinder_shade 0.3, 1; gnashing_coffer 7.0, 0 |
| 7 | 13.0 | 2 | 0 | 6.7 | 37.7 | 62.3 | banshee 0.1, 0; cinder_shade 1.8, 0; gnashing_coffer 4.9, 2 |
| 8 | 21.6 | 8 | 0 | 7.8 | 7.0 | 93.0 | banshee 2.4, 1; hollow_warden 0.1, 2; cinder_shade 5.4, 5; gnashing_coffer 0.0, 0 |
| 9 | 12.4 | 115 | 0 | 4.3 | 4.4 | 95.6 | banshee 1.6, 11; hollow_warden 1.1, 49; cinder_shade 1.6, 55 |
| doorways | 7.9 | 1 | 0 | 0.9 | 7.2 | 92.8 | banshee 0.4, 0; hollow_warden 0.0, 1; cinder_shade 0.5, 0; gnashing_coffer 0.0, 0 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.8 | 0 | 0 | 1.9 | 2.4 | 97.6 | banshee 1.9, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.5 | 0 | 0 | 3.5 | 0.0 | 100.0 | cinder_shade 3.5, 0 |
| 4 | 11.3 | 128 | 0 | 9.0 | 37.5 | 62.5 | hollow_warden 8.9, 128; cinder_shade 0.0, 0 |
| 5 | 12.3 | 4 | 0 | 1.3 | 2.2 | 97.8 | banshee 1.2, 2; cinder_shade 0.0, 2 |
| 6 | 15.0 | 26 | 0 | 13.5 | 46.1 | 53.9 | cinder_shade 0.8, 0; gnashing_coffer 12.7, 26 |
| 7 | 9.0 | 348 | 0 | 8.9 | 33.5 | 66.5 | banshee 0.5, 14; cinder_shade 1.6, 3; gnashing_coffer 6.8, 331 |
| 8 | 12.9 | 150 | 0 | 10.7 | 14.6 | 85.4 | banshee 5.0, 61; hollow_warden 0.0, 2; cinder_shade 5.4, 75; gnashing_coffer 0.2, 12 |
| 9 | 4.6 | 122 | 0 | 2.6 | 6.5 | 93.5 | banshee 1.3, 25; hollow_warden 0.4, 43; cinder_shade 1.0, 54 |
| doorways | 7.4 | 24 | 0 | 6.3 | 17.6 | 82.4 | banshee 5.2, 16; cinder_shade 1.1, 4; gnashing_coffer 0.0, 4 |

### expert, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 6.6 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 8.3 | 0 | 0 | 1.6 | 14.5 | 85.5 | banshee 1.3, 0; cinder_shade 0.3, 0 |
| 4 | 7.0 | 0 | 0 | 0.1 | 1.9 | 98.1 | banshee 0.1, 0; hollow_warden 0.0, 0 |
| 5 | 12.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | cinder_shade 0.0, 0 |
| 6 | 11.7 | 0 | 0 | 1.2 | 74.0 | 26.0 | banshee 0.9, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 7 | 10.2 | 0 | 0 | 0.2 | 31.2 | 68.8 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 8 | 16.9 | 0 | 0 | 2.2 | 12.9 | 87.1 | banshee 1.7, 0; cinder_shade 0.5, 0 |
| 9 | 8.9 | 0 | 0 | 0.2 | 0.7 | 99.3 | banshee 0.1, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0 |
| doorways | 7.6 | 0 | 0 | 1.2 | 22.6 | 77.4 | banshee 1.1, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0 |

### expert, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 7.9 | 0 | 0 | 3.8 | 28.7 | 71.3 | banshee 3.4, 0; cinder_shade 0.4, 0 |
| 4 | 6.1 | 0 | 0 | 0.4 | 18.2 | 81.8 | banshee 0.3, 0; hollow_warden 0.1, 0 |
| 5 | 14.5 | 0 | 0 | 0.0 | 19.9 | 80.1 | - |
| 6 | 12.7 | 0 | 0 | 0.6 | 70.5 | 29.5 | banshee 0.3, 0; gnashing_coffer 0.3, 0 |
| 7 | 12.8 | 1 | 0 | 0.3 | 36.3 | 63.7 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 1 |
| 8 | 24.1 | 0 | 0 | 4.0 | 10.9 | 89.1 | banshee 2.9, 0; cinder_shade 1.2, 0 |
| 9 | 8.5 | 0 | 0 | 0.1 | 0.9 | 99.1 | banshee 0.1, 0 |
| doorways | 9.6 | 0 | 0 | 2.2 | 31.5 | 68.5 | banshee 1.7, 0; hollow_warden 0.4, 0; cinder_shade 0.0, 0 |

### expert, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.1 | 0 | 0 | 1.6 | 0.0 | 100.0 | banshee 1.6, 0 |
| 2 | 7.1 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 10.5 | 1 | 0 | 9.8 | 35.7 | 64.3 | banshee 9.2, 0; cinder_shade 0.6, 1 |
| 4 | 5.2 | 0 | 0 | 0.1 | 25.1 | 74.9 | hollow_warden 0.1, 0 |
| 5 | 16.7 | 0 | 0 | 1.9 | 12.3 | 87.7 | banshee 1.7, 0; cinder_shade 0.2, 0 |
| 6 | 14.9 | 0 | 0 | 0.8 | 68.7 | 31.3 | banshee 0.2, 0; cinder_shade 0.1, 0; gnashing_coffer 0.5, 0 |
| 7 | 8.4 | 47 | 0 | 1.1 | 38.3 | 61.7 | banshee 0.9, 29; cinder_shade 0.0, 4; gnashing_coffer 0.2, 14 |
| 8 | 24.0 | 111 | 0 | 13.0 | 26.2 | 73.8 | banshee 10.4, 66; cinder_shade 2.6, 42; gnashing_coffer 0.0, 3 |
| 9 | 8.7 | 1 | 0 | 2.1 | 29.2 | 70.8 | banshee 1.9, 1; hollow_warden 0.2, 0; cinder_shade 0.0, 0 |
| doorways | 8.0 | 9 | 0 | 0.6 | 42.7 | 57.3 | banshee 0.3, 4; hollow_warden 0.3, 0; cinder_shade 0.1, 4; gnashing_coffer 0.0, 1 |

### sword_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.1 | 0 | 0 | 2.5 | 100.0 | 0.0 | banshee 2.5, 0 |
| 3 | 8.9 | 0 | 0 | 0.7 | 100.0 | 0.0 | cinder_shade 0.7, 0 |
| 4 | 9.1 | 1 | 0 | 8.4 | 100.0 | 0.0 | hollow_warden 8.4, 1 |
| 5 | 11.3 | 0 | 0 | 7.3 | 100.0 | 0.0 | banshee 7.3, 0; cinder_shade 0.0, 0 |
| 6 | 8.4 | 0 | 0 | 4.0 | 100.0 | 0.0 | gnashing_coffer 4.0, 0 |
| 7 | 9.8 | 2 | 0 | 5.3 | 100.0 | 0.0 | banshee 3.0, 1; cinder_shade 0.0, 1; gnashing_coffer 2.3, 0 |
| 8 | 14.3 | 10 | 0 | 5.4 | 100.0 | 0.0 | banshee 3.2, 4; cinder_shade 2.2, 6 |
| 9 | 10.3 | 184 | 0 | 11.5 | 100.0 | 0.0 | banshee 1.8, 20; hollow_warden 7.2, 131; cinder_shade 2.5, 33 |
| doorways | 4.1 | 0 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 0; cinder_shade 0.0, 0 |

### sword_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.3 | 0 | 0 | 3.0 | 100.0 | 0.0 | banshee 3.0, 0 |
| 3 | 9.7 | 0 | 0 | 3.9 | 100.0 | 0.0 | cinder_shade 3.9, 0 |
| 4 | 8.4 | 48 | 0 | 10.2 | 100.0 | 0.0 | hollow_warden 10.2, 48 |
| 5 | 13.7 | 48 | 0 | 13.9 | 100.0 | 0.0 | banshee 13.9, 48; cinder_shade 0.0, 0 |
| 6 | 11.0 | 0 | 0 | 6.9 | 100.0 | 0.0 | gnashing_coffer 6.9, 0 |
| 7 | 8.5 | 89 | 0 | 8.2 | 100.0 | 0.0 | banshee 4.2, 27; cinder_shade 0.0, 0; gnashing_coffer 4.0, 62 |
| 8 | 13.1 | 97 | 0 | 9.0 | 100.0 | 0.0 | banshee 4.8, 24; cinder_shade 4.2, 73 |
| 9 | 4.9 | 517 | 0 | 9.7 | 100.0 | 0.0 | banshee 1.8, 67; hollow_warden 5.6, 325; cinder_shade 2.3, 125 |
| doorways | 3.7 | 0 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 0; cinder_shade 0.0, 0 |

### sword_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.6 | 0 | 0 | 4.8 | 100.0 | 0.0 | banshee 4.8, 0 |
| 3 | 10.0 | 0 | 0 | 3.9 | 100.0 | 0.0 | cinder_shade 3.9, 0 |
| 4 | 0.2 | 16 | 0 | 0.2 | 100.0 | 0.0 | hollow_warden 0.2, 16 |
| 5 | 3.7 | 958 | 0 | 19.3 | 100.0 | 0.0 | banshee 19.3, 958 |
| 6 | 7.3 | 9 | 0 | 12.9 | 100.0 | 0.0 | gnashing_coffer 12.9, 9 |
| 7 | 0.1 | 9 | 0 | 0.3 | 100.0 | 0.0 | banshee 0.2, 9; gnashing_coffer 0.1, 0 |
| 8 | 0.0 | 8 | 0 | 0.1 | 100.0 | 0.0 | banshee 0.1, 3; cinder_shade 0.0, 5 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.1 | 0 | 0 | 0.0 | - | - | - |

### fireball_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 11.2 | 0 | 0 | 2.9 | 0.0 | 100.0 | cinder_shade 2.1, 0; gnashing_coffer 0.8, 0 |
| 4 | 13.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 5 | 7.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.0, 0 |
| 6 | 10.3 | 0 | 0 | 4.1 | 0.0 | 100.0 | cinder_shade 0.0, 0; gnashing_coffer 4.0, 0 |
| 7 | 10.7 | 0 | 0 | 1.6 | 0.0 | 100.0 | banshee 0.2, 0; cinder_shade 1.3, 0; gnashing_coffer 0.1, 0 |
| 8 | 13.9 | 0 | 0 | 4.1 | 0.0 | 100.0 | banshee 1.2, 0; cinder_shade 2.9, 0; gnashing_coffer 0.0, 0 |
| 9 | 11.3 | 15 | 0 | 2.0 | 0.0 | 100.0 | banshee 0.8, 0; hollow_warden 0.3, 3; cinder_shade 0.9, 12 |
| doorways | 7.5 | 0 | 0 | 0.3 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.3, 0 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.6 | 0 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 13.1 | 1 | 0 | 8.0 | 0.0 | 100.0 | cinder_shade 2.8, 0; gnashing_coffer 5.2, 1 |
| 4 | 11.9 | 0 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 0 |
| 5 | 13.1 | 0 | 0 | 0.2 | 0.0 | 100.0 | banshee 0.2, 0; cinder_shade 0.1, 0 |
| 6 | 11.6 | 0 | 0 | 5.1 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 5.0, 0 |
| 7 | 14.6 | 1 | 0 | 5.9 | 0.0 | 100.0 | banshee 0.4, 0; cinder_shade 2.1, 1; gnashing_coffer 3.4, 0 |
| 8 | 20.0 | 63 | 0 | 9.4 | 0.0 | 100.0 | banshee 4.5, 21; cinder_shade 4.6, 40; gnashing_coffer 0.3, 2 |
| 9 | 11.7 | 128 | 0 | 4.5 | 0.0 | 100.0 | banshee 2.3, 11; hollow_warden 0.3, 32; cinder_shade 1.9, 85 |
| doorways | 7.5 | 2 | 0 | 0.5 | 0.0 | 100.0 | banshee 0.1, 1; cinder_shade 0.3, 1; gnashing_coffer 0.1, 0 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.5 | 0 | 0 | 0.6 | 0.0 | 100.0 | banshee 0.6, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | cinder_shade 0.0, 0 |
| 3 | 13.8 | 79 | 0 | 11.5 | 0.0 | 100.0 | cinder_shade 3.6, 0; gnashing_coffer 7.8, 79 |
| 4 | 10.2 | 0 | 0 | 0.9 | 0.0 | 100.0 | gnashing_coffer 0.9, 0 |
| 5 | 14.6 | 14 | 0 | 0.8 | 0.0 | 100.0 | banshee 0.7, 11; cinder_shade 0.1, 3 |
| 6 | 14.7 | 6 | 0 | 7.7 | 0.0 | 100.0 | banshee 0.7, 1; cinder_shade 0.6, 0; gnashing_coffer 6.4, 5 |
| 7 | 9.8 | 17 | 0 | 2.9 | 0.0 | 100.0 | banshee 1.1, 4; hollow_warden 0.0, 0; cinder_shade 1.5, 11; gnashing_coffer 0.2, 2 |
| 8 | 12.7 | 576 | 0 | 17.2 | 0.0 | 100.0 | banshee 12.5, 362; cinder_shade 4.5, 206; gnashing_coffer 0.1, 8 |
| 9 | 3.9 | 59 | 0 | 2.1 | 0.0 | 100.0 | banshee 1.7, 24; hollow_warden 0.0, 5; cinder_shade 0.3, 30 |
| doorways | 5.7 | 13 | 0 | 2.2 | 0.0 | 100.0 | banshee 0.5, 6; cinder_shade 1.0, 7; gnashing_coffer 0.7, 0 |
