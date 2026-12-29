# Balance check

**Run at hero.hp 36 and potion 12, which were not kept (30 Dec). The shipped numbers are 30 and 10.**

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=cd6117185bcbc7a9 (shipped)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- Commit: 12e8f589462412d80bf270145c817d544cf888d6
- Took: 846.7 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | reported only | 8.1 | 6.6 to 10.0 | - |
| beginner | medium | reported only | 0.0 | 0.0 to 0.4 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 98.7 | 97.8 to 99.2 | missed |
| regular | medium | 60% to 70% | 69.4 | 66.5 to 72.2 | cannot tell |
| regular | hard | 30% to 40% | 0.0 | 0.0 to 0.4 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.9 | 99.4 to 100.0 | met |
| expert | hard | at least 60% | 83.3 | 80.9 to 85.5 | met |
| sword_only | easy | at most 60% | 88.0 | 85.8 to 89.9 | missed |
| sword_only | medium | at most 30% | 12.6 | 10.7 to 14.8 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 74.4 | 71.6 to 77.0 | missed |
| fireball_only | medium | at most 30% | 14.4 | 12.4 to 16.7 | met |
| fireball_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 81 | 918 | 1 | 8.1 | 113.6 | 28.9 | 0.0 |
| beginner | medium | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| regular | easy | 1000 | 987 | 13 | 0 | 98.7 | 100.7 | 24.0 | 0.0 |
| regular | medium | 1000 | 694 | 306 | 0 | 69.4 | 123.6 | 17.5 | 0.0 |
| regular | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 86.9 | 33.6 | 1.6 |
| expert | medium | 1000 | 999 | 1 | 0 | 99.9 | 97.7 | 32.4 | 1.8 |
| expert | hard | 1000 | 833 | 167 | 0 | 83.3 | 118.9 | 26.8 | 2.0 |
| sword_only | easy | 1000 | 880 | 119 | 1 | 88.0 | 86.7 | 23.5 | 0.0 |
| sword_only | medium | 1000 | 126 | 874 | 0 | 12.6 | 104.5 | 18.3 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 744 | 256 | 0 | 74.4 | 129.5 | 24.7 | 0.0 |
| fireball_only | medium | 1000 | 144 | 856 | 0 | 14.4 | 161.3 | 20.8 | 0.0 |
| fireball_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 10.1 | 19.9 | 80.1 | banshee 10.1, 0 |
| 2 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.4 | 0 | 0 | 1.1 | 72.1 | 27.9 | cinder_shade 1.1, 0 |
| 4 | 1.1 | 73 | 0 | 1.1 | 82.8 | 17.2 | banshee 0.1, 10; hollow_warden 0.9, 63; gnashing_coffer 0.1, 0 |
| 5 | 5.5 | 13 | 0 | 2.6 | 70.4 | 29.6 | banshee 2.2, 7; hollow_warden 0.0, 5; cinder_shade 0.0, 1; gnashing_coffer 0.4, 0 |
| 6 | 11.6 | 3 | 0 | 6.9 | 12.7 | 87.3 | banshee 6.9, 2; gnashing_coffer 0.1, 1 |
| 7 | 3.2 | 139 | 0 | 1.9 | 55.7 | 44.3 | banshee 1.4, 105; hollow_warden 0.3, 23; cinder_shade 0.0, 2; gnashing_coffer 0.1, 9 |
| 8 | 10.7 | 340 | 1 | 7.6 | 74.6 | 25.4 | banshee 4.9, 237; hollow_warden 0.2, 4; cinder_shade 2.5, 98; gnashing_coffer 0.0, 1 |
| 9 | 3.6 | 309 | 0 | 3.3 | 55.1 | 44.9 | banshee 1.3, 108; hollow_warden 1.9, 194; cinder_shade 0.2, 7 |
| doorways | 4.4 | 41 | 0 | 1.7 | 17.8 | 82.2 | banshee 1.6, 36; hollow_warden 0.1, 3; cinder_shade 0.0, 2; gnashing_coffer 0.0, 0 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 15.7 | 31.6 | 68.4 | banshee 15.7, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.6 | 0 | 0 | 2.2 | 64.1 | 35.9 | cinder_shade 2.2, 0 |
| 4 | 0.0 | 3 | 0 | 0.0 | 85.7 | 14.3 | hollow_warden 0.0, 3 |
| 5 | 3.5 | 143 | 0 | 3.1 | 92.0 | 8.0 | banshee 3.1, 143 |
| 6 | 11.0 | 97 | 0 | 7.9 | 16.5 | 83.5 | banshee 7.9, 97 |
| 7 | 0.3 | 70 | 0 | 0.3 | 44.7 | 55.3 | banshee 0.3, 66; hollow_warden 0.0, 2; gnashing_coffer 0.0, 2 |
| 8 | 4.4 | 563 | 0 | 4.7 | 83.5 | 16.5 | banshee 3.2, 344; hollow_warden 0.0, 1; cinder_shade 1.5, 218; gnashing_coffer 0.0, 0 |
| 9 | 0.2 | 50 | 0 | 0.2 | 47.0 | 53.0 | banshee 0.1, 31; hollow_warden 0.0, 17; cinder_shade 0.0, 2 |
| doorways | 2.5 | 74 | 0 | 1.9 | 38.6 | 61.4 | banshee 1.9, 71; cinder_shade 0.0, 3 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.8 | 0 | 0 | 22.2 | 38.4 | 61.6 | banshee 22.2, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.5 | 12 | 0 | 4.8 | 45.0 | 55.0 | cinder_shade 4.8, 12 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 0.6 | 206 | 0 | 1.5 | 99.2 | 0.8 | banshee 1.5, 206 |
| 6 | 7.7 | 495 | 0 | 5.7 | 15.5 | 84.5 | banshee 5.7, 495 |
| 7 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 8 | 0.1 | 49 | 0 | 0.2 | 84.7 | 15.3 | banshee 0.2, 43; cinder_shade 0.0, 6 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.1 | 238 | 0 | 1.7 | 73.2 | 26.8 | banshee 1.7, 238 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.9 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.6 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.6 | 0 | 0 | 1.3 | 0.0 | 100.0 | cinder_shade 1.3, 0 |
| 4 | 14.9 | 0 | 0 | 3.4 | 42.5 | 57.5 | hollow_warden 2.9, 0; cinder_shade 0.0, 0; gnashing_coffer 0.5, 0 |
| 5 | 13.4 | 1 | 0 | 4.5 | 51.3 | 48.7 | banshee 3.1, 1; cinder_shade 0.0, 0; gnashing_coffer 1.3, 0 |
| 6 | 6.8 | 0 | 0 | 3.3 | 37.4 | 62.6 | cinder_shade 0.1, 0; gnashing_coffer 3.2, 0 |
| 7 | 9.3 | 3 | 0 | 4.2 | 35.0 | 65.0 | banshee 0.4, 1; cinder_shade 0.6, 0; gnashing_coffer 3.3, 2 |
| 8 | 17.9 | 8 | 0 | 10.4 | 58.6 | 41.4 | banshee 4.6, 4; cinder_shade 2.9, 1; gnashing_coffer 3.0, 3 |
| 9 | 11.5 | 1 | 0 | 6.0 | 54.1 | 45.9 | banshee 2.4, 0; hollow_warden 3.6, 1; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| doorways | 10.3 | 0 | 0 | 10.7 | 54.8 | 45.2 | banshee 6.5, 0; cinder_shade 0.4, 0; gnashing_coffer 3.7, 0 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.9 | 0 | 0 | 3.0 | 37.9 | 62.1 | banshee 3.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.7 | 0 | 0 | 1.8 | 0.0 | 100.0 | cinder_shade 1.8, 0 |
| 4 | 14.9 | 8 | 0 | 5.8 | 53.3 | 46.7 | hollow_warden 5.2, 7; cinder_shade 0.0, 1; gnashing_coffer 0.6, 0 |
| 5 | 16.4 | 20 | 0 | 6.6 | 58.5 | 41.5 | banshee 5.4, 14; cinder_shade 0.1, 3; gnashing_coffer 1.1, 3 |
| 6 | 11.0 | 8 | 0 | 7.4 | 41.2 | 58.8 | banshee 0.5, 4; cinder_shade 0.9, 4; gnashing_coffer 6.1, 0 |
| 7 | 9.7 | 75 | 0 | 8.4 | 44.1 | 55.9 | banshee 1.5, 17; cinder_shade 0.6, 1; gnashing_coffer 6.3, 57 |
| 8 | 20.2 | 67 | 0 | 15.0 | 49.4 | 50.6 | banshee 6.2, 10; cinder_shade 4.7, 6; gnashing_coffer 4.1, 51 |
| 9 | 9.3 | 85 | 0 | 10.2 | 68.9 | 31.1 | banshee 2.3, 2; hollow_warden 7.8, 83; cinder_shade 0.0, 0 |
| doorways | 10.7 | 43 | 0 | 13.1 | 67.2 | 32.8 | banshee 6.5, 24; cinder_shade 1.0, 3; gnashing_coffer 5.6, 16 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.3 | 0 | 0 | 5.8 | 50.3 | 49.7 | banshee 5.8, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.1 | 0 | 0 | 3.9 | 0.0 | 100.0 | cinder_shade 3.9, 0 |
| 4 | 2.3 | 55 | 0 | 3.0 | 68.4 | 31.6 | banshee 0.3, 3; hollow_warden 2.7, 52 |
| 5 | 3.4 | 332 | 0 | 4.8 | 70.5 | 29.5 | banshee 4.0, 283; gnashing_coffer 0.8, 49 |
| 6 | 6.9 | 12 | 0 | 9.5 | 42.4 | 57.6 | banshee 0.2, 9; gnashing_coffer 9.3, 3 |
| 7 | 0.6 | 43 | 0 | 0.9 | 46.5 | 53.5 | banshee 0.3, 7; cinder_shade 0.1, 1; gnashing_coffer 0.6, 35 |
| 8 | 1.4 | 71 | 0 | 1.5 | 34.7 | 65.3 | banshee 0.7, 41; cinder_shade 0.6, 26; gnashing_coffer 0.1, 4 |
| 9 | 0.1 | 15 | 0 | 0.1 | 62.9 | 37.1 | banshee 0.1, 5; hollow_warden 0.1, 10 |
| doorways | 4.3 | 472 | 0 | 13.5 | 64.8 | 35.2 | banshee 7.3, 427; cinder_shade 0.1, 0; gnashing_coffer 6.2, 45 |

### expert, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 6.6 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 8.3 | 0 | 0 | 1.6 | 14.5 | 85.5 | banshee 1.3, 0; cinder_shade 0.3, 0 |
| 4 | 6.4 | 0 | 0 | 0.2 | 37.1 | 62.9 | banshee 0.0, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| 5 | 10.4 | 0 | 0 | 0.4 | 41.9 | 58.1 | banshee 0.2, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 6 | 10.7 | 0 | 0 | 1.1 | 87.8 | 12.2 | banshee 0.9, 0; gnashing_coffer 0.2, 0 |
| 7 | 7.4 | 0 | 0 | 1.9 | 24.6 | 75.4 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 1.9, 0 |
| 8 | 16.3 | 0 | 0 | 2.7 | 15.4 | 84.6 | banshee 2.1, 0; cinder_shade 0.6, 0 |
| 9 | 8.9 | 0 | 0 | 0.8 | 6.7 | 93.3 | banshee 0.7, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0 |
| doorways | 6.2 | 0 | 0 | 0.9 | 32.9 | 67.1 | banshee 0.8, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |

### expert, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 7.9 | 0 | 0 | 3.8 | 28.7 | 71.3 | banshee 3.4, 0; cinder_shade 0.4, 0 |
| 4 | 7.0 | 0 | 0 | 0.5 | 61.2 | 38.8 | banshee 0.1, 0; hollow_warden 0.4, 0; gnashing_coffer 0.0, 0 |
| 5 | 10.6 | 0 | 0 | 0.6 | 33.1 | 66.9 | banshee 0.5, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 6 | 12.0 | 0 | 0 | 0.5 | 93.4 | 6.6 | banshee 0.3, 0; gnashing_coffer 0.2, 0 |
| 7 | 10.4 | 0 | 0 | 4.8 | 27.3 | 72.7 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 4.7, 0 |
| 8 | 20.4 | 0 | 0 | 3.8 | 12.8 | 87.2 | banshee 2.6, 0; cinder_shade 1.2, 0; gnashing_coffer 0.0, 0 |
| 9 | 10.0 | 1 | 0 | 2.3 | 24.0 | 76.0 | banshee 1.8, 0; hollow_warden 0.5, 1; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| doorways | 6.7 | 0 | 0 | 2.0 | 39.0 | 61.0 | banshee 1.7, 0; hollow_warden 0.2, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |

### expert, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.1 | 0 | 0 | 1.6 | 0.0 | 100.0 | banshee 1.6, 0 |
| 2 | 7.1 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 10.5 | 0 | 0 | 9.8 | 35.7 | 64.3 | banshee 9.2, 0; cinder_shade 0.6, 0 |
| 4 | 7.4 | 0 | 0 | 0.7 | 44.0 | 56.0 | banshee 0.2, 0; hollow_warden 0.4, 0; gnashing_coffer 0.0, 0 |
| 5 | 15.5 | 0 | 0 | 2.2 | 41.0 | 59.0 | banshee 1.7, 0; cinder_shade 0.2, 0; gnashing_coffer 0.4, 0 |
| 6 | 12.8 | 0 | 0 | 3.7 | 77.4 | 22.6 | banshee 0.2, 0; cinder_shade 0.3, 0; gnashing_coffer 3.2, 0 |
| 7 | 9.5 | 62 | 0 | 5.8 | 26.8 | 73.2 | banshee 0.5, 6; cinder_shade 0.0, 0; gnashing_coffer 5.2, 56 |
| 8 | 25.7 | 10 | 0 | 13.6 | 24.8 | 75.2 | banshee 8.1, 8; cinder_shade 4.2, 2; gnashing_coffer 1.4, 0 |
| 9 | 11.2 | 91 | 0 | 6.3 | 46.1 | 53.9 | banshee 4.8, 58; hollow_warden 0.8, 31; cinder_shade 0.6, 2; gnashing_coffer 0.1, 0 |
| doorways | 7.8 | 4 | 0 | 0.9 | 59.5 | 40.5 | banshee 0.5, 0; hollow_warden 0.2, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 4 |

### sword_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.1 | 0 | 0 | 2.5 | 100.0 | 0.0 | banshee 2.5, 0 |
| 3 | 8.9 | 0 | 0 | 0.7 | 100.0 | 0.0 | cinder_shade 0.7, 0 |
| 4 | 10.1 | 2 | 0 | 8.7 | 100.0 | 0.0 | hollow_warden 7.3, 2; cinder_shade 0.0, 0; gnashing_coffer 1.4, 0 |
| 5 | 14.0 | 2 | 0 | 15.5 | 100.0 | 0.0 | banshee 9.0, 2; gnashing_coffer 6.5, 0 |
| 6 | 5.8 | 0 | 0 | 0.0 | - | - | - |
| 7 | 8.9 | 1 | 0 | 4.0 | 100.0 | 0.0 | banshee 3.1, 1; cinder_shade 0.2, 0; gnashing_coffer 0.8, 0 |
| 8 | 15.2 | 9 | 1 | 6.6 | 100.0 | 0.0 | banshee 3.3, 0; cinder_shade 2.4, 8; gnashing_coffer 0.9, 1 |
| 9 | 11.0 | 105 | 0 | 11.9 | 100.0 | 0.0 | banshee 1.8, 8; hollow_warden 7.5, 59; cinder_shade 2.7, 38 |
| doorways | 4.1 | 0 | 0 | 0.3 | 100.0 | 0.0 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.3, 0 |

### sword_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.3 | 0 | 0 | 3.0 | 100.0 | 0.0 | banshee 3.0, 0 |
| 3 | 9.7 | 0 | 0 | 3.9 | 100.0 | 0.0 | cinder_shade 3.9, 0 |
| 4 | 3.5 | 8 | 0 | 2.6 | 100.0 | 0.0 | hollow_warden 2.3, 8; cinder_shade 0.0, 0; gnashing_coffer 0.3, 0 |
| 5 | 8.4 | 678 | 0 | 26.9 | 100.0 | 0.0 | banshee 15.2, 351; gnashing_coffer 11.7, 327 |
| 6 | 5.6 | 0 | 0 | 0.0 | - | - | - |
| 7 | 2.9 | 2 | 0 | 2.2 | 100.0 | 0.0 | banshee 1.6, 0; cinder_shade 0.2, 0; gnashing_coffer 0.5, 2 |
| 8 | 4.9 | 47 | 0 | 4.1 | 100.0 | 0.0 | banshee 1.9, 18; cinder_shade 1.5, 27; gnashing_coffer 0.7, 2 |
| 9 | 2.7 | 139 | 0 | 5.0 | 100.0 | 0.0 | banshee 0.8, 6; hollow_warden 2.9, 93; cinder_shade 1.2, 40 |
| doorways | 2.0 | 0 | 0 | 0.2 | 100.0 | 0.0 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |

### sword_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.6 | 0 | 0 | 4.8 | 100.0 | 0.0 | banshee 4.8, 0 |
| 3 | 10.0 | 0 | 0 | 3.9 | 100.0 | 0.0 | cinder_shade 3.9, 0 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 3.0 | 1000 | 0 | 27.3 | 100.0 | 0.0 | banshee 17.2, 338; gnashing_coffer 10.1, 662 |
| 6 | 4.4 | 0 | 0 | 0.0 | - | - | - |
| 7 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 8 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.1 | 0 | 0 | 0.0 | - | - | - |

### fireball_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.8 | 0 | 0 | 7.3 | 0.0 | 100.0 | banshee 7.3, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 0 |
| 3 | 6.9 | 1 | 0 | 1.7 | 0.0 | 100.0 | banshee 0.0, 1; cinder_shade 1.7, 0; gnashing_coffer 0.0, 0 |
| 4 | 15.6 | 14 | 0 | 3.2 | 0.0 | 100.0 | banshee 1.7, 6; hollow_warden 0.9, 5; cinder_shade 0.0, 1; gnashing_coffer 0.5, 2 |
| 5 | 17.3 | 6 | 0 | 8.5 | 0.0 | 100.0 | banshee 6.9, 6; cinder_shade 0.1, 0; gnashing_coffer 1.5, 0 |
| 6 | 8.3 | 1 | 0 | 0.8 | 0.0 | 100.0 | banshee 0.3, 1; cinder_shade 0.1, 0; gnashing_coffer 0.4, 0 |
| 7 | 9.6 | 57 | 0 | 5.4 | 0.0 | 100.0 | banshee 1.5, 36; hollow_warden 0.0, 1; cinder_shade 0.7, 4; gnashing_coffer 3.2, 16 |
| 8 | 20.2 | 94 | 0 | 10.6 | 0.0 | 100.0 | banshee 7.2, 53; hollow_warden 0.0, 0; cinder_shade 2.6, 31; gnashing_coffer 0.8, 10 |
| 9 | 12.0 | 76 | 0 | 4.6 | 0.0 | 100.0 | banshee 3.3, 20; hollow_warden 0.5, 20; cinder_shade 0.7, 35; gnashing_coffer 0.1, 1 |
| doorways | 6.1 | 7 | 0 | 0.8 | 0.0 | 100.0 | banshee 0.4, 1; hollow_warden 0.0, 0; cinder_shade 0.2, 4; gnashing_coffer 0.2, 2 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 14.7 | 0 | 0 | 9.9 | 0.0 | 100.0 | banshee 9.9, 0; gnashing_coffer 0.0, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | gnashing_coffer 0.0, 0 |
| 3 | 7.1 | 0 | 0 | 2.4 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 2.3, 0; gnashing_coffer 0.0, 0 |
| 4 | 5.4 | 93 | 0 | 2.1 | 0.0 | 100.0 | banshee 1.1, 21; hollow_warden 0.7, 45; cinder_shade 0.0, 0; gnashing_coffer 0.3, 27 |
| 5 | 14.5 | 326 | 0 | 15.5 | 0.0 | 100.0 | banshee 13.7, 225; cinder_shade 0.0, 1; gnashing_coffer 1.7, 100 |
| 6 | 8.3 | 4 | 0 | 4.1 | 0.0 | 100.0 | banshee 0.1, 3; cinder_shade 0.1, 0; gnashing_coffer 3.9, 1 |
| 7 | 3.2 | 103 | 0 | 2.9 | 0.0 | 100.0 | banshee 0.8, 26; hollow_warden 0.0, 1; cinder_shade 0.3, 2; gnashing_coffer 1.8, 74 |
| 8 | 9.3 | 260 | 0 | 9.0 | 0.0 | 100.0 | banshee 6.6, 167; hollow_warden 0.0, 1; cinder_shade 2.2, 74; gnashing_coffer 0.2, 18 |
| 9 | 3.0 | 46 | 0 | 1.4 | 0.0 | 100.0 | banshee 1.0, 20; hollow_warden 0.1, 10; cinder_shade 0.2, 16; gnashing_coffer 0.0, 0 |
| doorways | 3.2 | 24 | 0 | 1.1 | 0.0 | 100.0 | banshee 0.2, 12; hollow_warden 0.0, 1; cinder_shade 0.1, 3; gnashing_coffer 0.8, 8 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 15.9 | 34 | 0 | 17.4 | 0.0 | 100.0 | banshee 17.4, 34 |
| 2 | 3.1 | 1 | 0 | 0.0 | 0.0 | 100.0 | gnashing_coffer 0.0, 1 |
| 3 | 7.0 | 29 | 0 | 3.6 | 0.0 | 100.0 | cinder_shade 3.5, 24; gnashing_coffer 0.1, 5 |
| 4 | 0.2 | 66 | 0 | 0.3 | 0.0 | 100.0 | banshee 0.1, 23; hollow_warden 0.0, 7; gnashing_coffer 0.1, 36 |
| 5 | 2.9 | 787 | 0 | 16.4 | 0.0 | 100.0 | banshee 12.8, 647; gnashing_coffer 3.6, 140 |
| 6 | 5.5 | 36 | 0 | 6.2 | 0.0 | 100.0 | cinder_shade 0.1, 0; gnashing_coffer 6.1, 36 |
| 7 | 0.0 | 2 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 2 |
| 8 | 0.0 | 3 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 2; cinder_shade 0.0, 1 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.3 | 42 | 0 | 0.4 | 0.0 | 100.0 | banshee 0.0, 14; cinder_shade 0.2, 1; gnashing_coffer 0.2, 27 |
