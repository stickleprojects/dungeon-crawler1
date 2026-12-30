# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=9ab5fe418f4bc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: eb6acfeed56fda0a2070299dc8c6cbaad5812be3
- Took: 824.5 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | reported only | 85.6 | 83.3 to 87.6 | - |
| beginner | medium | reported only | 6.1 | 4.8 to 7.8 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 99.4 | 98.7 to 99.7 | missed |
| regular | medium | 60% to 70% | 90.6 | 88.6 to 92.3 | missed |
| regular | hard | 30% to 40% | 26.5 | 23.9 to 29.3 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.9 | 99.4 to 100.0 | met |
| expert | hard | at least 60% | 83.1 | 80.7 to 85.3 | met |
| sword_only | easy | at most 60% | 80.3 | 77.7 to 82.6 | missed |
| sword_only | medium | at most 30% | 20.1 | 17.7 to 22.7 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 99.5 | 98.8 to 99.8 | missed |
| fireball_only | medium | at most 30% | 78.4 | 75.7 to 80.8 | missed |
| fireball_only | hard | at most 10% | 69.3 | 66.4 to 72.1 | missed |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 856 | 144 | 0 | 85.6 | 89.3 | 24.8 | 0.0 |
| beginner | medium | 1000 | 61 | 939 | 0 | 6.1 | 102.2 | 26.0 | 0.0 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| regular | easy | 1000 | 994 | 6 | 0 | 99.4 | 81.4 | 23.4 | 0.0 |
| regular | medium | 1000 | 906 | 94 | 0 | 90.6 | 99.8 | 20.3 | 0.0 |
| regular | hard | 1000 | 265 | 735 | 0 | 26.5 | 130.5 | 15.6 | 0.0 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 95.4 | 29.2 | 1.6 |
| expert | medium | 1000 | 999 | 1 | 0 | 99.9 | 108.8 | 29.7 | 1.8 |
| expert | hard | 1000 | 831 | 169 | 0 | 83.1 | 120.2 | 25.3 | 2.0 |
| sword_only | easy | 1000 | 803 | 197 | 0 | 80.3 | 87.0 | 19.3 | 0.0 |
| sword_only | medium | 1000 | 201 | 799 | 0 | 20.1 | 98.7 | 11.9 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 995 | 5 | 0 | 99.5 | 86.9 | 24.8 | 0.0 |
| fireball_only | medium | 1000 | 784 | 216 | 0 | 78.4 | 106.3 | 19.6 | 0.0 |
| fireball_only | hard | 1000 | 693 | 307 | 0 | 69.3 | 138.9 | 19.3 | 0.0 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.5 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.8 | 0 | 0 | 2.2 | 7.2 | 92.8 | cinder_shade 2.2, 0 |
| 4 | 5.8 | 23 | 0 | 2.5 | 60.3 | 39.7 | hollow_warden 2.5, 23 |
| 5 | 9.5 | 0 | 0 | 1.9 | 53.6 | 46.4 | banshee 1.9, 0 |
| 6 | 10.9 | 0 | 0 | 0.1 | 1.1 | 98.9 | gnashing_coffer 0.1, 0 |
| 7 | 11.9 | 12 | 0 | 2.4 | 35.4 | 64.6 | banshee 1.4, 4; gnashing_coffer 1.0, 8 |
| 8 | 14.8 | 9 | 0 | 5.1 | 48.0 | 52.0 | banshee 2.1, 1; cinder_shade 3.0, 8; gnashing_coffer 0.0, 0 |
| 9 | 9.1 | 89 | 0 | 5.9 | 52.6 | 47.4 | banshee 1.0, 10; hollow_warden 4.5, 70; cinder_shade 0.5, 9 |
| doorways | 6.5 | 11 | 0 | 1.3 | 3.9 | 96.1 | banshee 1.1, 7; hollow_warden 0.1, 4; cinder_shade 0.1, 0 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.5 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.7 | 0 | 0 | 2.8 | 0.0 | 100.0 | cinder_shade 2.8, 0 |
| 4 | 1.2 | 217 | 0 | 2.3 | 84.4 | 15.6 | hollow_warden 2.3, 217 |
| 5 | 6.2 | 0 | 0 | 4.0 | 51.6 | 48.4 | banshee 4.0, 0; gnashing_coffer 0.0, 0 |
| 6 | 5.3 | 0 | 0 | 0.1 | 0.0 | 100.0 | gnashing_coffer 0.1, 0 |
| 7 | 4.9 | 96 | 0 | 2.4 | 46.0 | 54.0 | banshee 1.9, 69; hollow_warden 0.3, 16; cinder_shade 0.0, 0; gnashing_coffer 0.3, 11 |
| 8 | 11.2 | 89 | 0 | 7.6 | 55.6 | 44.4 | banshee 2.5, 31; cinder_shade 5.1, 57; gnashing_coffer 0.0, 1 |
| 9 | 4.9 | 468 | 0 | 7.2 | 41.6 | 58.4 | banshee 1.9, 60; hollow_warden 4.0, 361; cinder_shade 1.2, 47 |
| doorways | 5.0 | 69 | 0 | 3.7 | 15.6 | 84.4 | banshee 3.0, 37; hollow_warden 0.5, 30; cinder_shade 0.2, 2 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.3 | 0 | 0 | 1.6 | 0.0 | 100.0 | banshee 1.6, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.6 | 0 | 0 | 6.4 | 14.4 | 85.6 | cinder_shade 6.4, 0 |
| 4 | 0.0 | 6 | 0 | 0.0 | 100.0 | 0.0 | hollow_warden 0.0, 6 |
| 5 | 4.5 | 329 | 0 | 10.5 | 85.1 | 14.9 | banshee 10.5, 326; cinder_shade 0.0, 3 |
| 6 | 5.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 0 |
| 7 | 0.3 | 95 | 0 | 0.4 | 16.4 | 83.6 | banshee 0.4, 86; hollow_warden 0.0, 3; cinder_shade 0.0, 2; gnashing_coffer 0.0, 4 |
| 8 | 6.6 | 417 | 0 | 9.8 | 71.1 | 28.9 | banshee 6.8, 201; cinder_shade 3.1, 215; gnashing_coffer 0.0, 1 |
| 9 | 0.1 | 30 | 0 | 0.1 | 22.3 | 77.7 | banshee 0.1, 18; hollow_warden 0.0, 11; cinder_shade 0.0, 1 |
| doorways | 2.0 | 123 | 0 | 1.2 | 13.0 | 87.0 | banshee 1.2, 117; hollow_warden 0.0, 3; cinder_shade 0.0, 3 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.8 | 0 | 0 | 1.8 | 0.0 | 100.0 | cinder_shade 1.8, 0 |
| 4 | 12.1 | 0 | 0 | 0.6 | 1.4 | 98.6 | hollow_warden 0.6, 0 |
| 5 | 5.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 6 | 7.0 | 0 | 0 | 4.0 | 69.4 | 30.6 | gnashing_coffer 4.0, 0 |
| 7 | 9.9 | 0 | 0 | 3.8 | 38.4 | 61.6 | cinder_shade 1.4, 0; gnashing_coffer 2.4, 0 |
| 8 | 13.9 | 0 | 0 | 2.5 | 1.1 | 98.9 | banshee 0.5, 0; cinder_shade 2.0, 0 |
| 9 | 10.2 | 6 | 0 | 1.2 | 1.5 | 98.5 | banshee 0.2, 0; hollow_warden 0.3, 1; cinder_shade 0.7, 5 |
| doorways | 6.6 | 0 | 0 | 0.2 | 0.6 | 99.4 | banshee 0.0, 0; cinder_shade 0.2, 0 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.8 | 0 | 0 | 2.3 | 0.0 | 100.0 | cinder_shade 2.3, 0 |
| 4 | 13.3 | 0 | 0 | 5.1 | 13.4 | 86.6 | hollow_warden 5.1, 0 |
| 5 | 7.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | cinder_shade 0.0, 0 |
| 6 | 8.4 | 0 | 0 | 7.0 | 61.2 | 38.8 | cinder_shade 0.0, 0; gnashing_coffer 7.0, 0 |
| 7 | 12.5 | 1 | 0 | 6.5 | 37.7 | 62.3 | banshee 0.1, 1; cinder_shade 1.5, 0; gnashing_coffer 4.9, 0 |
| 8 | 20.7 | 3 | 0 | 7.0 | 6.2 | 93.8 | banshee 2.0, 0; hollow_warden 0.1, 1; cinder_shade 4.9, 2 |
| 9 | 12.2 | 88 | 0 | 3.9 | 3.5 | 96.5 | banshee 1.5, 7; hollow_warden 0.8, 31; cinder_shade 1.6, 50 |
| doorways | 7.7 | 2 | 0 | 0.6 | 5.4 | 94.6 | banshee 0.2, 0; hollow_warden 0.0, 1; cinder_shade 0.4, 1 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.3 | 0 | 0 | 1.6 | 0.0 | 100.0 | banshee 1.6, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.9 | 0 | 0 | 2.8 | 0.0 | 100.0 | cinder_shade 2.8, 0 |
| 4 | 11.0 | 12 | 0 | 7.5 | 30.6 | 69.4 | hollow_warden 7.5, 12; cinder_shade 0.0, 0 |
| 5 | 13.8 | 6 | 0 | 0.9 | 0.3 | 99.7 | banshee 0.8, 4; cinder_shade 0.1, 2 |
| 6 | 15.5 | 6 | 0 | 13.5 | 43.1 | 56.9 | cinder_shade 0.7, 0; gnashing_coffer 12.9, 6 |
| 7 | 10.0 | 493 | 0 | 12.6 | 42.0 | 58.0 | banshee 0.4, 72; cinder_shade 1.5, 0; gnashing_coffer 10.8, 421 |
| 8 | 14.8 | 60 | 0 | 11.6 | 11.1 | 88.9 | banshee 5.8, 28; cinder_shade 5.7, 31; gnashing_coffer 0.1, 1 |
| 9 | 5.9 | 130 | 0 | 3.3 | 7.4 | 92.6 | banshee 1.6, 35; hollow_warden 0.6, 42; cinder_shade 1.1, 53 |
| doorways | 7.6 | 28 | 0 | 5.1 | 14.2 | 85.8 | banshee 3.9, 25; hollow_warden 0.0, 1; cinder_shade 1.1, 2 |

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
| 1 | 6.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 9.7 | 0 | 0 | 1.8 | 0.0 | 100.0 | cinder_shade 1.8, 0 |
| 4 | 12.8 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 5 | 6.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 6 | 9.7 | 0 | 0 | 4.0 | 0.0 | 100.0 | gnashing_coffer 4.0, 0 |
| 7 | 10.6 | 0 | 0 | 1.3 | 0.0 | 100.0 | cinder_shade 1.3, 0 |
| 8 | 11.8 | 0 | 0 | 2.9 | 0.0 | 100.0 | banshee 0.7, 0; cinder_shade 2.3, 0 |
| 9 | 10.4 | 5 | 0 | 1.4 | 0.0 | 100.0 | banshee 0.4, 0; hollow_warden 0.2, 1; cinder_shade 0.8, 4 |
| doorways | 6.6 | 0 | 0 | 0.2 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.2, 0 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 11.3 | 0 | 0 | 7.4 | 0.0 | 100.0 | cinder_shade 2.3, 0; gnashing_coffer 5.0, 0 |
| 4 | 12.5 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 5 | 9.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | cinder_shade 0.0, 0 |
| 6 | 10.6 | 0 | 0 | 5.0 | 0.0 | 100.0 | gnashing_coffer 5.0, 0 |
| 7 | 16.1 | 0 | 0 | 6.2 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 2.3, 0; gnashing_coffer 3.9, 0 |
| 8 | 15.7 | 4 | 0 | 5.5 | 0.0 | 100.0 | banshee 2.7, 0; hollow_warden 0.0, 1; cinder_shade 2.8, 3 |
| 9 | 12.1 | 212 | 0 | 6.2 | 0.0 | 100.0 | banshee 2.3, 10; hollow_warden 0.6, 50; cinder_shade 3.3, 152 |
| doorways | 7.1 | 0 | 0 | 0.6 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.6, 0 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.8 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 12.2 | 0 | 0 | 9.7 | 0.0 | 100.0 | cinder_shade 3.0, 0; gnashing_coffer 6.8, 0 |
| 4 | 14.6 | 0 | 0 | 1.7 | 0.0 | 100.0 | cinder_shade 0.0, 0; gnashing_coffer 1.7, 0 |
| 5 | 14.6 | 23 | 0 | 0.2 | 0.0 | 100.0 | banshee 0.2, 22; cinder_shade 0.0, 1 |
| 6 | 14.8 | 0 | 0 | 6.9 | 0.0 | 100.0 | cinder_shade 0.5, 0; gnashing_coffer 6.4, 0 |
| 7 | 19.4 | 11 | 0 | 4.5 | 0.0 | 100.0 | banshee 1.5, 1; cinder_shade 2.8, 9; gnashing_coffer 0.2, 1 |
| 8 | 21.6 | 224 | 0 | 14.8 | 0.0 | 100.0 | banshee 9.0, 101; cinder_shade 5.8, 123 |
| 9 | 9.9 | 46 | 0 | 3.7 | 0.0 | 100.0 | banshee 3.3, 22; hollow_warden 0.1, 7; cinder_shade 0.4, 17 |
| doorways | 8.1 | 3 | 0 | 3.1 | 0.0 | 100.0 | banshee 1.1, 0; cinder_shade 1.2, 3; gnashing_coffer 0.8, 0 |
