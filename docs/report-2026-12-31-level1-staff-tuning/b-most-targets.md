# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=d82b31601d5d55d0 (proposed)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- changed fire_staff.splash: 1.6 -> 1
- changed fire_staff.cooldown_ticks: 45 -> 60
- changed fire_staff.wind_up_ticks: 15 -> 18
- Commit: c4b865c601a1a3bbb018de4eb5765a695b281a2c
- Took: 927.2 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | reported only | 13.5 | 11.5 to 15.8 | - |
| beginner | medium | reported only | 0.0 | 0.0 to 0.4 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 91.9 | 90.0 to 93.4 | cannot tell |
| regular | medium | 60% to 70% | 60.9 | 57.8 to 63.9 | cannot tell |
| regular | hard | 30% to 40% | 1.4 | 0.8 to 2.3 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.6 | 99.0 to 99.8 | met |
| expert | hard | at least 60% | 56.9 | 53.8 to 59.9 | missed |
| sword_only | easy | at most 60% | 80.3 | 77.7 to 82.6 | missed |
| sword_only | medium | at most 30% | 20.1 | 17.7 to 22.7 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 83.1 | 80.7 to 85.3 | missed |
| fireball_only | medium | at most 30% | 12.5 | 10.6 to 14.7 | met |
| fireball_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 135 | 865 | 0 | 13.5 | 106.9 | 25.6 | 1.9 |
| beginner | medium | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 1.5 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 1.2 |
| regular | easy | 1000 | 919 | 81 | 0 | 91.9 | 107.3 | 20.2 | 1.1 |
| regular | medium | 1000 | 609 | 391 | 0 | 60.9 | 134.3 | 17.5 | 1.0 |
| regular | hard | 1000 | 14 | 986 | 0 | 1.4 | 170.0 | 7.6 | 0.7 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 106.9 | 28.8 | 1.9 |
| expert | medium | 1000 | 996 | 4 | 0 | 99.6 | 128.3 | 28.0 | 2.5 |
| expert | hard | 1000 | 569 | 431 | 0 | 56.9 | 133.6 | 19.9 | 3.0 |
| sword_only | easy | 1000 | 803 | 197 | 0 | 80.3 | 87.0 | 19.3 | 0.0 |
| sword_only | medium | 1000 | 201 | 799 | 0 | 20.1 | 98.7 | 11.9 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 831 | 169 | 0 | 83.1 | 128.7 | 20.0 | 1.9 |
| fireball_only | medium | 1000 | 125 | 875 | 0 | 12.5 | 152.0 | 14.1 | 1.3 |
| fireball_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.8 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 9.1 | 0 | 0 | 1.0 | 0.5 | 99.5 | banshee 1.0, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 9.9 | 0 | 0 | 5.7 | 6.2 | 93.8 | cinder_shade 5.7, 0 |
| 4 | 1.4 | 98 | 0 | 0.8 | 64.5 | 35.5 | banshee 0.0, 0; hollow_warden 0.8, 98 |
| 5 | 5.9 | 7 | 0 | 3.6 | 83.2 | 16.8 | banshee 3.5, 5; hollow_warden 0.0, 2; gnashing_coffer 0.0, 0 |
| 6 | 7.4 | 1 | 0 | 1.8 | 7.7 | 92.3 | banshee 1.7, 1; gnashing_coffer 0.2, 0 |
| 7 | 5.1 | 89 | 0 | 1.7 | 33.2 | 66.8 | banshee 1.1, 56; hollow_warden 0.3, 20; cinder_shade 0.1, 3; gnashing_coffer 0.2, 10 |
| 8 | 12.0 | 216 | 0 | 8.2 | 71.4 | 28.6 | banshee 3.9, 52; hollow_warden 0.1, 3; cinder_shade 4.1, 160; gnashing_coffer 0.0, 1 |
| 9 | 4.3 | 377 | 0 | 3.8 | 55.6 | 44.4 | banshee 1.1, 79; hollow_warden 2.4, 272; cinder_shade 0.2, 26 |
| doorways | 5.1 | 77 | 0 | 3.2 | 27.0 | 73.0 | banshee 2.3, 18; hollow_warden 0.7, 44; cinder_shade 0.2, 15 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 11.4 | 0 | 0 | 4.1 | 3.2 | 96.8 | banshee 4.1, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 9.8 | 3 | 0 | 7.3 | 11.0 | 89.0 | cinder_shade 7.3, 3 |
| 4 | 0.0 | 23 | 0 | 0.1 | 89.6 | 10.4 | hollow_warden 0.1, 23 |
| 5 | 4.7 | 121 | 0 | 5.3 | 93.3 | 6.7 | banshee 5.3, 121 |
| 6 | 7.6 | 8 | 0 | 3.2 | 7.6 | 92.4 | banshee 3.2, 8 |
| 7 | 0.7 | 81 | 0 | 0.5 | 22.9 | 77.1 | banshee 0.4, 66; hollow_warden 0.0, 3; gnashing_coffer 0.0, 12 |
| 8 | 6.1 | 622 | 0 | 5.9 | 75.5 | 24.5 | banshee 3.8, 315; hollow_warden 0.0, 1; cinder_shade 2.2, 305; gnashing_coffer 0.0, 1 |
| 9 | 0.2 | 51 | 0 | 0.2 | 51.1 | 48.9 | banshee 0.1, 22; hollow_warden 0.1, 21; cinder_shade 0.1, 8 |
| doorways | 3.2 | 91 | 0 | 3.4 | 43.9 | 56.1 | banshee 3.3, 76; hollow_warden 0.0, 6; cinder_shade 0.0, 9 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 12.7 | 0 | 0 | 7.4 | 5.3 | 94.7 | banshee 7.4, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 10.0 | 59 | 0 | 10.2 | 23.0 | 77.0 | cinder_shade 10.2, 59 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 3.0 | 578 | 0 | 6.7 | 93.1 | 6.9 | banshee 6.7, 578 |
| 6 | 7.2 | 113 | 0 | 3.7 | 17.9 | 82.1 | banshee 3.7, 113 |
| 7 | 0.0 | 1 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 1 |
| 8 | 0.5 | 180 | 0 | 0.7 | 87.4 | 12.6 | banshee 0.6, 153; cinder_shade 0.1, 27 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.4 | 69 | 0 | 1.3 | 57.5 | 42.5 | banshee 1.3, 69 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.5 | 0 | 0 | 0.0 | - | - | - |
| 3 | 8.1 | 0 | 0 | 2.4 | 0.0 | 100.0 | cinder_shade 2.4, 0 |
| 4 | 15.2 | 0 | 0 | 2.5 | 24.8 | 75.2 | hollow_warden 2.4, 0; cinder_shade 0.0, 0 |
| 5 | 10.5 | 0 | 0 | 2.3 | 9.0 | 91.0 | banshee 2.3, 0; cinder_shade 0.0, 0 |
| 6 | 9.1 | 0 | 0 | 5.4 | 71.2 | 28.8 | banshee 1.2, 0; cinder_shade 0.2, 0; gnashing_coffer 4.0, 0 |
| 7 | 13.1 | 1 | 0 | 4.2 | 33.6 | 66.4 | banshee 0.0, 0; cinder_shade 1.7, 0; gnashing_coffer 2.5, 1 |
| 8 | 17.1 | 2 | 0 | 5.1 | 11.9 | 88.1 | banshee 2.5, 0; hollow_warden 0.0, 1; cinder_shade 2.5, 1 |
| 9 | 15.4 | 78 | 0 | 5.4 | 9.7 | 90.3 | banshee 1.9, 11; hollow_warden 2.1, 34; cinder_shade 1.5, 33 |
| doorways | 7.4 | 0 | 0 | 2.3 | 13.8 | 86.2 | banshee 2.2, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.7 | 0 | 0 | 3.0 | 37.9 | 62.1 | banshee 3.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.6 | 0 | 0 | 2.8 | 11.1 | 88.9 | cinder_shade 2.8, 0 |
| 4 | 16.6 | 4 | 0 | 4.4 | 36.5 | 63.5 | hollow_warden 4.4, 4; gnashing_coffer 0.0, 0 |
| 5 | 15.3 | 0 | 0 | 2.1 | 27.7 | 72.3 | banshee 2.0, 0; cinder_shade 0.0, 0 |
| 6 | 11.4 | 0 | 0 | 7.0 | 78.3 | 21.7 | cinder_shade 0.0, 0; gnashing_coffer 7.0, 0 |
| 7 | 15.6 | 50 | 0 | 8.5 | 38.8 | 61.2 | banshee 0.5, 18; hollow_warden 0.0, 1; cinder_shade 2.3, 2; gnashing_coffer 5.6, 29 |
| 8 | 22.5 | 86 | 0 | 12.8 | 18.6 | 81.4 | banshee 7.5, 58; hollow_warden 0.0, 0; cinder_shade 5.3, 28 |
| 9 | 12.4 | 249 | 0 | 7.4 | 13.3 | 86.7 | banshee 2.9, 48; hollow_warden 2.7, 101; cinder_shade 1.9, 100 |
| doorways | 9.2 | 2 | 0 | 5.2 | 43.8 | 56.2 | banshee 5.0, 1; hollow_warden 0.0, 1; cinder_shade 0.2, 0 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.0 | 0 | 0 | 4.0 | 50.3 | 49.7 | banshee 4.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 8.6 | 0 | 0 | 5.6 | 0.0 | 100.0 | cinder_shade 5.6, 0 |
| 4 | 15.1 | 261 | 0 | 9.0 | 45.0 | 55.0 | banshee 0.1, 2; hollow_warden 8.9, 256; gnashing_coffer 0.0, 3 |
| 5 | 14.3 | 0 | 0 | 7.3 | 47.9 | 52.1 | banshee 7.3, 0 |
| 6 | 12.4 | 76 | 0 | 12.8 | 73.5 | 26.5 | cinder_shade 0.0, 0; gnashing_coffer 12.8, 76 |
| 7 | 13.9 | 148 | 0 | 8.5 | 23.8 | 76.2 | banshee 0.0, 1; cinder_shade 2.9, 35; gnashing_coffer 5.6, 112 |
| 8 | 7.9 | 279 | 0 | 6.5 | 10.3 | 89.7 | banshee 3.1, 81; hollow_warden 0.0, 3; cinder_shade 3.4, 195 |
| 9 | 1.7 | 177 | 0 | 2.3 | 22.1 | 77.9 | banshee 1.1, 66; hollow_warden 0.5, 49; cinder_shade 0.6, 62 |
| doorways | 8.0 | 45 | 0 | 6.8 | 40.7 | 59.3 | banshee 6.7, 42; hollow_warden 0.0, 1; cinder_shade 0.1, 2 |

### expert, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.8 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.6 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 9.8 | 0 | 0 | 3.5 | 19.4 | 80.6 | banshee 3.1, 0; cinder_shade 0.4, 0 |
| 4 | 7.6 | 0 | 0 | 0.2 | 20.1 | 79.9 | banshee 0.1, 0; hollow_warden 0.1, 0 |
| 5 | 14.5 | 0 | 0 | 0.4 | 21.3 | 78.7 | banshee 0.3, 0; cinder_shade 0.1, 0 |
| 6 | 12.2 | 0 | 0 | 0.3 | 71.5 | 28.5 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 7 | 10.4 | 0 | 0 | 0.4 | 33.3 | 66.7 | banshee 0.2, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 8 | 19.2 | 0 | 0 | 2.1 | 12.8 | 87.2 | banshee 1.5, 0; cinder_shade 0.6, 0 |
| 9 | 9.7 | 0 | 0 | 0.4 | 3.9 | 96.1 | banshee 0.2, 0; hollow_warden 0.1, 0; cinder_shade 0.1, 0 |
| doorways | 9.1 | 0 | 0 | 1.2 | 42.3 | 57.7 | banshee 1.0, 0; hollow_warden 0.2, 0; cinder_shade 0.0, 0 |

### expert, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.6 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 8.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 11.3 | 0 | 0 | 3.0 | 17.0 | 83.0 | banshee 2.6, 0; cinder_shade 0.4, 0 |
| 4 | 6.7 | 0 | 0 | 0.2 | 32.2 | 67.8 | banshee 0.1, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0 |
| 5 | 16.9 | 0 | 0 | 2.6 | 31.9 | 68.1 | banshee 2.5, 0; cinder_shade 0.1, 0 |
| 6 | 13.2 | 0 | 0 | 0.3 | 70.2 | 29.8 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 7 | 13.5 | 3 | 0 | 2.9 | 45.8 | 54.2 | banshee 2.6, 2; cinder_shade 0.1, 1; gnashing_coffer 0.2, 0 |
| 8 | 29.9 | 1 | 0 | 6.0 | 14.1 | 85.9 | banshee 4.4, 0; cinder_shade 1.6, 1 |
| 9 | 9.7 | 0 | 0 | 0.9 | 7.7 | 92.3 | banshee 0.8, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0 |
| doorways | 11.9 | 0 | 0 | 3.8 | 52.3 | 47.7 | banshee 3.5, 0; hollow_warden 0.3, 0; cinder_shade 0.0, 0 |

### expert, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.4 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 9.2 | 7 | 0 | 0.1 | 0.3 | 99.7 | banshee 0.1, 7; cinder_shade 0.0, 0 |
| 3 | 13.9 | 9 | 0 | 4.1 | 11.5 | 88.5 | banshee 3.2, 8; cinder_shade 0.9, 1 |
| 4 | 4.6 | 0 | 0 | 0.2 | 37.8 | 62.2 | hollow_warden 0.2, 0 |
| 5 | 17.1 | 0 | 0 | 5.5 | 33.1 | 66.9 | banshee 5.1, 0; cinder_shade 0.4, 0 |
| 6 | 13.3 | 1 | 0 | 0.7 | 71.6 | 28.4 | banshee 0.1, 0; cinder_shade 0.1, 1; gnashing_coffer 0.5, 0 |
| 7 | 4.7 | 16 | 0 | 0.6 | 41.7 | 58.3 | banshee 0.5, 10; gnashing_coffer 0.1, 6 |
| 8 | 21.7 | 184 | 0 | 11.5 | 17.1 | 82.9 | banshee 9.7, 105; cinder_shade 1.9, 79 |
| 9 | 9.5 | 214 | 0 | 4.6 | 41.0 | 59.0 | banshee 4.1, 158; hollow_warden 0.3, 16; cinder_shade 0.3, 40 |
| doorways | 7.1 | 0 | 0 | 4.4 | 62.0 | 38.0 | banshee 4.3, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0 |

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
| 1 | 7.4 | 0 | 0 | 0.4 | 0.0 | 100.0 | banshee 0.4, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 15.2 | 4 | 0 | 9.5 | 0.0 | 100.0 | cinder_shade 2.7, 0; gnashing_coffer 6.8, 4 |
| 4 | 14.2 | 2 | 0 | 1.4 | 0.0 | 100.0 | banshee 1.4, 1; gnashing_coffer 0.0, 1 |
| 5 | 15.9 | 1 | 0 | 3.0 | 0.0 | 100.0 | banshee 3.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 1 |
| 6 | 15.4 | 0 | 0 | 6.5 | 0.0 | 100.0 | banshee 2.3, 0; cinder_shade 0.1, 0; gnashing_coffer 4.1, 0 |
| 7 | 13.6 | 23 | 0 | 3.1 | 0.0 | 100.0 | banshee 0.4, 7; cinder_shade 1.7, 0; gnashing_coffer 1.0, 16 |
| 8 | 18.7 | 39 | 0 | 6.4 | 0.0 | 100.0 | banshee 3.2, 10; hollow_warden 0.0, 0; cinder_shade 2.6, 17; gnashing_coffer 0.6, 12 |
| 9 | 13.3 | 98 | 0 | 4.5 | 0.0 | 100.0 | banshee 2.0, 14; hollow_warden 0.9, 16; cinder_shade 1.6, 68; gnashing_coffer 0.0, 0 |
| doorways | 7.5 | 2 | 0 | 1.0 | 0.0 | 100.0 | banshee 0.8, 0; hollow_warden 0.0, 0; cinder_shade 0.2, 2; gnashing_coffer 0.0, 0 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 10.3 | 0 | 0 | 3.5 | 0.0 | 100.0 | banshee 3.5, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 15.8 | 172 | 0 | 15.2 | 0.0 | 100.0 | cinder_shade 3.8, 0; gnashing_coffer 11.4, 172 |
| 4 | 6.9 | 5 | 0 | 0.6 | 0.0 | 100.0 | banshee 0.6, 2; cinder_shade 0.0, 1; gnashing_coffer 0.0, 2 |
| 5 | 17.4 | 7 | 0 | 2.5 | 0.0 | 100.0 | banshee 2.4, 5; hollow_warden 0.0, 0; cinder_shade 0.1, 2 |
| 6 | 17.1 | 18 | 0 | 10.1 | 0.0 | 100.0 | banshee 4.6, 0; cinder_shade 0.1, 0; gnashing_coffer 5.3, 18 |
| 7 | 4.0 | 143 | 0 | 3.9 | 0.0 | 100.0 | banshee 1.7, 77; cinder_shade 0.7, 7; gnashing_coffer 1.5, 59 |
| 8 | 12.7 | 423 | 0 | 12.1 | 0.0 | 100.0 | banshee 6.9, 153; hollow_warden 0.0, 1; cinder_shade 3.3, 119; gnashing_coffer 1.9, 150 |
| 9 | 2.6 | 101 | 0 | 1.6 | 0.0 | 100.0 | banshee 0.8, 44; hollow_warden 0.3, 15; cinder_shade 0.5, 41; gnashing_coffer 0.0, 1 |
| doorways | 5.4 | 6 | 0 | 2.1 | 0.0 | 100.0 | banshee 1.9, 3; cinder_shade 0.1, 2; gnashing_coffer 0.0, 1 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 11.8 | 0 | 0 | 6.5 | 0.0 | 100.0 | banshee 6.5, 0 |
| 2 | 3.2 | 1 | 0 | 0.0 | - | - | gnashing_coffer 0.0, 1 |
| 3 | 15.1 | 573 | 0 | 14.3 | 0.0 | 100.0 | banshee 0.0, 1; cinder_shade 6.1, 5; gnashing_coffer 8.3, 567 |
| 4 | 1.8 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 5 | 8.8 | 17 | 0 | 2.3 | 0.0 | 100.0 | banshee 2.3, 13; cinder_shade 0.0, 4 |
| 6 | 9.9 | 68 | 0 | 11.0 | 0.0 | 100.0 | banshee 4.5, 13; cinder_shade 0.0, 1; gnashing_coffer 6.5, 54 |
| 7 | 0.2 | 61 | 0 | 0.6 | 0.0 | 100.0 | banshee 0.4, 37; cinder_shade 0.1, 8; gnashing_coffer 0.2, 16 |
| 8 | 2.0 | 231 | 0 | 3.8 | 0.0 | 100.0 | banshee 3.0, 152; cinder_shade 0.8, 78; gnashing_coffer 0.0, 1 |
| 9 | 0.1 | 24 | 0 | 0.2 | 0.0 | 100.0 | banshee 0.1, 20; hollow_warden 0.0, 1; cinder_shade 0.0, 3 |
| doorways | 2.2 | 25 | 0 | 1.3 | 0.0 | 100.0 | banshee 1.2, 5; cinder_shade 0.1, 6; gnashing_coffer 0.1, 14 |
