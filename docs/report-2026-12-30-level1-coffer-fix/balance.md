# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=9ab5fe418f4bc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: 4761b26f7300a0f4cdda4017d6f8542249064450
- Took: 886.1 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | reported only | 1.9 | 1.2 to 2.9 | - |
| beginner | medium | reported only | 0.0 | 0.0 to 0.4 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 99.8 | 99.3 to 99.9 | missed |
| regular | medium | 60% to 70% | 70.7 | 67.8 to 73.4 | cannot tell |
| regular | hard | 30% to 40% | 0.0 | 0.0 to 0.4 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.9 | 99.4 to 100.0 | met |
| expert | hard | at least 60% | 83.1 | 80.7 to 85.3 | met |
| sword_only | easy | at most 60% | 80.3 | 77.7 to 82.6 | missed |
| sword_only | medium | at most 30% | 20.1 | 17.7 to 22.7 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 67.9 | 64.9 to 70.7 | missed |
| fireball_only | medium | at most 30% | 9.2 | 7.6 to 11.2 | met |
| fireball_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 19 | 981 | 0 | 1.9 | 110.7 | 23.5 | 0.0 |
| beginner | medium | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| regular | easy | 1000 | 998 | 2 | 0 | 99.8 | 97.7 | 20.1 | 0.0 |
| regular | medium | 1000 | 707 | 293 | 0 | 70.7 | 124.4 | 14.3 | 0.0 |
| regular | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 94.0 | 29.1 | 1.6 |
| expert | medium | 1000 | 999 | 1 | 0 | 99.9 | 104.7 | 29.3 | 1.8 |
| expert | hard | 1000 | 831 | 169 | 0 | 83.1 | 115.0 | 24.6 | 2.0 |
| sword_only | easy | 1000 | 803 | 197 | 0 | 80.3 | 87.0 | 19.3 | 0.0 |
| sword_only | medium | 1000 | 201 | 799 | 0 | 20.1 | 98.7 | 11.9 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 679 | 321 | 0 | 67.9 | 154.5 | 19.3 | 0.0 |
| fireball_only | medium | 1000 | 92 | 908 | 0 | 9.2 | 177.3 | 12.9 | 0.0 |
| fireball_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 10.1 | 19.9 | 80.1 | banshee 10.1, 0 |
| 2 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.4 | 0 | 0 | 1.1 | 72.1 | 27.9 | cinder_shade 1.1, 0 |
| 4 | 0.5 | 74 | 0 | 0.5 | 76.3 | 23.7 | banshee 0.0, 7; hollow_warden 0.5, 67 |
| 5 | 4.5 | 27 | 0 | 2.2 | 74.4 | 25.6 | banshee 2.1, 24; hollow_warden 0.0, 2; cinder_shade 0.0, 1; gnashing_coffer 0.0, 0 |
| 6 | 11.1 | 7 | 0 | 6.9 | 12.2 | 87.8 | banshee 6.9, 7; gnashing_coffer 0.1, 0 |
| 7 | 1.9 | 112 | 0 | 1.1 | 59.5 | 40.5 | banshee 0.9, 77; hollow_warden 0.2, 27; cinder_shade 0.0, 0; gnashing_coffer 0.1, 8 |
| 8 | 7.0 | 462 | 0 | 5.2 | 81.6 | 18.4 | banshee 3.4, 283; hollow_warden 0.1, 9; cinder_shade 1.7, 170 |
| 9 | 1.9 | 228 | 0 | 1.6 | 50.8 | 49.2 | banshee 0.7, 96; hollow_warden 0.8, 122; cinder_shade 0.1, 10 |
| doorways | 3.8 | 71 | 0 | 1.4 | 16.5 | 83.5 | banshee 1.3, 67; hollow_warden 0.0, 3; cinder_shade 0.0, 1 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 15.7 | 31.6 | 68.4 | banshee 15.7, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.6 | 0 | 0 | 2.2 | 64.1 | 35.9 | cinder_shade 2.2, 0 |
| 4 | 0.0 | 2 | 0 | 0.0 | 100.0 | 0.0 | hollow_warden 0.0, 2 |
| 5 | 2.3 | 202 | 0 | 2.0 | 88.5 | 11.5 | banshee 2.0, 202 |
| 6 | 9.8 | 343 | 0 | 6.7 | 11.8 | 88.2 | banshee 6.7, 343 |
| 7 | 0.0 | 12 | 0 | 0.0 | 74.4 | 25.6 | banshee 0.0, 10; gnashing_coffer 0.0, 2 |
| 8 | 1.7 | 362 | 0 | 1.8 | 92.2 | 7.8 | banshee 1.4, 257; cinder_shade 0.4, 104; gnashing_coffer 0.0, 1 |
| 9 | 0.0 | 12 | 0 | 0.0 | 39.5 | 60.5 | banshee 0.0, 8; hollow_warden 0.0, 1; cinder_shade 0.0, 3 |
| doorways | 2.1 | 67 | 0 | 1.5 | 34.6 | 65.4 | banshee 1.5, 67 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.8 | 0 | 0 | 22.2 | 38.4 | 61.6 | banshee 22.2, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.6 | 295 | 0 | 4.4 | 47.0 | 53.0 | cinder_shade 4.4, 295 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 0.2 | 87 | 0 | 0.6 | 98.4 | 1.6 | banshee 0.6, 87 |
| 6 | 4.9 | 493 | 0 | 2.4 | 9.8 | 90.2 | banshee 2.4, 493 |
| 7 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 8 | 0.0 | 5 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 5 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 0.8 | 120 | 0 | 0.5 | 49.6 | 50.4 | banshee 0.5, 120 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.9 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.6 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.6 | 0 | 0 | 1.3 | 0.0 | 100.0 | cinder_shade 1.3, 0 |
| 4 | 14.6 | 0 | 0 | 2.8 | 40.3 | 59.7 | hollow_warden 2.8, 0 |
| 5 | 9.0 | 0 | 0 | 2.1 | 28.2 | 71.8 | banshee 2.1, 0 |
| 6 | 8.7 | 0 | 0 | 4.2 | 72.7 | 27.3 | cinder_shade 0.1, 0; gnashing_coffer 4.1, 0 |
| 7 | 10.8 | 0 | 0 | 3.7 | 65.0 | 35.0 | banshee 0.4, 0; cinder_shade 0.9, 0; gnashing_coffer 2.4, 0 |
| 8 | 16.7 | 0 | 0 | 7.1 | 57.5 | 42.5 | banshee 4.5, 0; cinder_shade 2.5, 0 |
| 9 | 11.7 | 2 | 0 | 6.2 | 53.7 | 46.3 | banshee 2.5, 0; hollow_warden 3.6, 2; cinder_shade 0.0, 0 |
| doorways | 10.1 | 0 | 0 | 7.7 | 34.1 | 65.9 | banshee 7.2, 0; cinder_shade 0.4, 0 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.9 | 0 | 0 | 3.0 | 37.9 | 62.1 | banshee 3.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.7 | 0 | 0 | 1.8 | 0.0 | 100.0 | cinder_shade 1.8, 0 |
| 4 | 15.2 | 26 | 0 | 5.6 | 52.3 | 47.7 | hollow_warden 5.6, 26 |
| 5 | 16.1 | 0 | 0 | 2.7 | 38.0 | 62.0 | banshee 2.7, 0; cinder_shade 0.0, 0 |
| 6 | 14.5 | 0 | 0 | 7.4 | 65.1 | 34.9 | cinder_shade 0.4, 0; gnashing_coffer 6.9, 0 |
| 7 | 11.1 | 75 | 0 | 8.5 | 70.5 | 29.5 | banshee 1.7, 29; cinder_shade 0.7, 0; gnashing_coffer 6.1, 46 |
| 8 | 21.2 | 8 | 0 | 11.9 | 38.7 | 61.3 | banshee 6.6, 5; cinder_shade 5.3, 3 |
| 9 | 10.3 | 178 | 0 | 11.1 | 68.3 | 31.7 | banshee 2.7, 5; hollow_warden 8.4, 172; cinder_shade 0.0, 1 |
| doorways | 11.3 | 6 | 0 | 10.0 | 59.7 | 40.3 | banshee 9.4, 6; cinder_shade 0.6, 0 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.3 | 0 | 0 | 5.8 | 50.3 | 49.7 | banshee 5.8, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.1 | 0 | 0 | 3.9 | 0.0 | 100.0 | cinder_shade 3.9, 0 |
| 4 | 13.4 | 332 | 0 | 12.2 | 67.2 | 32.8 | banshee 2.4, 62; hollow_warden 9.8, 270 |
| 5 | 10.6 | 0 | 0 | 5.2 | 50.7 | 49.3 | banshee 5.2, 0 |
| 6 | 12.8 | 46 | 0 | 12.9 | 74.0 | 26.0 | gnashing_coffer 12.9, 46 |
| 7 | 3.8 | 307 | 0 | 5.4 | 59.7 | 40.3 | banshee 2.3, 168; cinder_shade 0.4, 15; gnashing_coffer 2.7, 124 |
| 8 | 3.5 | 291 | 0 | 3.9 | 38.9 | 61.1 | banshee 2.7, 212; cinder_shade 1.2, 79 |
| 9 | 0.0 | 7 | 0 | 0.0 | 54.2 | 45.8 | banshee 0.0, 3; hollow_warden 0.0, 4 |
| doorways | 6.9 | 17 | 0 | 10.7 | 38.3 | 61.7 | banshee 10.6, 17; cinder_shade 0.1, 0 |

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
| 8 | 16.7 | 0 | 0 | 2.2 | 13.2 | 86.8 | banshee 1.7, 0; cinder_shade 0.5, 0 |
| 9 | 8.7 | 0 | 0 | 0.3 | 3.7 | 96.3 | banshee 0.1, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0 |
| doorways | 6.7 | 0 | 0 | 1.2 | 25.5 | 74.5 | banshee 1.1, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0 |

### expert, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 7.9 | 0 | 0 | 3.8 | 28.7 | 71.3 | banshee 3.4, 0; cinder_shade 0.4, 0 |
| 4 | 6.1 | 0 | 0 | 0.4 | 18.3 | 81.7 | banshee 0.3, 0; hollow_warden 0.1, 0 |
| 5 | 14.5 | 0 | 0 | 0.0 | 19.9 | 80.1 | - |
| 6 | 12.7 | 0 | 0 | 0.6 | 70.5 | 29.5 | banshee 0.3, 0; gnashing_coffer 0.3, 0 |
| 7 | 12.7 | 1 | 0 | 0.3 | 36.3 | 63.7 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 1 |
| 8 | 20.9 | 0 | 0 | 4.1 | 12.0 | 88.0 | banshee 2.9, 0; cinder_shade 1.2, 0 |
| 9 | 9.3 | 0 | 0 | 0.5 | 17.4 | 82.6 | banshee 0.1, 0; hollow_warden 0.4, 0 |
| doorways | 7.9 | 0 | 0 | 2.2 | 37.4 | 62.6 | banshee 1.7, 0; hollow_warden 0.4, 0; cinder_shade 0.0, 0 |

### expert, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.1 | 0 | 0 | 1.6 | 0.0 | 100.0 | banshee 1.6, 0 |
| 2 | 7.1 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 10.5 | 1 | 0 | 9.8 | 35.7 | 64.3 | banshee 9.2, 0; cinder_shade 0.6, 1 |
| 4 | 4.5 | 0 | 0 | 0.4 | 26.3 | 73.7 | banshee 0.3, 0; hollow_warden 0.1, 0 |
| 5 | 16.5 | 0 | 0 | 1.9 | 12.3 | 87.7 | banshee 1.7, 0; cinder_shade 0.2, 0 |
| 6 | 14.9 | 0 | 0 | 1.3 | 68.7 | 31.3 | banshee 0.7, 0; cinder_shade 0.1, 0; gnashing_coffer 0.5, 0 |
| 7 | 8.2 | 47 | 0 | 1.1 | 46.5 | 53.5 | banshee 0.9, 29; cinder_shade 0.0, 4; gnashing_coffer 0.2, 14 |
| 8 | 20.8 | 111 | 0 | 13.0 | 29.4 | 70.6 | banshee 10.4, 66; cinder_shade 2.5, 42; gnashing_coffer 0.0, 3 |
| 9 | 9.2 | 1 | 0 | 2.3 | 48.9 | 51.1 | banshee 1.9, 1; hollow_warden 0.4, 0 |
| doorways | 7.4 | 9 | 0 | 0.6 | 43.0 | 57.0 | banshee 0.3, 4; hollow_warden 0.3, 0; cinder_shade 0.1, 4; gnashing_coffer 0.0, 1 |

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
| 1 | 16.8 | 0 | 0 | 7.3 | 0.0 | 100.0 | banshee 7.3, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 14.8 | 1 | 0 | 3.4 | 0.0 | 100.0 | banshee 0.1, 1; cinder_shade 1.7, 0; gnashing_coffer 1.6, 0 |
| 4 | 13.4 | 4 | 0 | 1.2 | 0.0 | 100.0 | banshee 1.2, 3; cinder_shade 0.0, 1; gnashing_coffer 0.0, 0 |
| 5 | 20.3 | 17 | 0 | 1.8 | 0.0 | 100.0 | banshee 1.8, 13; cinder_shade 0.1, 4; gnashing_coffer 0.0, 0 |
| 6 | 24.8 | 5 | 0 | 12.0 | 0.0 | 100.0 | banshee 8.0, 3; cinder_shade 0.1, 0; gnashing_coffer 4.0, 2 |
| 7 | 8.3 | 58 | 0 | 3.6 | 0.0 | 100.0 | banshee 1.3, 23; cinder_shade 0.6, 8; gnashing_coffer 1.6, 27 |
| 8 | 21.5 | 119 | 0 | 11.0 | 0.0 | 100.0 | banshee 7.7, 67; cinder_shade 2.7, 40; gnashing_coffer 0.6, 12 |
| 9 | 11.1 | 111 | 0 | 4.6 | 0.0 | 100.0 | banshee 3.5, 55; hollow_warden 0.4, 20; cinder_shade 0.7, 32; gnashing_coffer 0.1, 4 |
| doorways | 7.7 | 6 | 0 | 0.7 | 0.0 | 100.0 | banshee 0.4, 3; hollow_warden 0.0, 0; cinder_shade 0.2, 2; gnashing_coffer 0.0, 1 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 14.6 | 0 | 0 | 9.9 | 0.0 | 100.0 | banshee 9.9, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 18.6 | 182 | 0 | 9.2 | 0.0 | 100.0 | banshee 0.0, 3; cinder_shade 2.3, 1; gnashing_coffer 6.9, 178 |
| 4 | 4.6 | 18 | 0 | 1.1 | 0.0 | 100.0 | banshee 1.1, 16; hollow_warden 0.1, 1; gnashing_coffer 0.0, 1 |
| 5 | 18.2 | 208 | 0 | 8.8 | 0.0 | 100.0 | banshee 8.8, 207; hollow_warden 0.0, 1; cinder_shade 0.0, 0 |
| 6 | 19.7 | 52 | 0 | 11.7 | 0.0 | 100.0 | banshee 6.8, 39; cinder_shade 0.0, 1; gnashing_coffer 5.0, 12 |
| 7 | 2.8 | 72 | 0 | 1.8 | 0.0 | 100.0 | banshee 0.7, 28; hollow_warden 0.0, 0; cinder_shade 0.3, 2; gnashing_coffer 0.6, 42 |
| 8 | 8.0 | 298 | 0 | 7.6 | 0.0 | 100.0 | banshee 5.5, 199; cinder_shade 1.9, 78; gnashing_coffer 0.3, 21 |
| 9 | 1.9 | 65 | 0 | 0.9 | 0.0 | 100.0 | banshee 0.7, 45; hollow_warden 0.0, 3; cinder_shade 0.1, 14; gnashing_coffer 0.0, 3 |
| doorways | 3.7 | 13 | 0 | 0.3 | 0.0 | 100.0 | banshee 0.3, 8; cinder_shade 0.1, 5 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 15.8 | 72 | 0 | 17.1 | 0.0 | 100.0 | banshee 17.1, 69; cinder_shade 0.0, 1; gnashing_coffer 0.0, 2 |
| 2 | 3.0 | 0 | 0 | 0.1 | 0.0 | 100.0 | cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| 3 | 8.8 | 664 | 0 | 7.6 | 0.0 | 100.0 | banshee 0.0, 2; cinder_shade 3.3, 83; gnashing_coffer 4.3, 579 |
| 4 | 0.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 5 | 0.2 | 9 | 0 | 0.2 | 0.0 | 100.0 | banshee 0.2, 9 |
| 6 | 2.1 | 229 | 0 | 5.3 | 0.0 | 100.0 | banshee 0.3, 6; cinder_shade 0.1, 6; gnashing_coffer 4.9, 217 |
| 7 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 8 | 0.0 | 1 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.0, 1 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.0 | 25 | 0 | 0.2 | 0.0 | 100.0 | banshee 0.0, 1; cinder_shade 0.1, 12; gnashing_coffer 0.1, 12 |
