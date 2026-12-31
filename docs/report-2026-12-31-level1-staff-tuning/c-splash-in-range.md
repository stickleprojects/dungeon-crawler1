# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=cb4656da7f98c54a (proposed)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- changed fire_staff.splash: 1.6 -> 1.2
- changed fire_staff.cooldown_ticks: 45 -> 60
- changed fire_staff.wind_up_ticks: 15 -> 20
- Commit: c4b865c601a1a3bbb018de4eb5765a695b281a2c
- Took: 919.4 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | reported only | 24.3 | 21.7 to 27.1 | - |
| beginner | medium | reported only | 0.8 | 0.4 to 1.6 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 93.7 | 92.0 to 95.0 | cannot tell |
| regular | medium | 60% to 70% | 65.5 | 62.5 to 68.4 | met |
| regular | hard | 30% to 40% | 3.1 | 2.2 to 4.4 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.4 | 98.7 to 99.7 | met |
| expert | hard | at least 60% | 77.7 | 75.0 to 80.2 | met |
| sword_only | easy | at most 60% | 80.3 | 77.7 to 82.6 | missed |
| sword_only | medium | at most 30% | 20.1 | 17.7 to 22.7 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 87.7 | 85.5 to 89.6 | missed |
| fireball_only | medium | at most 30% | 34.8 | 31.9 to 37.8 | missed |
| fireball_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 243 | 757 | 0 | 24.3 | 104.7 | 24.9 | 1.9 |
| beginner | medium | 1000 | 8 | 992 | 0 | 0.8 | 125.3 | 27.1 | 1.9 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 1.3 |
| regular | easy | 1000 | 937 | 63 | 0 | 93.7 | 99.6 | 20.9 | 1.1 |
| regular | medium | 1000 | 655 | 345 | 0 | 65.5 | 126.9 | 19.3 | 1.2 |
| regular | hard | 1000 | 31 | 969 | 0 | 3.1 | 161.4 | 11.6 | 0.8 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 105.1 | 28.6 | 1.9 |
| expert | medium | 1000 | 994 | 6 | 0 | 99.4 | 119.8 | 27.7 | 2.5 |
| expert | hard | 1000 | 777 | 223 | 0 | 77.7 | 141.4 | 25.6 | 3.0 |
| sword_only | easy | 1000 | 803 | 197 | 0 | 80.3 | 87.0 | 19.3 | 0.0 |
| sword_only | medium | 1000 | 201 | 799 | 0 | 20.1 | 98.7 | 11.9 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 877 | 123 | 0 | 87.7 | 122.9 | 19.7 | 2.0 |
| fireball_only | medium | 1000 | 348 | 652 | 0 | 34.8 | 146.8 | 17.7 | 1.7 |
| fireball_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.8 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 9.2 | 0 | 0 | 1.1 | 0.3 | 99.7 | banshee 1.1, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 8.7 | 0 | 0 | 5.1 | 4.1 | 95.9 | cinder_shade 5.1, 0 |
| 4 | 2.2 | 69 | 0 | 1.3 | 69.4 | 30.6 | banshee 0.0, 0; hollow_warden 1.3, 69 |
| 5 | 7.5 | 9 | 0 | 2.4 | 57.0 | 43.0 | banshee 2.3, 2; hollow_warden 0.0, 7; gnashing_coffer 0.0, 0 |
| 6 | 8.4 | 0 | 0 | 1.5 | 4.5 | 95.5 | banshee 1.2, 0; gnashing_coffer 0.3, 0 |
| 7 | 7.1 | 89 | 0 | 2.1 | 37.0 | 63.0 | banshee 1.4, 55; hollow_warden 0.3, 20; cinder_shade 0.1, 4; gnashing_coffer 0.3, 10 |
| 8 | 13.5 | 137 | 0 | 8.6 | 71.4 | 28.6 | banshee 4.0, 30; hollow_warden 0.1, 8; cinder_shade 4.3, 95; gnashing_coffer 0.0, 4 |
| 9 | 6.2 | 376 | 0 | 5.5 | 60.9 | 39.1 | banshee 1.3, 62; hollow_warden 3.8, 298; cinder_shade 0.4, 16 |
| doorways | 5.2 | 77 | 0 | 1.9 | 21.4 | 78.6 | banshee 1.0, 24; hollow_warden 0.7, 47; cinder_shade 0.2, 6; gnashing_coffer 0.0, 0 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 9.1 | 0 | 0 | 1.3 | 1.0 | 99.0 | banshee 1.3, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 8.8 | 1 | 0 | 6.9 | 4.2 | 95.8 | cinder_shade 6.9, 1 |
| 4 | 0.2 | 51 | 0 | 0.4 | 86.7 | 13.3 | hollow_warden 0.4, 51 |
| 5 | 8.2 | 14 | 0 | 3.4 | 43.3 | 56.7 | banshee 3.4, 14 |
| 6 | 6.9 | 0 | 0 | 0.9 | 1.7 | 98.3 | banshee 0.9, 0; gnashing_coffer 0.0, 0 |
| 7 | 3.3 | 129 | 0 | 1.9 | 45.5 | 54.5 | banshee 1.2, 70; hollow_warden 0.5, 35; cinder_shade 0.0, 3; gnashing_coffer 0.2, 21 |
| 8 | 11.1 | 363 | 0 | 10.6 | 76.4 | 23.6 | banshee 5.1, 94; hollow_warden 0.0, 0; cinder_shade 5.4, 261; gnashing_coffer 0.0, 8 |
| 9 | 1.9 | 323 | 0 | 2.7 | 56.1 | 43.9 | banshee 1.0, 107; hollow_warden 1.2, 175; cinder_shade 0.5, 41 |
| doorways | 3.6 | 111 | 0 | 2.0 | 19.9 | 80.1 | banshee 1.5, 62; hollow_warden 0.4, 35; cinder_shade 0.1, 14 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 10.4 | 0 | 0 | 3.7 | 2.0 | 98.0 | banshee 3.7, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 9.4 | 19 | 0 | 9.6 | 12.5 | 87.5 | cinder_shade 9.6, 19 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 4.2 | 437 | 0 | 7.9 | 93.5 | 6.5 | banshee 7.9, 437 |
| 6 | 8.3 | 63 | 0 | 5.4 | 8.3 | 91.7 | banshee 5.4, 63 |
| 7 | 0.0 | 9 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 9 |
| 8 | 1.9 | 411 | 0 | 2.6 | 82.8 | 17.2 | banshee 2.0, 289; cinder_shade 0.5, 122 |
| 9 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| doorways | 1.4 | 61 | 0 | 0.9 | 43.3 | 56.7 | banshee 0.9, 61 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 3.5 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.9 | 0 | 0 | 2.1 | 0.0 | 100.0 | cinder_shade 2.1, 0 |
| 4 | 14.5 | 0 | 0 | 2.2 | 24.8 | 75.2 | hollow_warden 2.2, 0 |
| 5 | 7.9 | 0 | 0 | 1.3 | 8.3 | 91.7 | banshee 1.3, 0; cinder_shade 0.0, 0 |
| 6 | 8.2 | 0 | 0 | 4.8 | 71.8 | 28.2 | banshee 0.7, 0; cinder_shade 0.2, 0; gnashing_coffer 4.0, 0 |
| 7 | 12.8 | 0 | 0 | 4.2 | 32.1 | 67.9 | banshee 0.0, 0; cinder_shade 1.7, 0; gnashing_coffer 2.4, 0 |
| 8 | 16.3 | 0 | 0 | 4.2 | 14.9 | 85.1 | banshee 1.6, 0; hollow_warden 0.0, 0; cinder_shade 2.6, 0 |
| 9 | 14.5 | 63 | 0 | 4.5 | 8.4 | 91.6 | banshee 1.6, 8; hollow_warden 1.6, 32; cinder_shade 1.3, 23 |
| doorways | 6.4 | 0 | 0 | 0.6 | 4.1 | 95.9 | banshee 0.6, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.0 | 0 | 0 | 0.5 | 5.7 | 94.3 | banshee 0.5, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.9 | 0 | 0 | 2.9 | 1.5 | 98.5 | cinder_shade 2.9, 0 |
| 4 | 15.4 | 3 | 0 | 6.9 | 36.0 | 64.0 | hollow_warden 6.9, 3 |
| 5 | 13.2 | 0 | 0 | 0.6 | 5.9 | 94.1 | banshee 0.6, 0; cinder_shade 0.0, 0 |
| 6 | 10.2 | 0 | 0 | 7.0 | 67.8 | 32.2 | cinder_shade 0.0, 0; gnashing_coffer 7.0, 0 |
| 7 | 16.4 | 19 | 0 | 7.9 | 32.9 | 67.1 | banshee 0.1, 6; cinder_shade 2.5, 1; gnashing_coffer 5.3, 12 |
| 8 | 22.7 | 33 | 0 | 8.8 | 10.3 | 89.7 | banshee 3.7, 13; hollow_warden 0.0, 0; cinder_shade 5.0, 20 |
| 9 | 13.7 | 289 | 0 | 9.4 | 14.1 | 85.9 | banshee 3.5, 63; hollow_warden 3.3, 122; cinder_shade 2.7, 104 |
| doorways | 7.5 | 1 | 0 | 2.1 | 20.6 | 79.4 | banshee 1.9, 0; hollow_warden 0.0, 0; cinder_shade 0.2, 1 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.3 | 0 | 0 | 1.9 | 11.4 | 88.6 | banshee 1.9, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.1 | 1 | 0 | 3.9 | 0.0 | 100.0 | cinder_shade 3.9, 1 |
| 4 | 10.7 | 411 | 0 | 12.7 | 48.2 | 51.8 | hollow_warden 12.7, 410; cinder_shade 0.0, 1; gnashing_coffer 0.0, 0 |
| 5 | 13.6 | 0 | 0 | 4.3 | 19.6 | 80.4 | banshee 4.3, 0; cinder_shade 0.0, 0 |
| 6 | 14.3 | 50 | 0 | 15.0 | 57.8 | 42.2 | banshee 0.3, 0; cinder_shade 1.7, 1; gnashing_coffer 12.9, 49 |
| 7 | 7.1 | 168 | 0 | 4.7 | 24.7 | 75.3 | banshee 0.1, 0; cinder_shade 1.2, 4; gnashing_coffer 3.5, 164 |
| 8 | 7.0 | 186 | 0 | 5.1 | 8.5 | 91.5 | banshee 2.1, 53; hollow_warden 0.0, 1; cinder_shade 3.1, 132 |
| 9 | 1.3 | 93 | 0 | 1.5 | 13.7 | 86.3 | banshee 0.7, 40; hollow_warden 0.4, 29; cinder_shade 0.4, 24 |
| doorways | 6.0 | 60 | 0 | 6.2 | 33.8 | 66.2 | banshee 6.1, 56; hollow_warden 0.0, 1; cinder_shade 0.1, 3 |

### expert, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.2 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 10.3 | 0 | 0 | 3.0 | 17.6 | 82.4 | banshee 2.6, 0; cinder_shade 0.4, 0 |
| 4 | 7.3 | 0 | 0 | 0.2 | 19.6 | 80.4 | banshee 0.2, 0; hollow_warden 0.1, 0 |
| 5 | 14.4 | 0 | 0 | 1.2 | 3.1 | 96.9 | banshee 0.2, 0; cinder_shade 1.0, 0 |
| 6 | 11.7 | 0 | 0 | 0.2 | 74.5 | 25.5 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 7 | 10.7 | 0 | 0 | 0.3 | 32.0 | 68.0 | banshee 0.2, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 8 | 18.4 | 0 | 0 | 2.5 | 20.2 | 79.8 | banshee 2.0, 0; cinder_shade 0.6, 0 |
| 9 | 9.8 | 0 | 0 | 0.4 | 2.7 | 97.3 | banshee 0.2, 0; hollow_warden 0.2, 0; cinder_shade 0.1, 0 |
| doorways | 9.2 | 0 | 0 | 1.3 | 35.3 | 64.7 | banshee 1.1, 0; hollow_warden 0.2, 0; cinder_shade 0.0, 0 |

### expert, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.9 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 14.6 | 0 | 0 | 1.9 | 12.1 | 87.9 | banshee 1.1, 0; cinder_shade 0.8, 0 |
| 4 | 5.3 | 0 | 0 | 0.2 | 32.3 | 67.7 | banshee 0.1, 0; hollow_warden 0.1, 0 |
| 5 | 14.6 | 0 | 0 | 0.3 | 0.6 | 99.4 | banshee 0.3, 0; cinder_shade 0.0, 0 |
| 6 | 11.7 | 0 | 0 | 0.4 | 75.2 | 24.8 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.3, 0 |
| 7 | 11.3 | 0 | 0 | 0.4 | 34.3 | 65.7 | banshee 0.3, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 8 | 27.6 | 0 | 0 | 5.4 | 10.2 | 89.8 | banshee 3.9, 0; cinder_shade 1.5, 0 |
| 9 | 10.9 | 6 | 0 | 1.9 | 13.4 | 86.6 | banshee 0.7, 0; hollow_warden 0.3, 2; cinder_shade 0.9, 4 |
| doorways | 9.2 | 0 | 0 | 0.8 | 49.5 | 50.5 | banshee 0.5, 0; hollow_warden 0.3, 0; cinder_shade 0.0, 0 |

### expert, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 9.2 | 0 | 0 | 0.3 | 0.4 | 99.6 | banshee 0.3, 0; cinder_shade 0.0, 0 |
| 3 | 16.6 | 4 | 0 | 7.1 | 16.1 | 83.9 | banshee 6.1, 0; cinder_shade 1.0, 4 |
| 4 | 6.2 | 0 | 0 | 0.2 | 38.3 | 61.7 | hollow_warden 0.2, 0 |
| 5 | 16.8 | 0 | 0 | 2.0 | 5.0 | 95.0 | banshee 1.7, 0; cinder_shade 0.3, 0; gnashing_coffer 0.0, 0 |
| 6 | 14.0 | 1 | 0 | 0.7 | 74.1 | 25.9 | banshee 0.1, 0; cinder_shade 0.1, 0; gnashing_coffer 0.6, 1 |
| 7 | 8.7 | 11 | 0 | 1.1 | 43.2 | 56.8 | banshee 0.7, 4; gnashing_coffer 0.3, 7 |
| 8 | 30.5 | 149 | 0 | 12.4 | 14.6 | 85.4 | banshee 10.1, 54; cinder_shade 2.3, 95 |
| 9 | 9.0 | 56 | 0 | 3.4 | 40.0 | 60.0 | banshee 3.1, 44; hollow_warden 0.3, 6; cinder_shade 0.1, 6 |
| doorways | 9.0 | 2 | 0 | 2.0 | 36.7 | 63.3 | banshee 1.6, 2; hollow_warden 0.3, 0; cinder_shade 0.0, 0 |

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
| 3 | 14.6 | 3 | 0 | 8.8 | 0.0 | 100.0 | cinder_shade 2.2, 0; gnashing_coffer 6.6, 3 |
| 4 | 13.2 | 0 | 0 | 0.3 | 0.0 | 100.0 | banshee 0.3, 0; cinder_shade 0.0, 0 |
| 5 | 13.8 | 1 | 0 | 0.5 | 0.0 | 100.0 | banshee 0.5, 0; cinder_shade 0.1, 1; gnashing_coffer 0.0, 0 |
| 6 | 12.8 | 0 | 0 | 4.4 | 0.0 | 100.0 | banshee 0.3, 0; cinder_shade 0.0, 0; gnashing_coffer 4.1, 0 |
| 7 | 15.4 | 5 | 0 | 4.8 | 0.0 | 100.0 | banshee 0.6, 2; cinder_shade 1.9, 0; gnashing_coffer 2.4, 3 |
| 8 | 18.8 | 18 | 0 | 7.1 | 0.0 | 100.0 | banshee 3.8, 3; cinder_shade 2.6, 11; gnashing_coffer 0.7, 4 |
| 9 | 13.6 | 96 | 0 | 5.1 | 0.0 | 100.0 | banshee 2.2, 14; hollow_warden 1.2, 22; cinder_shade 1.7, 59; gnashing_coffer 0.0, 1 |
| doorways | 7.1 | 0 | 0 | 0.6 | 0.0 | 100.0 | banshee 0.4, 0; cinder_shade 0.2, 0; gnashing_coffer 0.0, 0 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.4 | 0 | 0 | 0.5 | 0.0 | 100.0 | banshee 0.5, 0 |
| 2 | 3.4 | 1 | 0 | 0.0 | - | - | gnashing_coffer 0.0, 1 |
| 3 | 16.1 | 77 | 0 | 15.5 | 0.0 | 100.0 | cinder_shade 2.9, 0; gnashing_coffer 12.6, 77 |
| 4 | 8.5 | 0 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 0; gnashing_coffer 0.0, 0 |
| 5 | 19.1 | 6 | 0 | 0.7 | 0.0 | 100.0 | banshee 0.6, 4; cinder_shade 0.1, 1; gnashing_coffer 0.0, 1 |
| 6 | 13.4 | 4 | 0 | 5.6 | 0.0 | 100.0 | banshee 0.4, 0; cinder_shade 0.1, 0; gnashing_coffer 5.1, 4 |
| 7 | 6.3 | 15 | 0 | 3.2 | 0.0 | 100.0 | banshee 0.3, 9; cinder_shade 1.0, 2; gnashing_coffer 1.8, 4 |
| 8 | 20.0 | 419 | 0 | 16.7 | 0.0 | 100.0 | banshee 7.5, 99; cinder_shade 4.7, 153; gnashing_coffer 4.5, 167 |
| 9 | 5.6 | 116 | 0 | 3.1 | 0.0 | 100.0 | banshee 1.8, 45; hollow_warden 0.7, 18; cinder_shade 0.7, 52; gnashing_coffer 0.0, 1 |
| doorways | 5.7 | 14 | 0 | 0.6 | 0.0 | 100.0 | banshee 0.5, 6; hollow_warden 0.0, 1; cinder_shade 0.1, 6; gnashing_coffer 0.0, 1 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.8 | 0 | 0 | 2.6 | 0.0 | 100.0 | banshee 2.6, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 13.2 | 630 | 0 | 17.1 | 0.0 | 100.0 | cinder_shade 3.9, 2; gnashing_coffer 13.2, 628 |
| 4 | 1.8 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 5 | 7.8 | 6 | 0 | 0.9 | 0.0 | 100.0 | banshee 0.9, 4; cinder_shade 0.0, 1; gnashing_coffer 0.0, 1 |
| 6 | 10.3 | 46 | 0 | 10.9 | 0.0 | 100.0 | banshee 2.3, 5; cinder_shade 1.7, 8; gnashing_coffer 6.8, 33 |
| 7 | 0.0 | 17 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 8; gnashing_coffer 0.1, 9 |
| 8 | 2.8 | 291 | 0 | 5.8 | 0.0 | 100.0 | banshee 4.5, 195; cinder_shade 1.2, 89; gnashing_coffer 0.0, 7 |
| 9 | 0.0 | 7 | 0 | 0.0 | - | - | banshee 0.0, 3; cinder_shade 0.0, 4 |
| doorways | 2.0 | 3 | 0 | 0.6 | 0.0 | 100.0 | banshee 0.6, 2; cinder_shade 0.0, 1; gnashing_coffer 0.0, 0 |
