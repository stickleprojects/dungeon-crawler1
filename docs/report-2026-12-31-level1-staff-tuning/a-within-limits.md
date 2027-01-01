# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=d567a093c7806c5a (proposed)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- changed fire_staff.splash: 1.6 -> 1.28
- changed fire_staff.cooldown_ticks: 45 -> 54
- changed fire_staff.wind_up_ticks: 15 -> 18
- Commit: c4b865c601a1a3bbb018de4eb5765a695b281a2c
- Took: 892.9 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | reported only | 26.4 | 23.8 to 29.2 | - |
| beginner | medium | reported only | 0.7 | 0.3 to 1.4 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 95.3 | 93.8 to 96.4 | missed |
| regular | medium | 60% to 70% | 76.3 | 73.6 to 78.8 | missed |
| regular | hard | 30% to 40% | 4.7 | 3.6 to 6.2 | missed |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 100.0 | 99.6 to 100.0 | met |
| expert | hard | at least 60% | 87.5 | 85.3 to 89.4 | met |
| sword_only | easy | at most 60% | 80.3 | 77.7 to 82.6 | missed |
| sword_only | medium | at most 30% | 20.1 | 17.7 to 22.7 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 92.3 | 90.5 to 93.8 | missed |
| fireball_only | medium | at most 30% | 31.8 | 29.0 to 34.8 | cannot tell |
| fireball_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 264 | 736 | 0 | 26.4 | 101.4 | 24.6 | 2.2 |
| beginner | medium | 1000 | 7 | 993 | 0 | 0.7 | 106.9 | 22.1 | 1.8 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 1.2 |
| regular | easy | 1000 | 953 | 47 | 0 | 95.3 | 95.9 | 21.3 | 1.3 |
| regular | medium | 1000 | 763 | 237 | 0 | 76.3 | 120.1 | 19.6 | 1.5 |
| regular | hard | 1000 | 47 | 953 | 0 | 4.7 | 148.3 | 7.5 | 1.1 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 101.9 | 29.2 | 1.9 |
| expert | medium | 1000 | 1000 | 0 | 0 | 100.0 | 117.6 | 29.4 | 2.5 |
| expert | hard | 1000 | 875 | 125 | 0 | 87.5 | 141.1 | 26.8 | 3.0 |
| sword_only | easy | 1000 | 803 | 197 | 0 | 80.3 | 87.0 | 19.3 | 0.0 |
| sword_only | medium | 1000 | 201 | 799 | 0 | 20.1 | 98.7 | 11.9 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 923 | 77 | 0 | 92.3 | 112.3 | 19.6 | 2.2 |
| fireball_only | medium | 1000 | 318 | 682 | 0 | 31.8 | 140.6 | 17.9 | 2.2 |
| fireball_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.9 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.8 | 0 | 0 | 1.1 | 0.2 | 99.8 | banshee 1.1, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.6 | 0 | 0 | 4.2 | 15.4 | 84.6 | cinder_shade 4.2, 0 |
| 4 | 2.7 | 101 | 0 | 1.5 | 66.3 | 33.7 | banshee 0.0, 1; hollow_warden 1.5, 100 |
| 5 | 8.1 | 6 | 0 | 3.8 | 63.8 | 36.2 | banshee 3.7, 0; hollow_warden 0.0, 6 |
| 6 | 6.8 | 0 | 0 | 0.1 | 0.9 | 99.1 | banshee 0.1, 0; gnashing_coffer 0.0, 0 |
| 7 | 7.1 | 114 | 0 | 2.4 | 38.1 | 61.9 | banshee 1.4, 58; hollow_warden 0.8, 45; cinder_shade 0.0, 1; gnashing_coffer 0.2, 10 |
| 8 | 13.4 | 103 | 0 | 8.6 | 60.7 | 39.3 | banshee 4.3, 32; hollow_warden 0.0, 3; cinder_shade 4.2, 67; gnashing_coffer 0.0, 1 |
| 9 | 5.9 | 347 | 0 | 5.5 | 61.9 | 38.1 | banshee 1.4, 74; hollow_warden 3.7, 253; cinder_shade 0.4, 20 |
| doorways | 5.0 | 65 | 0 | 1.5 | 12.7 | 87.3 | banshee 1.0, 34; hollow_warden 0.3, 22; cinder_shade 0.2, 9 |

### beginner, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.8 | 0 | 0 | 1.3 | 0.4 | 99.6 | banshee 1.3, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.7 | 0 | 0 | 5.7 | 21.4 | 78.6 | cinder_shade 5.7, 0 |
| 4 | 0.2 | 39 | 0 | 0.3 | 85.3 | 14.7 | banshee 0.0, 0; hollow_warden 0.3, 39 |
| 5 | 8.3 | 36 | 0 | 7.3 | 62.4 | 37.6 | banshee 7.3, 36 |
| 6 | 5.3 | 5 | 0 | 0.5 | 1.7 | 98.3 | banshee 0.5, 5; gnashing_coffer 0.0, 0 |
| 7 | 2.3 | 105 | 0 | 1.4 | 47.7 | 52.3 | banshee 1.0, 68; hollow_warden 0.4, 28; cinder_shade 0.0, 2; gnashing_coffer 0.1, 7 |
| 8 | 9.2 | 428 | 0 | 9.1 | 69.3 | 30.7 | banshee 4.9, 206; hollow_warden 0.0, 2; cinder_shade 4.2, 216; gnashing_coffer 0.0, 4 |
| 9 | 1.7 | 307 | 0 | 2.5 | 56.5 | 43.5 | banshee 0.9, 95; hollow_warden 1.1, 164; cinder_shade 0.5, 48 |
| doorways | 3.2 | 73 | 0 | 1.8 | 16.3 | 83.7 | banshee 1.5, 43; hollow_warden 0.1, 14; cinder_shade 0.1, 15; gnashing_coffer 0.0, 1 |

### beginner, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 9.9 | 0 | 0 | 3.9 | 0.8 | 99.2 | banshee 3.9, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | - | - | - |
| 3 | 8.2 | 8 | 0 | 8.5 | 28.9 | 71.1 | cinder_shade 8.5, 8 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 4.2 | 620 | 0 | 12.1 | 95.3 | 4.7 | banshee 12.1, 620 |
| 6 | 6.2 | 60 | 0 | 3.3 | 7.2 | 92.8 | banshee 3.3, 60 |
| 7 | 0.1 | 22 | 0 | 0.1 | 21.0 | 79.0 | banshee 0.1, 20; gnashing_coffer 0.0, 2 |
| 8 | 1.2 | 261 | 0 | 1.6 | 76.2 | 23.8 | banshee 1.3, 182; cinder_shade 0.3, 79 |
| 9 | 0.0 | 1 | 0 | 0.0 | - | - | banshee 0.0, 1 |
| doorways | 1.3 | 28 | 0 | 0.5 | 35.8 | 64.2 | banshee 0.5, 28 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.9 | 0 | 0 | 0.4 | 0.5 | 99.5 | banshee 0.4, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.3 | 0 | 0 | 2.0 | 0.0 | 100.0 | cinder_shade 2.0, 0 |
| 4 | 13.9 | 0 | 0 | 2.1 | 24.7 | 75.3 | hollow_warden 2.1, 0 |
| 5 | 7.6 | 0 | 0 | 0.4 | 1.6 | 98.4 | banshee 0.4, 0 |
| 6 | 7.9 | 0 | 0 | 4.3 | 71.9 | 28.1 | cinder_shade 0.3, 0; gnashing_coffer 4.0, 0 |
| 7 | 12.3 | 0 | 0 | 3.7 | 33.2 | 66.8 | cinder_shade 1.3, 0; gnashing_coffer 2.4, 0 |
| 8 | 16.4 | 0 | 0 | 3.5 | 3.0 | 97.0 | banshee 1.3, 0; hollow_warden 0.0, 0; cinder_shade 2.3, 0 |
| 9 | 13.7 | 46 | 0 | 4.9 | 8.8 | 91.2 | banshee 1.0, 2; hollow_warden 2.2, 20; cinder_shade 1.8, 24 |
| doorways | 6.2 | 1 | 0 | 0.5 | 3.3 | 96.7 | banshee 0.4, 0; hollow_warden 0.1, 1; cinder_shade 0.1, 0 |

### regular, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.8 | 0 | 0 | 0.2 | 5.7 | 94.3 | banshee 0.2, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 7.7 | 0 | 0 | 2.8 | 1.5 | 98.5 | cinder_shade 2.8, 0 |
| 4 | 14.8 | 1 | 0 | 6.1 | 35.6 | 64.4 | hollow_warden 6.1, 1 |
| 5 | 13.1 | 0 | 0 | 1.2 | 3.1 | 96.9 | banshee 1.2, 0; cinder_shade 0.0, 0 |
| 6 | 9.9 | 0 | 0 | 7.1 | 67.6 | 32.4 | banshee 0.2, 0; gnashing_coffer 7.0, 0 |
| 7 | 17.0 | 8 | 0 | 9.2 | 31.2 | 68.8 | banshee 0.2, 4; hollow_warden 0.0, 0; cinder_shade 3.1, 1; gnashing_coffer 5.9, 3 |
| 8 | 21.1 | 8 | 0 | 7.6 | 10.7 | 89.3 | banshee 3.0, 1; hollow_warden 0.0, 0; cinder_shade 4.6, 6; gnashing_coffer 0.0, 1 |
| 9 | 14.2 | 220 | 0 | 8.1 | 12.3 | 87.7 | banshee 3.2, 45; hollow_warden 2.8, 98; cinder_shade 2.2, 77 |
| doorways | 7.0 | 0 | 0 | 0.9 | 7.3 | 92.7 | banshee 0.7, 0; cinder_shade 0.2, 0 |

### regular, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.9 | 0 | 0 | 1.9 | 11.4 | 88.6 | banshee 1.9, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.9 | 1 | 0 | 3.7 | 0.0 | 100.0 | cinder_shade 3.7, 1 |
| 4 | 12.1 | 294 | 0 | 10.7 | 46.6 | 53.4 | hollow_warden 10.7, 294; cinder_shade 0.0, 0 |
| 5 | 14.7 | 1 | 0 | 6.4 | 11.3 | 88.7 | banshee 6.4, 0; cinder_shade 0.0, 1 |
| 6 | 15.6 | 38 | 0 | 16.8 | 58.1 | 41.9 | banshee 2.4, 0; cinder_shade 1.4, 8; gnashing_coffer 13.0, 30 |
| 7 | 8.7 | 225 | 0 | 7.9 | 28.7 | 71.3 | banshee 0.3, 13; cinder_shade 1.8, 22; gnashing_coffer 5.8, 190 |
| 8 | 7.9 | 274 | 0 | 7.6 | 18.6 | 81.4 | banshee 4.6, 153; cinder_shade 3.0, 121 |
| 9 | 1.3 | 69 | 0 | 0.9 | 4.6 | 95.4 | banshee 0.6, 37; hollow_warden 0.2, 16; cinder_shade 0.2, 16 |
| doorways | 6.0 | 51 | 0 | 6.4 | 42.6 | 57.4 | banshee 5.4, 47; cinder_shade 1.0, 4 |

### expert, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.1 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 9.6 | 0 | 0 | 2.5 | 18.1 | 81.9 | banshee 2.1, 0; cinder_shade 0.4, 0 |
| 4 | 7.2 | 0 | 0 | 0.3 | 17.2 | 82.8 | banshee 0.2, 0; hollow_warden 0.1, 0 |
| 5 | 13.5 | 0 | 0 | 0.0 | 12.8 | 87.2 | banshee 0.0, 0; cinder_shade 0.0, 0 |
| 6 | 11.8 | 0 | 0 | 0.3 | 73.9 | 26.1 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 7 | 10.8 | 0 | 0 | 0.2 | 31.6 | 68.4 | banshee 0.1, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.1, 0 |
| 8 | 18.9 | 0 | 0 | 2.4 | 12.8 | 87.2 | banshee 1.9, 0; cinder_shade 0.5, 0 |
| 9 | 9.4 | 0 | 0 | 0.2 | 2.3 | 97.7 | banshee 0.1, 0; hollow_warden 0.0, 0; cinder_shade 0.0, 0 |
| doorways | 7.6 | 0 | 0 | 1.0 | 40.8 | 59.2 | banshee 0.9, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0 |

### expert, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.0 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 9.7 | 0 | 0 | 5.5 | 36.6 | 63.4 | banshee 5.2, 0; cinder_shade 0.4, 0 |
| 4 | 5.8 | 0 | 0 | 0.1 | 32.2 | 67.8 | banshee 0.1, 0; hollow_warden 0.1, 0 |
| 5 | 15.9 | 0 | 0 | 0.2 | 17.8 | 82.2 | banshee 0.2, 0; cinder_shade 0.0, 0 |
| 6 | 12.9 | 0 | 0 | 0.4 | 72.9 | 27.1 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.3, 0 |
| 7 | 13.3 | 0 | 0 | 0.8 | 37.1 | 62.9 | banshee 0.5, 0; cinder_shade 0.1, 0; gnashing_coffer 0.2, 0 |
| 8 | 27.0 | 0 | 0 | 3.9 | 9.6 | 90.4 | banshee 2.6, 0; cinder_shade 1.3, 0 |
| 9 | 8.8 | 0 | 0 | 0.2 | 1.8 | 98.2 | banshee 0.2, 0; cinder_shade 0.0, 0 |
| doorways | 10.4 | 0 | 0 | 0.9 | 50.2 | 49.8 | banshee 0.6, 0; hollow_warden 0.3, 0; cinder_shade 0.0, 0 |

### expert, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 6.1 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 11.2 | 0 | 0 | 2.7 | 4.0 | 96.0 | banshee 2.7, 0; cinder_shade 0.0, 0 |
| 3 | 11.0 | 0 | 0 | 1.4 | 3.8 | 96.2 | banshee 0.9, 0; cinder_shade 0.5, 0 |
| 4 | 5.9 | 0 | 0 | 0.1 | 41.8 | 58.2 | banshee 0.0, 0; hollow_warden 0.1, 0; gnashing_coffer 0.0, 0 |
| 5 | 19.4 | 0 | 0 | 5.1 | 30.8 | 69.2 | banshee 4.7, 0; cinder_shade 0.4, 0; gnashing_coffer 0.0, 0 |
| 6 | 13.7 | 0 | 0 | 0.7 | 72.0 | 28.0 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.6, 0 |
| 7 | 11.4 | 9 | 0 | 2.3 | 46.9 | 53.1 | banshee 1.9, 3; cinder_shade 0.0, 1; gnashing_coffer 0.3, 5 |
| 8 | 33.8 | 83 | 0 | 10.7 | 14.7 | 85.3 | banshee 8.3, 27; cinder_shade 2.4, 56 |
| 9 | 9.1 | 33 | 0 | 2.4 | 26.1 | 73.9 | banshee 2.2, 23; hollow_warden 0.2, 7; cinder_shade 0.0, 3 |
| doorways | 10.8 | 0 | 0 | 1.9 | 47.2 | 52.8 | banshee 1.5, 0; hollow_warden 0.3, 0; cinder_shade 0.1, 0 |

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
| 1 | 7.1 | 0 | 0 | 0.4 | 0.0 | 100.0 | banshee 0.4, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 13.3 | 0 | 0 | 6.2 | 0.0 | 100.0 | cinder_shade 2.1, 0; gnashing_coffer 4.1, 0 |
| 4 | 13.9 | 0 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 0; cinder_shade 0.0, 0 |
| 5 | 10.4 | 0 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 0; cinder_shade 0.0, 0 |
| 6 | 11.1 | 0 | 0 | 4.2 | 0.0 | 100.0 | banshee 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 4.0, 0 |
| 7 | 15.1 | 1 | 0 | 6.8 | 0.0 | 100.0 | banshee 0.3, 0; cinder_shade 2.0, 0; gnashing_coffer 4.5, 1 |
| 8 | 17.1 | 5 | 0 | 3.8 | 0.0 | 100.0 | banshee 1.4, 2; hollow_warden 0.0, 0; cinder_shade 2.3, 3; gnashing_coffer 0.1, 0 |
| 9 | 12.4 | 68 | 0 | 3.7 | 0.0 | 100.0 | banshee 1.6, 5; hollow_warden 0.7, 17; cinder_shade 1.3, 46; gnashing_coffer 0.0, 0 |
| doorways | 7.6 | 3 | 0 | 0.4 | 0.0 | 100.0 | banshee 0.3, 2; hollow_warden 0.0, 0; cinder_shade 0.1, 1 |

### fireball_only, medium

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.1 | 0 | 0 | 0.5 | 0.0 | 100.0 | banshee 0.5, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 15.2 | 43 | 0 | 13.7 | 0.0 | 100.0 | cinder_shade 2.9, 0; gnashing_coffer 10.8, 43 |
| 4 | 8.1 | 1 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 1; gnashing_coffer 0.0, 0 |
| 5 | 18.1 | 8 | 0 | 1.0 | 0.0 | 100.0 | banshee 0.9, 6; hollow_warden 0.0, 0; cinder_shade 0.1, 2; gnashing_coffer 0.0, 0 |
| 6 | 13.7 | 1 | 0 | 5.6 | 0.0 | 100.0 | banshee 0.5, 0; cinder_shade 0.1, 0; gnashing_coffer 5.0, 1 |
| 7 | 6.4 | 30 | 0 | 4.3 | 0.0 | 100.0 | banshee 0.5, 10; hollow_warden 0.0, 0; cinder_shade 0.9, 1; gnashing_coffer 2.9, 19 |
| 8 | 19.1 | 504 | 0 | 17.3 | 0.0 | 100.0 | banshee 7.0, 88; hollow_warden 0.0, 1; cinder_shade 5.3, 158; gnashing_coffer 5.1, 257 |
| 9 | 4.8 | 81 | 0 | 2.7 | 0.0 | 100.0 | banshee 1.7, 28; hollow_warden 0.4, 17; cinder_shade 0.6, 35; gnashing_coffer 0.0, 1 |
| doorways | 6.5 | 14 | 0 | 0.4 | 0.0 | 100.0 | banshee 0.2, 5; hollow_warden 0.0, 0; cinder_shade 0.2, 8; gnashing_coffer 0.0, 1 |

### fireball_only, hard

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 8.3 | 0 | 0 | 2.6 | 0.0 | 100.0 | banshee 2.6, 0 |
| 2 | 3.4 | 12 | 0 | 0.1 | 0.0 | 100.0 | cinder_shade 0.0, 1; gnashing_coffer 0.1, 11 |
| 3 | 11.5 | 604 | 0 | 15.8 | 0.0 | 100.0 | banshee 0.0, 1; cinder_shade 3.8, 5; gnashing_coffer 12.1, 598 |
| 4 | 1.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 5 | 5.7 | 9 | 0 | 2.4 | 0.0 | 100.0 | banshee 2.3, 5; hollow_warden 0.1, 3; cinder_shade 0.0, 1 |
| 6 | 8.6 | 132 | 0 | 11.9 | 0.0 | 100.0 | banshee 2.3, 4; cinder_shade 0.9, 22; gnashing_coffer 8.7, 106 |
| 7 | 0.1 | 22 | 0 | 0.1 | 0.0 | 100.0 | banshee 0.1, 20; gnashing_coffer 0.0, 2 |
| 8 | 1.3 | 176 | 0 | 3.0 | 0.0 | 100.0 | banshee 2.1, 110; cinder_shade 0.9, 64; gnashing_coffer 0.0, 2 |
| 9 | 0.0 | 5 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 5 |
| doorways | 2.2 | 40 | 0 | 1.0 | 0.0 | 100.0 | banshee 0.1, 15; cinder_shade 0.8, 7; gnashing_coffer 0.1, 18 |
