# Balance check

- map=level-1.tmj mapWidth=40 mapDepth=31 wallTiles=257 objects=banshee:10,chest:6,cinder_shade:4,gnashing_coffer:2,hero_start:1,hollow_warden:2,torch:9 mapHash=23e969bf0b3075f4
- balanceHash=68a9993099078ddd (proposed)
- seeds 20001 to 21000, 1000 games a bot and difficulty
- changed hero.hp: 30 -> 36
- changed healing_potion.heal: 10 -> 12
- changed easy.enemy_hp_factor: 0.8 -> 0.96
- changed easy.enemy_damage_factor: 0.75 -> 0.9
- changed easy.enemy_speed_factor: 0.9 -> 1
- changed hard.enemy_hp_factor: 1.25 -> 1
- changed hard.enemy_damage_factor: 1.25 -> 1.1
- changed hard.enemy_speed_factor: 1.1 -> 1
- Commit: 2494883976f76f64b838d3061dc25d3730f5b9f0
- Took: 693.9 s, up to 4 games at once

## Targets

| Bot | Difficulty | Wanted | Won % | 95% range | Verdict |
|---|---|---|---|---|---|
| beginner | easy | at least 65% | 0.6 | 0.3 to 1.3 | missed |
| beginner | medium | reported only | 0.0 | 0.0 to 0.4 | - |
| beginner | hard | reported only | 0.0 | 0.0 to 0.4 | - |
| regular | easy | 87% to 93% | 90.2 | 88.2 to 91.9 | met |
| regular | medium | 60% to 70% | 69.4 | 66.5 to 72.2 | cannot tell |
| regular | hard | 30% to 40% | 30.4 | 27.6 to 33.3 | cannot tell |
| expert | easy | reported only | 100.0 | 99.6 to 100.0 | - |
| expert | medium | at least 85% | 99.9 | 99.4 to 100.0 | met |
| expert | hard | at least 60% | 100.0 | 99.6 to 100.0 | met |
| sword_only | easy | at most 60% | 47.2 | 44.1 to 50.3 | met |
| sword_only | medium | at most 30% | 12.6 | 10.7 to 14.8 | met |
| sword_only | hard | at most 10% | 0.0 | 0.0 to 0.4 | met |
| fireball_only | easy | at most 60% | 39.3 | 36.3 to 42.4 | met |
| fireball_only | medium | at most 30% | 14.4 | 12.4 to 16.7 | met |
| fireball_only | hard | at most 10% | 1.1 | 0.6 to 2.0 | met |

## Results

| Bot | Difficulty | Games | Won | Died | Timed out | Won % | Seconds to win | Health left on a win | Throws over a wall a game |
|---|---|---|---|---|---|---|---|---|---|
| beginner | easy | 1000 | 6 | 994 | 0 | 0.6 | 129.9 | 33.7 | 0.0 |
| beginner | medium | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| beginner | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| regular | easy | 1000 | 902 | 98 | 0 | 90.2 | 111.7 | 22.0 | 0.0 |
| regular | medium | 1000 | 694 | 306 | 0 | 69.4 | 123.6 | 17.5 | 0.0 |
| regular | hard | 1000 | 304 | 696 | 0 | 30.4 | 132.3 | 12.4 | 0.0 |
| expert | easy | 1000 | 1000 | 0 | 0 | 100.0 | 88.6 | 32.8 | 1.6 |
| expert | medium | 1000 | 999 | 1 | 0 | 99.9 | 97.7 | 32.4 | 1.8 |
| expert | hard | 1000 | 1000 | 0 | 0 | 100.0 | 106.5 | 31.4 | 2.0 |
| sword_only | easy | 1000 | 472 | 528 | 0 | 47.2 | 95.0 | 21.0 | 0.0 |
| sword_only | medium | 1000 | 126 | 874 | 0 | 12.6 | 104.5 | 18.3 | 0.0 |
| sword_only | hard | 1000 | 0 | 1000 | 0 | 0.0 | - | - | 0.0 |
| fireball_only | easy | 1000 | 393 | 607 | 0 | 39.3 | 148.3 | 23.3 | 0.0 |
| fireball_only | medium | 1000 | 144 | 856 | 0 | 14.4 | 161.3 | 20.8 | 0.0 |
| fireball_only | hard | 1000 | 11 | 989 | 0 | 1.1 | 171.8 | 10.9 | 0.0 |

## Where games are lost

Each row is where the hero stood, not the monster. Deaths and time-outs are games; the other columns are averages a game played. Sword and fireball are their shares of the hit points he took from monsters there.

### beginner, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 16.7 | 0 | 0 | 15.7 | 31.6 | 68.4 | banshee 15.7, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.6 | 0 | 0 | 2.2 | 64.1 | 35.9 | cinder_shade 2.2, 0 |
| 4 | 0.2 | 39 | 0 | 0.3 | 85.1 | 14.9 | banshee 0.0, 1; hollow_warden 0.3, 38; gnashing_coffer 0.0, 0 |
| 5 | 3.9 | 93 | 0 | 2.6 | 82.2 | 17.8 | banshee 2.6, 93; gnashing_coffer 0.1, 0 |
| 6 | 10.1 | 87 | 0 | 7.2 | 21.3 | 78.7 | banshee 7.2, 87 |
| 7 | 0.7 | 64 | 0 | 0.5 | 54.1 | 45.9 | banshee 0.5, 61; hollow_warden 0.0, 1; gnashing_coffer 0.0, 2 |
| 8 | 5.4 | 494 | 0 | 4.8 | 80.3 | 19.7 | banshee 3.2, 301; hollow_warden 0.1, 10; cinder_shade 1.5, 183 |
| 9 | 0.9 | 136 | 0 | 0.8 | 50.1 | 49.9 | banshee 0.4, 68; hollow_warden 0.3, 58; cinder_shade 0.1, 10 |
| doorways | 3.2 | 81 | 0 | 2.1 | 31.0 | 69.0 | banshee 2.0, 73; hollow_warden 0.0, 5; cinder_shade 0.0, 3 |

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
| 1 | 16.7 | 0 | 0 | 15.7 | 31.6 | 68.4 | banshee 15.7, 0 |
| 2 | 3.2 | 0 | 0 | 0.0 | - | - | - |
| 3 | 6.6 | 0 | 0 | 2.5 | 64.1 | 35.9 | cinder_shade 2.5, 0 |
| 4 | 0.0 | 0 | 0 | 0.0 | - | - | - |
| 5 | 3.5 | 199 | 0 | 3.7 | 94.2 | 5.8 | banshee 3.7, 199 |
| 6 | 11.7 | 117 | 0 | 8.4 | 13.1 | 86.9 | banshee 8.4, 117 |
| 7 | 0.1 | 57 | 0 | 0.2 | 26.1 | 73.9 | banshee 0.2, 55; gnashing_coffer 0.0, 2 |
| 8 | 3.4 | 563 | 0 | 3.9 | 86.1 | 13.9 | banshee 2.9, 362; cinder_shade 1.0, 201 |
| 9 | 0.0 | 3 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 3 |
| doorways | 1.7 | 61 | 0 | 1.7 | 65.1 | 34.9 | banshee 1.7, 60; cinder_shade 0.0, 1 |

### regular, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 7.9 | 0 | 0 | 3.0 | 37.9 | 62.1 | banshee 3.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.7 | 0 | 0 | 1.8 | 0.0 | 100.0 | cinder_shade 1.8, 0 |
| 4 | 15.3 | 1 | 0 | 4.9 | 53.1 | 46.9 | banshee 0.0, 0; hollow_warden 4.4, 1; cinder_shade 0.0, 0; gnashing_coffer 0.5, 0 |
| 5 | 15.7 | 11 | 0 | 7.0 | 62.3 | 37.7 | banshee 4.5, 7; cinder_shade 0.2, 4; gnashing_coffer 2.3, 0 |
| 6 | 9.0 | 5 | 0 | 5.2 | 44.6 | 55.4 | banshee 0.4, 3; cinder_shade 0.7, 2; gnashing_coffer 4.1, 0 |
| 7 | 10.1 | 15 | 0 | 5.6 | 37.8 | 62.2 | banshee 1.3, 2; cinder_shade 0.7, 0; gnashing_coffer 3.6, 13 |
| 8 | 19.2 | 39 | 0 | 13.2 | 55.6 | 44.4 | banshee 5.7, 11; cinder_shade 3.8, 5; gnashing_coffer 3.7, 23 |
| 9 | 11.1 | 12 | 0 | 8.8 | 65.0 | 35.0 | banshee 1.7, 0; hollow_warden 7.0, 12; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| doorways | 9.9 | 15 | 0 | 10.3 | 66.3 | 33.7 | banshee 5.1, 5; hollow_warden 0.0, 0; cinder_shade 0.9, 4; gnashing_coffer 4.3, 6 |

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
| 1 | 7.9 | 0 | 0 | 3.0 | 37.9 | 62.1 | banshee 3.0, 0 |
| 2 | 3.4 | 0 | 0 | 0.0 | - | - | - |
| 3 | 5.7 | 0 | 0 | 2.0 | 0.0 | 100.0 | cinder_shade 2.0, 0 |
| 4 | 12.2 | 12 | 0 | 5.0 | 52.1 | 47.9 | hollow_warden 5.0, 12 |
| 5 | 14.7 | 59 | 0 | 6.1 | 55.7 | 44.3 | banshee 5.9, 49; cinder_shade 0.1, 6; gnashing_coffer 0.1, 4 |
| 6 | 11.1 | 21 | 0 | 10.0 | 38.6 | 61.4 | banshee 0.7, 4; cinder_shade 1.1, 17; gnashing_coffer 8.2, 0 |
| 7 | 7.8 | 209 | 0 | 10.8 | 44.7 | 55.3 | banshee 1.4, 34; cinder_shade 0.4, 2; gnashing_coffer 8.9, 173 |
| 8 | 16.9 | 97 | 0 | 14.7 | 44.9 | 55.1 | banshee 5.6, 37; cinder_shade 5.3, 6; gnashing_coffer 3.7, 54 |
| 9 | 5.4 | 197 | 0 | 7.5 | 70.3 | 29.7 | banshee 2.0, 2; hollow_warden 5.5, 193; cinder_shade 0.0, 2 |
| doorways | 10.0 | 101 | 0 | 14.6 | 65.9 | 34.1 | banshee 7.3, 74; cinder_shade 1.2, 6; gnashing_coffer 6.1, 21 |

### expert, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 6.6 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 7.9 | 0 | 0 | 2.9 | 21.7 | 78.3 | banshee 2.6, 0; cinder_shade 0.4, 0 |
| 4 | 7.8 | 0 | 0 | 0.6 | 55.2 | 44.8 | banshee 0.2, 0; hollow_warden 0.3, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| 5 | 10.6 | 0 | 0 | 0.9 | 47.6 | 52.4 | banshee 0.6, 0; cinder_shade 0.0, 0; gnashing_coffer 0.2, 0 |
| 6 | 11.0 | 0 | 0 | 0.4 | 89.2 | 10.8 | banshee 0.2, 0; gnashing_coffer 0.2, 0 |
| 7 | 7.5 | 0 | 0 | 2.3 | 24.6 | 75.4 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 2.2, 0 |
| 8 | 16.2 | 0 | 0 | 2.8 | 11.8 | 88.2 | banshee 2.1, 0; cinder_shade 0.8, 0; gnashing_coffer 0.0, 0 |
| 9 | 9.6 | 0 | 0 | 1.4 | 19.7 | 80.3 | banshee 1.0, 0; hollow_warden 0.4, 0; cinder_shade 0.0, 0 |
| doorways | 5.7 | 0 | 0 | 1.1 | 30.6 | 69.4 | banshee 0.9, 0; hollow_warden 0.1, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |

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
| 1 | 5.7 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 2 | 7.1 | 0 | 0 | 0.0 | 0.0 | 100.0 | - |
| 3 | 7.7 | 0 | 0 | 4.6 | 40.7 | 59.3 | banshee 4.2, 0; cinder_shade 0.4, 0 |
| 4 | 4.9 | 0 | 0 | 0.0 | 62.9 | 37.1 | hollow_warden 0.0, 0; gnashing_coffer 0.0, 0 |
| 5 | 10.7 | 0 | 0 | 0.1 | 6.7 | 93.3 | cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| 6 | 13.1 | 0 | 0 | 0.7 | 96.2 | 3.8 | banshee 0.5, 0; gnashing_coffer 0.3, 0 |
| 7 | 14.2 | 0 | 0 | 9.8 | 30.5 | 69.5 | gnashing_coffer 9.8, 0 |
| 8 | 25.5 | 0 | 0 | 5.7 | 15.2 | 84.8 | banshee 3.0, 0; cinder_shade 2.6, 0; gnashing_coffer 0.0, 0 |
| 9 | 10.4 | 0 | 0 | 3.4 | 26.9 | 73.1 | banshee 2.9, 0; hollow_warden 0.5, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| doorways | 7.4 | 0 | 0 | 3.6 | 45.7 | 54.3 | banshee 3.1, 0; hollow_warden 0.5, 0; gnashing_coffer 0.0, 0 |

### sword_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 3.1 | 0 | 0 | 0.0 | - | - | - |
| 2 | 4.3 | 0 | 0 | 3.0 | 100.0 | 0.0 | banshee 3.0, 0 |
| 3 | 9.7 | 0 | 0 | 3.9 | 100.0 | 0.0 | cinder_shade 3.9, 0 |
| 4 | 7.6 | 2 | 0 | 5.4 | 100.0 | 0.0 | hollow_warden 4.8, 1; cinder_shade 0.0, 0; gnashing_coffer 0.6, 1 |
| 5 | 12.0 | 301 | 0 | 21.4 | 100.0 | 0.0 | banshee 12.2, 156; cinder_shade 0.0, 0; gnashing_coffer 9.2, 145 |
| 6 | 6.6 | 0 | 0 | 0.0 | - | - | - |
| 7 | 6.4 | 2 | 0 | 3.3 | 100.0 | 0.0 | banshee 2.6, 0; cinder_shade 0.3, 2; gnashing_coffer 0.4, 0 |
| 8 | 10.3 | 35 | 0 | 7.2 | 100.0 | 0.0 | banshee 3.2, 11; cinder_shade 2.8, 22; gnashing_coffer 1.2, 2 |
| 9 | 7.2 | 188 | 0 | 10.3 | 100.0 | 0.0 | banshee 1.5, 12; hollow_warden 6.5, 110; cinder_shade 2.3, 66 |
| doorways | 3.3 | 0 | 0 | 0.3 | 100.0 | 0.0 | gnashing_coffer 0.3, 0 |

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
| 2 | 4.3 | 0 | 0 | 3.0 | 100.0 | 0.0 | banshee 3.0, 0 |
| 3 | 9.7 | 0 | 0 | 4.4 | 100.0 | 0.0 | cinder_shade 4.4, 0 |
| 4 | 0.0 | 0 | 0 | 0.0 | 100.0 | 0.0 | - |
| 5 | 4.2 | 999 | 0 | 28.6 | 100.0 | 0.0 | banshee 16.1, 562; gnashing_coffer 12.4, 437 |
| 6 | 4.4 | 0 | 0 | 0.0 | - | - | - |
| 7 | 0.0 | 0 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 0; cinder_shade 0.0, 0 |
| 8 | 0.0 | 0 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| 9 | 0.0 | 1 | 0 | 0.0 | 100.0 | 0.0 | banshee 0.0, 0; hollow_warden 0.0, 1 |
| doorways | 1.0 | 0 | 0 | 0.0 | - | - | - |

### fireball_only, easy

| Room | Seconds | Deaths | Time-outs | Health lost | Sword % | Fireball % | Lost to (health a game, deaths) |
|---|---|---|---|---|---|---|---|
| 1 | 14.6 | 0 | 0 | 9.9 | 0.0 | 100.0 | banshee 9.9, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.0, 0 |
| 3 | 7.1 | 0 | 0 | 2.4 | 0.0 | 100.0 | banshee 0.0, 0; cinder_shade 2.3, 0; gnashing_coffer 0.0, 0 |
| 4 | 9.8 | 92 | 0 | 3.1 | 0.0 | 100.0 | banshee 1.6, 13; hollow_warden 0.9, 43; cinder_shade 0.0, 0; gnashing_coffer 0.5, 36 |
| 5 | 19.0 | 195 | 0 | 13.6 | 0.0 | 100.0 | banshee 11.6, 119; cinder_shade 0.0, 2; gnashing_coffer 2.0, 74 |
| 6 | 9.1 | 3 | 0 | 2.8 | 0.0 | 100.0 | banshee 0.2, 2; cinder_shade 0.0, 0; gnashing_coffer 2.6, 1 |
| 7 | 6.3 | 80 | 0 | 4.3 | 0.0 | 100.0 | banshee 1.4, 26; hollow_warden 0.0, 2; cinder_shade 0.5, 3; gnashing_coffer 2.3, 49 |
| 8 | 14.1 | 185 | 0 | 9.0 | 0.0 | 100.0 | banshee 6.4, 115; hollow_warden 0.0, 0; cinder_shade 2.1, 43; gnashing_coffer 0.5, 27 |
| 9 | 6.6 | 43 | 0 | 2.4 | 0.0 | 100.0 | banshee 1.7, 14; hollow_warden 0.1, 8; cinder_shade 0.5, 20; gnashing_coffer 0.0, 1 |
| doorways | 4.4 | 9 | 0 | 1.4 | 0.0 | 100.0 | banshee 0.2, 5; hollow_warden 0.0, 1; cinder_shade 0.1, 2; gnashing_coffer 1.1, 1 |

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
| 1 | 14.7 | 0 | 0 | 9.9 | 0.0 | 100.0 | banshee 9.9, 0; gnashing_coffer 0.0, 0 |
| 2 | 3.3 | 0 | 0 | 0.0 | 0.0 | 100.0 | gnashing_coffer 0.0, 0 |
| 3 | 6.9 | 1 | 0 | 2.7 | 0.0 | 100.0 | banshee 0.0, 1; cinder_shade 2.6, 0; gnashing_coffer 0.0, 0 |
| 4 | 1.7 | 82 | 0 | 1.0 | 0.0 | 100.0 | banshee 0.6, 26; hollow_warden 0.4, 39; gnashing_coffer 0.1, 17 |
| 5 | 10.7 | 389 | 0 | 15.7 | 0.0 | 100.0 | banshee 14.7, 295; cinder_shade 0.0, 3; gnashing_coffer 0.9, 91 |
| 6 | 7.3 | 6 | 0 | 5.6 | 0.0 | 100.0 | banshee 0.1, 6; cinder_shade 0.1, 0; gnashing_coffer 5.4, 0 |
| 7 | 0.6 | 66 | 0 | 1.0 | 0.0 | 100.0 | banshee 0.2, 14; hollow_warden 0.0, 0; cinder_shade 0.0, 0; gnashing_coffer 0.8, 52 |
| 8 | 6.1 | 373 | 0 | 9.3 | 0.0 | 100.0 | banshee 6.8, 260; cinder_shade 2.5, 105; gnashing_coffer 0.1, 8 |
| 9 | 0.4 | 43 | 0 | 0.5 | 0.0 | 100.0 | banshee 0.3, 29; hollow_warden 0.0, 2; cinder_shade 0.1, 11; gnashing_coffer 0.0, 1 |
| doorways | 2.1 | 29 | 0 | 0.3 | 0.0 | 100.0 | banshee 0.2, 14; cinder_shade 0.1, 5; gnashing_coffer 0.1, 10 |
