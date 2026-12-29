# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=9ab5fe418f4bc7a9 (shipped)
- seeds 1 to 1000, 1000 games a bot and difficulty
- Commit: 2494883976f76f64b838d3061dc25d3730f5b9f0
- Took: 625.7 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | at least 65% | 2.0 | 1.3 to 3.1 | missed |
| beginner | medium | reported only | 0.0 | 0.0 to 0.4 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 94.6 | 93.0 to 95.8 | missed |
| regular | medium | 60% to 70% | 34.7 | 31.8 to 37.7 | missed |
| regular | hard | 30% to 40% | 0.0 | 0.0 to 0.4 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.6 | 99.0 to 99.8 | met |
| expert | hard | at least 60% | 66.1 | 63.1 to 69.0 | met |
| sword_only | easy | at most 60% | 72.3 | 69.4 to 75.0 | missed |
| sword_only | medium | at most 30% | 4.7 | 3.6 to 6.2 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 60.0 | 56.9 to 63.0 | cannot tell |
| fireball_only | medium | at most 30% | 5.2 | 4.0 to 6.8 | met |
| fireball_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 20 | 980 | 0 | 2.0 | 114.4 | 22.3 | 0.0 |
| beginner | medium | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| regular | easy | 1000 | 946 | 54 | 0 | 94.6 | 103.7 | 19.7 | 0.0 |
| regular | medium | 1000 | 347 | 653 | 0 | 34.7 | 123.2 | 12.1 | 0.0 |
| regular | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 86.4 | 27.4 | 1.6 |
| expert | medium | 1000 | 996 | 4 | 0 | 99.6 | 98.1 | 26.3 | 1.8 |
| expert | hard | 1000 | 661 | 339 | 0 | 66.1 | 121.7 | 21.6 | 2.0 |
| sword_only | easy | 1000 | 723 | 277 | 0 | 72.3 | 90.5 | 18.8 | 0.0 |
| sword_only | medium | 1000 | 47 | 953 | 0 | 4.7 | 103.0 | 15.0 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 600 | 400 | 0 | 60.0 | 132.0 | 19.6 | 0.0 |
| fireball_only | medium | 1000 | 52 | 948 | 0 | 5.2 | 156.7 | 16.1 | 0.0 |
| fireball_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 10.1 | 19.9 | 80.1 | banshee 10.1, 0 |
| 2 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.3 | 0 | 0 | 1.1 | 73.2 | 26.8 | cinder_shade 1.1, 0 |
| 4 | 0.6 | 54 | 0 | 0.6 | 74.5 | 25.5 | banshee 0.0, 8; hollow_warden 0.5, 46; gnashing_coffer 0.0, 0 |
| 5 | 4.6 | 39 | 0 | 2.3 | 73.7 | 26.3 | banshee 2.1, 31; hollow_warden 0.0, 8; gnashing_coffer 0.1, 0 |
| 6 | 11.1 | 7 | 0 | 7.0 | 13.6 | 86.4 | banshee 7.0, 6; gnashing_coffer 0.0, 1 |
| 7 | 1.7 | 87 | 0 | 0.9 | 52.8 | 47.2 | banshee 0.6, 59; hollow_warden 0.2, 19; cinder_shade 0.0, 5; gnashing_coffer 0.0, 4 |
| 8 | 7.1 | 486 | 0 | 5.2 | 80.1 | 19.9 | banshee 3.3, 268; hollow_warden 0.1, 14; cinder_shade 1.8, 204 |
| 9 | 1.9 | 248 | 0 | 1.7 | 51.1 | 48.9 | banshee 0.7, 118; hollow_warden 0.9, 123; cinder_shade 0.1, 7 |
| doorways | 3.9 | 59 | 0 | 1.3 | 13.9 | 86.1 | banshee 1.2, 49; hollow_warden 0.0, 5; cinder_shade 0.0, 5; gnashing_coffer 0.0, 0 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 15.6 | 31.6 | 68.4 | banshee 15.6, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.6 | 0 | 0 | 2.2 | 63.2 | 36.8 | cinder_shade 2.2, 0 |
| 4 | 0.0 | 3 | 0 | 0.0 | 40.0 | 60.0 | hollow_warden 0.0, 3 |
| 5 | 2.3 | 211 | 0 | 2.1 | 89.4 | 10.6 | banshee 2.1, 211 |
| 6 | 9.8 | 314 | 0 | 6.7 | 13.3 | 86.7 | banshee 6.7, 314 |
| 7 | 0.1 | 13 | 0 | 0.1 | 66.2 | 33.8 | banshee 0.1, 13 |
| 8 | 1.8 | 380 | 0 | 1.8 | 88.9 | 11.1 | banshee 1.3, 261; cinder_shade 0.5, 119 |
| 9 | 0.0 | 12 | 0 | 0.0 | 61.0 | 39.0 | banshee 0.0, 4; hollow_warden 0.0, 5; cinder_shade 0.0, 3 |
| doorways | 2.1 | 67 | 0 | 1.6 | 35.3 | 64.7 | banshee 1.6, 62; hollow_warden 0.0, 1; cinder_shade 0.0, 4 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.8 | 1 | 0 | 22.2 | 38.0 | 62.0 | banshee 22.2, 1 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.7 | 279 | 0 | 4.4 | 48.6 | 51.4 | cinder_shade 4.4, 279 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 0.2 | 88 | 0 | 0.6 | 100.0 | 0.0 | banshee 0.6, 88 |
| 6 | 5.0 | 528 | 0 | 2.3 | 8.2 | 91.8 | banshee 2.3, 528 |
| 7 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 8 | 0.0 | 7 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 5; cinder_shade 0.0, 2 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 0.8 | 97 | 0 | 0.5 | 50.2 | 49.8 | banshee 0.5, 97 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.9 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.6 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.6 | 0 | 0 | 1.3 | 0.0 | 100.0 | cinder_shade 1.3, 0 |
| 4 | 14.6 | 1 | 0 | 3.1 | 42.2 | 57.8 | hollow_warden 2.6, 1; gnashing_coffer 0.5, 0 |
| 5 | 14.0 | 3 | 0 | 4.5 | 50.7 | 49.3 | banshee 3.2, 0; cinder_shade 0.0, 0; gnashing_coffer 1.4, 3 |
| 6 | 8.0 | 0 | 0 | 3.4 | 36.3 | 63.7 | banshee 0.0, 0; cinder_shade 0.2, 0; gnashing_coffer 3.2, 0 |
| 7 | 9.4 | 12 | 0 | 4.4 | 34.5 | 65.5 | banshee 0.3, 1; cinder_shade 0.6, 0; gnashing_coffer 3.4, 11 |
| 8 | 18.2 | 22 | 0 | 10.3 | 58.9 | 41.1 | banshee 4.4, 12; hollow_warden 0.0, 0; cinder_shade 2.8, 1; gnashing_coffer 3.1, 9 |
| 9 | 11.1 | 2 | 0 | 5.6 | 54.7 | 45.3 | banshee 2.2, 0; hollow_warden 3.3, 1; cinder_shade 0.0, 1; gnashing_coffer 0.0, 0 |
| doorways | 10.7 | 14 | 0 | 10.4 | 54.7 | 45.3 | banshee 6.3, 5; cinder_shade 0.4, 0; gnashing_coffer 3.7, 9 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.9 | 0 | 0 | 3.0 | 37.6 | 62.4 | banshee 3.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.7 | 0 | 0 | 1.8 | 0.0 | 100.0 | cinder_shade 1.8, 0 |
| 4 | 11.6 | 30 | 0 | 4.6 | 54.0 | 46.0 | hollow_warden 4.1, 29; cinder_shade 0.0, 1; gnashing_coffer 0.5, 0 |
| 5 | 12.8 | 100 | 0 | 5.7 | 59.7 | 40.3 | banshee 4.6, 91; cinder_shade 0.1, 7; gnashing_coffer 0.9, 2 |
| 6 | 10.1 | 14 | 0 | 7.2 | 40.6 | 59.4 | banshee 0.5, 4; cinder_shade 0.8, 10; gnashing_coffer 5.9, 0 |
| 7 | 6.8 | 132 | 0 | 5.8 | 41.7 | 58.3 | banshee 1.1, 17; cinder_shade 0.4, 0; gnashing_coffer 4.3, 115 |
| 8 | 14.0 | 71 | 0 | 10.6 | 48.2 | 51.8 | banshee 4.4, 24; cinder_shade 3.6, 7; gnashing_coffer 2.6, 40 |
| 9 | 5.6 | 186 | 0 | 6.1 | 66.0 | 34.0 | banshee 1.5, 8; hollow_warden 4.5, 176; cinder_shade 0.0, 2 |
| doorways | 8.9 | 120 | 0 | 11.8 | 65.8 | 34.2 | banshee 5.4, 104; cinder_shade 0.9, 11; gnashing_coffer 5.5, 5 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.2 | 0 | 0 | 5.7 | 50.1 | 49.9 | banshee 5.7, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.1 | 0 | 0 | 3.8 | 0.0 | 100.0 | cinder_shade 3.8, 0 |
| 4 | 0.7 | 21 | 0 | 0.6 | 67.6 | 32.4 | banshee 0.1, 7; hollow_warden 0.5, 14 |
| 5 | 1.0 | 245 | 0 | 2.1 | 67.5 | 32.5 | banshee 1.5, 180; gnashing_coffer 0.6, 65 |
| 6 | 6.2 | 43 | 0 | 9.3 | 39.7 | 60.3 | banshee 0.1, 12; gnashing_coffer 9.2, 31 |
| 7 | 0.2 | 10 | 0 | 0.3 | 38.0 | 62.0 | banshee 0.1, 3; cinder_shade 0.0, 0; gnashing_coffer 0.2, 7 |
| 8 | 0.2 | 14 | 0 | 0.1 | 33.3 | 66.7 | banshee 0.1, 6; cinder_shade 0.1, 5; gnashing_coffer 0.0, 3 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 3.3 | 667 | 0 | 9.9 | 60.0 | 40.0 | banshee 4.3, 442; cinder_shade 0.1, 0; gnashing_coffer 5.5, 225 |

### expert, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 6.6 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 8.4 | 0 | 0 | 1.8 | 15.6 | 84.4 | banshee 1.4, 0; cinder_shade 0.4, 0 |
| 4 | 6.4 | 0 | 0 | 0.2 | 36.4 | 63.6 | banshee 0.0, 0; hollow_warden 0.1, 0; gnashing_coffer 0.0, 0 |
| 5 | 10.4 | 0 | 0 | 0.4 | 42.5 | 57.5 | banshee 0.2, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 6 | 10.6 | 0 | 0 | 1.0 | 87.2 | 12.8 | banshee 0.8, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 7 | 7.1 | 0 | 0 | 1.8 | 23.3 | 76.7 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 1.8, 0 |
| 8 | 16.2 | 0 | 0 | 2.7 | 16.2 | 83.8 | banshee 2.0, 0; cinder_shade 0.6, 0; gnashing_coffer 0.0, 0 |
| 9 | 8.9 | 0 | 0 | 0.9 | 6.9 | 93.1 | banshee 0.7, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| doorways | 6.3 | 0 | 0 | 0.8 | 32.3 | 67.7 | banshee 0.8, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |

### expert, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 6.9 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 7.9 | 0 | 0 | 3.8 | 27.8 | 72.2 | banshee 3.4, 0; cinder_shade 0.4, 0 |
| 4 | 7.3 | 0 | 0 | 0.5 | 58.2 | 41.8 | banshee 0.1, 0; hollow_warden 0.3, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 5 | 10.7 | 0 | 0 | 0.6 | 34.8 | 65.2 | banshee 0.5, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 6 | 11.8 | 0 | 0 | 0.4 | 92.8 | 7.2 | banshee 0.2, 0; gnashing_coffer 0.2, 0 |
| 7 | 10.3 | 0 | 0 | 4.7 | 25.1 | 74.9 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 4.5, 0 |
| 8 | 20.6 | 1 | 0 | 3.8 | 13.4 | 86.6 | banshee 2.5, 0; cinder_shade 1.3, 1; gnashing_coffer 0.0, 0 |
| 9 | 10.0 | 2 | 0 | 2.2 | 23.7 | 76.3 | banshee 1.7, 0; hollow_warden 0.5, 1; cinder_shade 0.0, 1 |
| doorways | 6.8 | 1 | 0 | 1.9 | 37.2 | 62.8 | banshee 1.6, 0; hollow_warden 0.2, 1; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |

### expert, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.1 | 0 | 0 | 1.6 | 0.0 | 100.0 | banshee 1.6, 0 |
| 2 | 7.1 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 10.5 | 0 | 0 | 9.8 | 36.6 | 63.4 | banshee 9.3, 0; cinder_shade 0.6, 0 |
| 4 | 6.0 | 1 | 0 | 0.5 | 45.6 | 54.4 | banshee 0.2, 0; hollow_warden 0.3, 1; gnashing_coffer 0.0, 0 |
| 5 | 14.7 | 4 | 0 | 1.7 | 38.0 | 62.0 | banshee 1.4, 3; cinder_shade 0.2, 0; gnashing_coffer 0.2, 1 |
| 6 | 13.7 | 1 | 0 | 4.6 | 77.9 | 22.1 | banshee 0.2, 0; cinder_shade 0.4, 1; gnashing_coffer 4.0, 0 |
| 7 | 8.0 | 203 | 0 | 5.0 | 27.2 | 72.8 | banshee 0.5, 14; cinder_shade 0.0, 0; gnashing_coffer 4.5, 189 |
| 8 | 23.8 | 63 | 0 | 12.7 | 24.5 | 75.5 | banshee 7.8, 28; cinder_shade 3.8, 35; gnashing_coffer 1.1, 0 |
| 9 | 8.9 | 61 | 0 | 4.5 | 45.8 | 54.2 | banshee 3.4, 36; hollow_warden 0.5, 20; cinder_shade 0.3, 5; gnashing_coffer 0.3, 0 |
| doorways | 6.9 | 6 | 0 | 0.9 | 57.7 | 42.3 | banshee 0.4, 0; hollow_warden 0.2, 0; cinder_shade 0.1, 1; gnashing_coffer 0.2, 5 |

### sword_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.1 | 0 | 0 | 2.5 | 100.0 | 0.0 | banshee 2.5, 0 |
| 3 | 8.9 | 0 | 0 | 0.7 | 100.0 | 0.0 | cinder_shade 0.7, 0 |
| 4 | 9.6 | 11 | 0 | 8.2 | 100.0 | 0.0 | hollow_warden 6.7, 7; cinder_shade 0.0, 0; gnashing_coffer 1.5, 4 |
| 5 | 14.2 | 81 | 0 | 15.0 | 100.0 | 0.0 | banshee 8.7, 54; cinder_shade 0.0, 0; gnashing_coffer 6.3, 27 |
| 6 | 6.5 | 0 | 0 | 0.0 | - | - | - |
| 7 | 8.4 | 0 | 0 | 3.4 | 100.0 | 0.0 | banshee 2.7, 0; cinder_shade 0.1, 0; gnashing_coffer 0.6, 0 |
| 8 | 13.5 | 13 | 0 | 5.7 | 100.0 | 0.0 | banshee 2.9, 5; cinder_shade 2.1, 6; gnashing_coffer 0.7, 2 |
| 9 | 9.4 | 172 | 0 | 10.5 | 100.0 | 0.0 | banshee 1.6, 13; hollow_warden 6.7, 107; cinder_shade 2.3, 52; gnashing_coffer 0.0, 0 |
| doorways | 4.1 | 0 | 0 | 0.2 | 100.0 | 0.0 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |

### sword_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.3 | 0 | 0 | 3.0 | 100.0 | 0.0 | banshee 3.0, 0 |
| 3 | 9.8 | 0 | 0 | 4.0 | 100.0 | 0.0 | cinder_shade 4.0, 0 |
| 4 | 1.9 | 12 | 0 | 1.4 | 100.0 | 0.0 | hollow_warden 1.2, 12; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 5 | 5.8 | 828 | 0 | 22.0 | 100.0 | 0.0 | banshee 12.2, 438; gnashing_coffer 9.8, 390 |
| 6 | 5.0 | 0 | 0 | 0.0 | - | - | - |
| 7 | 1.3 | 6 | 0 | 1.1 | 100.0 | 0.0 | banshee 0.7, 0; cinder_shade 0.1, 4; gnashing_coffer 0.2, 2 |
| 8 | 2.3 | 34 | 0 | 1.9 | 100.0 | 0.0 | banshee 0.9, 15; cinder_shade 0.6, 19; gnashing_coffer 0.3, 0 |
| 9 | 1.0 | 73 | 0 | 1.9 | 100.0 | 0.0 | banshee 0.4, 7; hollow_warden 1.1, 47; cinder_shade 0.4, 19 |
| doorways | 1.5 | 0 | 0 | 0.1 | 100.0 | 0.0 | gnashing_coffer 0.1, 0 |

### sword_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.6 | 0 | 0 | 4.8 | 100.0 | 0.0 | banshee 4.8, 0 |
| 3 | 10.1 | 0 | 0 | 3.9 | 100.0 | 0.0 | cinder_shade 3.9, 0 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 2.7 | 1000 | 0 | 21.4 | 100.0 | 0.0 | banshee 14.4, 756; gnashing_coffer 7.0, 244 |
| 6 | 4.4 | 0 | 0 | 0.0 | - | - | - |
| 7 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 8 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.1 | 0 | 0 | 0.0 | - | - | - |

### fireball_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 7.3 | 0.0 | 100.0 | banshee 7.3, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 7.0 | 1 | 0 | 1.7 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 1.7, 1; gnashing_coffer 0.0, 0 |
| 4 | 13.6 | 43 | 0 | 2.9 | 0.0 | 100.0 | banshee 1.6, 22; hollow_warden 0.8, 17; cinder_shade 0.0, 0; gnashing_coffer 0.6, 4 |
| 5 | 17.2 | 32 | 0 | 8.7 | 0.0 | 100.0 | banshee 7.0, 20; cinder_shade 0.0, 2; gnashing_coffer 1.6, 10 |
| 6 | 8.7 | 4 | 0 | 0.7 | 0.0 | 100.0 | banshee 0.3, 4; cinder_shade 0.1, 0; gnashing_coffer 0.4, 0 |
| 7 | 8.3 | 77 | 0 | 4.2 | 0.0 | 100.0 | banshee 1.2, 30; hollow_warden 0.0, 0; cinder_shade 0.5, 6; gnashing_coffer 2.4, 41 |
| 8 | 18.2 | 150 | 0 | 9.9 | 0.0 | 100.0 | banshee 6.9, 95; hollow_warden 0.0, 1; cinder_shade 2.4, 43; gnashing_coffer 0.6, 11 |
| 9 | 9.7 | 77 | 0 | 3.7 | 0.0 | 100.0 | banshee 2.7, 41; hollow_warden 0.3, 8; cinder_shade 0.6, 25; gnashing_coffer 0.1, 3 |
| doorways | 5.8 | 16 | 0 | 0.8 | 0.0 | 100.0 | banshee 0.4, 10; hollow_warden 0.0, 1; cinder_shade 0.2, 4; gnashing_coffer 0.1, 1 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 14.6 | 1 | 0 | 9.8 | 0.0 | 100.0 | banshee 9.8, 1 |
| 2 | 3.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | gnashing_coffer 0.0, 0 |
| 3 | 7.0 | 7 | 0 | 2.3 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 2.3, 7; gnashing_coffer 0.0, 0 |
| 4 | 2.9 | 118 | 0 | 1.3 | 0.0 | 100.0 | banshee 0.5, 20; hollow_warden 0.5, 68; cinder_shade 0.0, 1; gnashing_coffer 0.3, 29 |
| 5 | 10.6 | 501 | 0 | 13.4 | 0.0 | 100.0 | banshee 12.1, 378; cinder_shade 0.0, 0; gnashing_coffer 1.3, 123 |
| 6 | 6.9 | 1 | 0 | 3.5 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 3.5, 1 |
| 7 | 1.4 | 70 | 0 | 1.4 | 0.0 | 100.0 | banshee 0.5, 20; cinder_shade 0.1, 4; gnashing_coffer 0.8, 46 |
| 8 | 4.2 | 208 | 0 | 4.6 | 0.0 | 100.0 | banshee 3.5, 148; cinder_shade 1.1, 49; gnashing_coffer 0.1, 11 |
| 9 | 1.2 | 24 | 0 | 0.5 | 0.0 | 100.0 | banshee 0.4, 15; hollow_warden 0.0, 1; cinder_shade 0.1, 7; gnashing_coffer 0.0, 1 |
| doorways | 2.3 | 18 | 0 | 0.9 | 0.0 | 100.0 | banshee 0.1, 8; hollow_warden 0.0, 1; cinder_shade 0.0, 1; gnashing_coffer 0.7, 8 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 15.9 | 60 | 0 | 17.2 | 0.0 | 100.0 | banshee 17.2, 60 |
| 2 | 3.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 6.7 | 76 | 0 | 3.2 | 0.0 | 100.0 | cinder_shade 3.2, 76 |
| 4 | 0.1 | 33 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.0, 5; hollow_warden 0.0, 3; gnashing_coffer 0.1, 25 |
| 5 | 2.0 | 796 | 0 | 11.5 | 0.0 | 100.0 | banshee 9.3, 622; gnashing_coffer 2.1, 174 |
| 6 | 4.8 | 13 | 0 | 5.1 | 0.0 | 100.0 | cinder_shade 0.1, 6; gnashing_coffer 5.1, 7 |
| 7 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 8 | 0.0 | 1 | 0 | 0.0 | 0.0 | 100.0 | cinder_shade 0.0, 1 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.1 | 21 | 0 | 0.2 | 0.0 | 100.0 | cinder_shade 0.1, 13; gnashing_coffer 0.0, 8 |
