# Level 1: tuning hard (1 Jan 2027)

Goal (Kieron, 1 Jan 2027): the Regular wins 30-40% on hard (it won 3.1%), with the Expert at 60% or more and the one-weapon bots at 10% or less, easy and medium unchanged, by changing which monsters are on hard and nothing else ([ADR 149](../adr/149-monster-difficulties.md)).

## Change

Two monsters of `data/levels/level-1.tmj` are marked `difficulties = easy,medium`:

- the Hollow Warden of room 4 (object 12). **Room 4 has no monster on hard**, so its chest (the instant cast) is free there. Room 9 keeps its Warden;
- one Cinder Shade of room 8 (object 32).

No one mark reaches the band (the best, the room 4 Warden, gives 14%).

## Result

1,000 games a cell, seeds 20001 to 21000 ([full report](balance.md)). Win % on hard:

| Bot | Wanted | Before | After |
|---|---|---|---|
| Regular | 30-40 | 3.1 | 33.6 |
| Expert | at least 60 | 77.7 | 92.2 |
| Sword only | at most 10 | 0.0 | 0.0 |
| Fireball only | at most 10 | 0.0 | 3.5 |

Every easy and medium result, room tables too, is the same as in [the run before the change](../adr/148-fire-staff-tuning/balance.md). The Expert's hard rises by 15 points: hard is easier for a good player as well.

## Screening

Regular on hard, 300 games a cell, seeds 1 to 300 (about 5 points either way). "Off" means taken off hard. Nothing taken off: 1.3%.

One monster off:

| Room, monster (object id) | Won % |
|---|---|
| 4, Warden (12) | 14.0 |
| 8, Cinder Shade (32) | 7.0 |
| 7, Coffer (28) | 5.0 |
| 9, Warden (26) | 4.7 |
| 8, banshee (21) | 4.3 |
| 5, banshee (13) | 4.0 |
| 9, banshee (33) | 3.7 |
| 5, banshee (19); 8, Cinder Shade (30) | 3.3 |
| 3, Cinder Shade (5); 8, banshee (31) | 2.3 |
| 9, Cinder Shade (24) | 1.7 |
| 2, banshee (6); 6, Coffer (11); 7, banshee (23) | 1.3 |
| 7, banshee (25) | 0.7 |

The room 4 Warden and one more off, with the 1,000 game confirmation (seeds 20001 to 21000) where one was run. Each confirmed row kept the Expert above 91 and both one-weapon bots under 5.

| Also off | 300 games | 1,000 games |
|---|---|---|
| 8, Cinder Shade (32) | 29.0 | **33.6, chosen** |
| 8, banshee (21) | 33.0 | 27.1 |
| 9, Warden (26): no Warden left on hard | 30.7 | 29.2 |
| 9, banshee (33) | 31.3 | not run |
| 8, banshee (31); 8, Cinder Shade (30) | 15.0; 14.3 | not run |
| 5, banshee (13); 3, Cinder Shade (5); 5, banshee (19) | 13.0; 12.0; 11.0 | not run |
| 7, Coffer (28) | 9.3 | not run |

Three off: Warden 4, Coffer 7 and Shade 32 gives 35.7 (1,000 games), a change more than is needed.

Nothing was played by hand or on a phone.
