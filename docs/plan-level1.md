# Plan: level 1, a maze of nine rooms

27 Dec 2026. **A plan. Kieron answered its seven questions on 27 Dec; steps 1 to 8 and chest healing are built, the rest is not. Kieron has not yet approved the map (step 6).** It covers the map, the fireball's wind-up, the instant cast as an add-on, and a way to balance the game by playing it thousands of times.

**Next:** Kieron looks at the map ([picture](../screenshots/level-1-map.png), or `data/levels/level-1.tmj` in Tiled) and answers the questions in the [balance run](report-2026-12-29-level1-balance.md) (step 9). What Kieron agreed is in [section 6](#6-decisions).

## What Kieron asked for (27 Dec 2026)

- Nine rooms, 3 by 3, each the current room size: a maze.
- The first room is empty apart from a chest. Each new room then introduces monsters and tactics.
- Sword alone or fireball alone must not be enough: you have to choose.
- From the right place you can throw a fireball into the next room, but you have to know where.
- It is easy to get crowded.
- The Cinder takes 2 fireballs. The big Knight is fine as it is. The chest that chases you should be a bit harder.
- Throwing instantly at a target becomes an add-on, and it does less damage.
- **You should win level 1 90% of the time on easy.** Kieron first said this without a difficulty, then: easy, because 90% on medium "would make way too easy to play". Medium and hard must be clearly harder.
- The AI balances the game by a mechanism we work out.

The [decisions](#6-decisions) are Kieron's too. Everything else below is **my proposal**. I read "big Cinder" as the Cinder Shade, "big Knight" as the Hollow Warden and "the chest that chases you" as the Gnashing Coffer. The Cinder Mother is only a design.

## What the game cannot do yet

| Needed | Today | Step |
|---|---|---|
| Win a level | Built: a chest marked `goal` wins when opened; level 1's last chest has it | 4, 6 |
| Fireball wind-up | Built: 15 ticks | 2 |
| The aim arc on Android (#86) | Not reproduced: the virtual phone draws it | 2 |
| Instant cast as an add-on | Built: room 4's chest gives it | 7 |
| Start with the sword only | Built: `sword_only` on the hero start, and `gives` on a chest; level 1 uses both | 5, 6 |
| A sleeping monster next door | Done in step 3: it notices him only when no wall hides him | 3 |
| A monster that teaches a room is always there | Built: the mark `always` on a placed monster | 4 |
| Bots that play well or badly, and a win rate | Built: `src/Game.Bots` plays one game at a time (won, died or timed out). `tools/BalanceCheck` plays many and reports win rates against targets | 8, 9 |
| Recordings of Kieron's games | Only the playtester keeps a replayable log | 10 |

**Throwing into the next room already works**, see [below](#throwing-into-the-next-room).

## 1. The level

**Size.** The live map when this was written (`sample-room.tmj`, since renamed `proving-hall.tmj` and enlarged to 22 x 16) was 14 x 11 tiles, 12 x 9 of them floor. Nine of those with shared walls make **40 x 31 tiles**. The hero crosses a room in about 3 s. The other reading, 20 x 20 rooms, gives 58 x 58 tiles; the rooms are 14 x 11 ([decisions](#6-decisions)).

### Sketch

One character is one tile. The map is drawn from above; in the game it is turned 45 degrees, with the top left corner at the back.

```
######################t############t####
#............#............#............#
#............#............#............#
t........C...#............#.........s..#
#..................b......#...#........#
#..H......................#............#
#............#...................#.....#
#............#.........................#
#............#............#............#
#............#............#............#
###################===#t###########..t##
#............#............#............#
#.C..........#............#............#
#............#............#..........m.#
#....w.......#.....bb.....#............#
t...................b.....#............#
#.........................#............#
#............#...............C.......C.#
#............#..b......................#
#............#............#............#
###..###########..############===#####t#
#............#............#............#
#............#......b..................#
t........b...#.........................#
#.....#......#....#...#...#....s.......#
#............#............#............#
#...b.....................#.......w....#
#.................#...#...#............#
#.C.......m..t.s.....b..s.#..b.......C.#
#............#............#............#
########################################
```

`#` wall, 3 high (on the built map the outer front walls, the bottom row and the right column, are 1 high, as on the other maps). `=` lower wall, 2 high, that a fireball can clear. `t` torch on a wall. `H` hero start. `C` chest. `b` Banshee. `s` Cinder Shade. `w` Hollow Warden. `m` Gnashing Coffer.

```
 1 -- 2 -- 3        1-2-3-6-5 is one way, so the lessons come in order.
      ~    |        Then a ring of four rooms, 5-4-7-8, to choose a way round or lead a crowd.
 4 -- 5 -- 6        8 is the only door into 9.
 |    |    ~        ~ is a low wall: a fireball passes, nobody walks through.
 7 -- 8 -- 9
```

### Room by room

| Room | Holds | It teaches |
|---|---|---|
| **1** | A chest with the fire staff | Moving and opening, with the sword only so far. Nothing can hurt you |
| **2** | 1 Banshee | The sword: trade blows or back off. The low wall shows sleeping Banshees next door; nothing says you can throw |
| **3** | 1 Shade, 2 pillars | Dodge the shot, use the pillars, then close in, or trade two fireballs |
| **6** | 2 chests, 1 Coffer | Doubt a chest: test it with a fireball. The low wall shows a Shade in the last room |
| **5** | 4 Banshees, 3 close together | Crowding. Walk in and you are surrounded; from room 2 one ball can hurt three |
| **4** | 1 Warden, the instant cast in a chest | Step round the blow, or use range. You can skip him, and the add-on |
| **7** | 2 Banshees, 1 Coffer, 1 chest | A crowd with a trap in it |
| **8** | 2 Shades, 2 Banshees, 4 pillars | Both weapons: sword for what is on you, fire or cover for the Shades |
| **9** | 1 Warden, 1 Shade, 1 Banshee, the last chest | Everything at once |

That is 18 monsters: 10 Banshees, 4 Shades, 2 Wardens, 2 Coffers. With one always present in each of rooms 2, 3, 4, 6 and 9 (step 4), about 13 turn up on easy, 15 on medium, 18 on hard.

**Why one weapon is not enough**

- **Fireball only:** one ball every 1.5 s, and a wind-up you must stand still for. Banshees that reach you win that race.
- **Sword only:** you must walk into room 5's crowd, and chase Shades that back away while they throw.
- This is measured, not hoped for: bots that use one weapon must do badly (section 4).

**Crowding** comes by itself: an awake monster never gives up the chase, so running past them brings a queue along. The two-tile doors slow a crowd but do not stop it.

### Throwing into the next room

**The current rules allow it.** `FireballTrace` lobs the ball: it leaves at 1.2 units, and longer throws go higher. It passes over a wall if it is above the wall where it crosses. I worked out the numbers with a copy of the formulas, for a throw straight across a wall one tile thick, within the range of 7:

| Wall | Throw at the floor beyond |
|---|---|
| 1 high | Works from almost anywhere, so there is nothing to find |
| **2 high** | **Fails right against the wall. Works from 1 to 4 units back**, if it lands at least 2 to 4 units beyond |
| 3 high | Never works |

So 2 high gives exactly "you have to know where". For the group in room 5 only **5 of room 2's 108 tiles** work: four in the second row from the wall and one in the third. For the Shade in room 9 it is also 5 tiles, in room 6. The aim line already shows a red cross when a wall is in the way, so a player can find the spot by trying.

**Measured on the built map** (28 Dec, the game's own trace, from each tile's centre): in room 2, 18 tiles reach at least one of the three with a throw at the floor (10 of them can hurt all three, 6 two, 2 one), and 7 by aiming at a Banshee; in room 6, 17 tiles reach room 9's Shade at the floor, 6 by aiming at it. So the spots are easier to find than the estimate above. Nothing wakes until a ball lands.

Three things to know:

- **They must be asleep.** The spots are 6 to 7 units from them, and a Banshee notices at 6, through the wall. Since step 3 they notice only what no wall hides, so they stay asleep until the ball hits.
- **Being hurt wakes them**, and they come. From room 5 to room 2 it is about 44 steps, through rooms 6 and 3: 15 to 20 s for a Banshee. That is the reward for knowing the spot.
- **A 3-high wall is not quite sealed.** A tap on a monster aims at its body, about 1 unit up, and that throw can clear 3 units when both stand about 3 units from the wall. I would leave this in as a secret.

The low walls are on the near side of the higher room on the screen, so they do not hide the landing spot.

### Later: an intro and practice rooms

Kieron's idea for the future, not part of level 1 (in [ROADMAP](../ROADMAP.md), "Later"): an intro that plays itself and pauses to explain each mechanic, and a practice room when you learn a new spell. My view of how these rooms could serve it:

The tip pop-up (Kieron, 27 Dec; a design note) appears around the middle of the screen but offset to one side or above, so it does not cover the thing it refers to. While it shows, the game is frozen for some seconds; then the tip vanishes and the game resumes. A tap can close it early, but only after about a second, so an accidental tap does not skip it. It has a background and a border so it reads on the dark screen: Kieron approved a mockup (27 Dec), described in ROADMAP.

- **Rooms 1, 2, 3 and 6** each show one new thing, so an intro could play them in that order: walk and open, sword, dodge and fireball, doubt a chest.
- **Room 2 with the low wall** is a ready practice scene for the fireball: find the spot, hit the group next door.
- **Room 4** gives the instant cast, so its practice room would open from there.
- **The bots** (section 4) could drive the hero in the intro. The game's events (hurt, chest opened, wind-up) could trigger the pop-ups.

Nothing in the build order waits for this.

## 2. Will the engine take it?

| | This level | Limit or measurement | Verdict |
|---|---|---|---|
| Map size | 1,240 tiles | 2,500 tiles cost 0.12 ms a frame (laptop) | Fine. 58 x 58 is 3,364: between that and 10,000 at 0.27 ms |
| Monsters | 18 | 30 at 60 fps on the phone, Banshees only | Fine; mixed kinds not measured on the phone |
| Torches on one screen | 4 of 9 | 6 | Fine, one a room, if placed as in the sketch; other places gave 7 or 8 |
| Shadows | up to 14 monsters placed within one screen, plus chests | Hero and the 11 nearest | The farthest may have none |
| Look slots | Hero and 4 kinds | 5 | Full: a fifth kind needs step D1 of plan-monsters first |
| Path finding | 1.4 times the stress room's tiles | Worst tick about 8 ms on the phone, of 33 | On the built map, laptop, one search is 0.04 ms on average and 0.16 ms at worst (54 steps), and all 18 searching in one tick 2.1 ms. Not measured on the phone |
| Walls hiding the floor | Inner walls are 3 high | – | They hide about 46% of the floor (worked out from the view angle, not from pixels); walls in the way are now faded, see below |
| Camera | Follows the hero | Shows about 28 x 25 units | Works. Other rooms are in view: there is no fog |
| Light through walls | First map wide enough | Walls stop a light's ray for 16 tiles only | Look at it: a far torch may lighten a wall |

- **Playtester:** the AI player stops after 40 turns and the scripted player only taps ghosts (with the sword), so neither will finish nine rooms. Keep them for finding faults, room by room. The bots in section 4 judge the balance.
- **Baselines:** the level is a new file, `level-1.tmj`, so the reference map and its hash stay. The wind-up does move the scripted fireball, so screenshots with a fireball and stress figures taken before step 2 no longer compare with later ones.
- **Live map:** step 6 makes level 1 what the game opens on. Tests that play the live map today (`FightTests`, `PlantedFaultTests`) should name `proving-hall.tmj` first.
- **Phone:** one run through all nine rooms with frame times, before Kieron judges the level.

**What the walls hide** (28 Dec, on the built map, worked out from the view angle). With every wall 3 high, 58% of the floor was hidden, the goal chest among it, so the outer front walls are now 1 high; 46% stays hidden behind inner walls. No chest is hidden but a fifth of room 1's. Two Banshees are mostly hidden where they start, in rooms 5 and 8 (the game draws a hidden monster's outline). Whether to lower inner walls too is Kieron's.

**Since then** (Kieron, 28 Dec) a wall that hides a monster, a chest, a potion or floor within the fire staff's range is faded, and taps pass through it ([room 5](../screenshots/wall-fade/room5-after.png), [room 8](../screenshots/wall-fade/room8-after.png), [a throwing spot](../screenshots/wall-fade/throw-2-to-5-after.png)). The floor figures above still say what the walls cover, not what can be seen or tapped. The wall still hides the hero from monsters.

## 3. The fireball

### What became of issue #86

- **The missing wind-up was not a regression.** The rules never had one. Step 2 added it.
- **A tap on the floor still walks** (Kieron, 27 Dec). #86 asks for it to cast; that part will not be done.
- **The missing aim arc did not happen on the virtual phone** (step 2, 27 Dec): with the fire staff chosen, a finger held still on the floor drew the arc, at the default height and at a lower one, with a debug build. No cause was found and nothing was changed for it. The dots are small (2 internal px for the arc, 1 for the landing rings), so on a real screen they may be hard to see; that is a guess.

### The cast (built)

Kieron changed this on 27 Dec: **only hold, aim and release casts.**

1. Each release throws **one ball**. A tap never casts: on an enemy or the floor, it walks there. The sword is unchanged.
2. The hero stops, faces the target and winds up for **15 ticks (half a second)**; the Warden's is 13. (20 ticks since 1 Jan 2027, [ADR 148](adr/148-fire-staff-tuning.md).)
3. The ball leaves at the end. At a monster, it goes to where the monster stands then, as the Shade's does. At the floor, it goes to the point aimed at.
4. Moving during the wind-up cancels it: no ball, and no wait. Being hit does not.
5. The wait of 45 ticks runs from the start of the wind-up, so the rate of fire stays the same. (60 ticks since ADR 148.) A release during the wait is remembered and thrown when it is over.
6. For a target beyond the range the ball flies as far as the range and he stays where he is (Kieron, 28 Dec; until then he walked closer first).
7. Splash is 1.6 units (`fire_staff.splash`; it was 1.2). (1.2 again since ADR 148.)

In the code: the cast is state of `HeroControl`, in the state hash; the event `CastStarted` starts the animation, fitted to the wind-up as the Warden's is; `fire_staff.wind_up_ticks` is in `balance.cfg`.

### The instant cast

- **An item he carries**, found in room 4's chest, in an equipment slot of its own. It lasts for the level.
- **Tap a monster:** the ball leaves at once, with **4 to 5 damage instead of 6 to 9**. **Hold, aim, release:** the full cast, with its wind-up. Before he finds it, a tap on a monster only walks there; after, that quick tap is the one thing that does less damage.
- Same range, splash and wait as the full cast. The damage is in `balance.cfg`.
- The fireball button shows a mark when he has it.

**Built** (step 7): the item is in an equipment slot of its own (`EquipSlot.Charm`); the command is `InstantCast`; the damage is `fire_staff.instant_damage_min` and `max`, and like the full cast's it is the same at every difficulty (the difficulty factors are on the enemies' numbers only).

### The monsters

Step 1, merged in [#89](https://github.com/stickleprojects/dungeon-crawler1/pull/89):

| | Before | Now | Why |
|---|---|---|---|
| **Cinder Shade** hit points | 8 | **12** | Half of all single balls killed it at 8. With 12 it is always 2 on medium. Easy (10): always 2. Hard (15): 2 or 3 |
| **Hollow Warden** | – | **No change** | Kieron: fine as it is. The balancer may not touch it |
| **Gnashing Coffer** rest between hops | 3 ticks | **1** | It covers 3.6 units a second, not 3. The hero does 4, and on hard it is 3.96, so he can just get away |
| **Gnashing Coffer** hit points | 16 | **20** | 3 or 4 balls instead of 2 or 3; about 5 sword blows instead of 4 |

With the instant cast a Shade takes 3 balls on medium.

## 4. Balancing by playing

### The loop

1. **Targets** are written in a file: a win rate for each difficulty, with a band.
2. **Bots** play the real rules without drawing, hundreds of games each, every game with its own seed.
3. **A report** scores each target and says where games are lost.
4. **An AI proposes** changes to `balance.cfg`, inside limits, and runs the same seeds again.
5. **A pull request** shows before and after. **Kieron plays it and decides.** Nothing merges by itself.

### Targets for level 1

| Target | Easy | Medium | Hard |
|---|---|---|---|
| **The regular bot wins** | **90%** (Kieron) | **65%** (Kieron) | **35%** (Kieron) |
| Accepted band | 87 to 93 | 60 to 70 | 30 to 40 |
| Beginner bot | reported only (Kieron, 29 Dec) | reported only | reported only |
| Expert bot | reported only | at least 85% | at least 60% |
| Sword only, or fireball only | at most 60% | at most 30% | at most 10% |

The three win rates of the regular bot are Kieron's; the bands and the other rows are proposed. The one-weapon row turns "you can't just use sword or fireball" into a number. The expert row shows that hard is hard but fair.

**Won** means the last chest, in room 9, is opened. **Lost** means the hero dies, or 10 minutes pass; those are counted apart, because a stuck bot is a fault, not a hard level.

The file's numbers are medium, and easy and hard are factors on them. So tune **medium first, then the easy factors, then the hard ones**.

### The bots

All send the same commands a player does. They differ in a few settings, not in code.

| Bot | Reacts after | Fireball accuracy | Dodges a warned blow | Knows |
|---|---|---|---|---|
| **Beginner** | 20 ticks | 70% | 30% | Attacks the nearest; seldom swaps; picks up every potion he can take, goes after every monster he has seen and opens every chest (Kieron, 28 Dec) |
| **Regular** | 10 ticks | 85% | 65% | Fireball far, sword near, the instant cast between; fetches a potion when low |
| **Expert** | 5 ticks | 100% | 95% | Also the throwing spots, pillars and leading a crowd |
| **Sword only, fireball only** | As Regular | As Regular | As Regular | One weapon |

Every bot releases a fireball on the monster (Kieron, 31 Dec). Each throw is a roll against its accuracy, and a failed one goes wide.

A bot may use only what is on its screen. A sleeping Coffer is a chest to it.

### How many games

| Games | Error on a 90% result | On a 65% result |
|---|---|---|
| 200, to try a change | about 4 points either way | about 7 |
| 1,000, to accept one | about 2 | about 3 |

**Estimated time:** a tick with 30 mixed monsters takes 0.04 ms on the laptop. A 3-minute game is 5,400 ticks, so about 0.2 s. A full check of 5 bots at 3 difficulties, 1,000 games each, is then **about an hour on one core**, before the bots' own thinking. It splits over cores, and belongs in CI at night or behind `heavy`.

### Limits on the AI

- A file gives each setting a **lowest and highest value, or "locked"**. Locked to start with: every Warden number in the file (easy and hard still scale him, like every monster), and the Shade's hit points within "2 fireballs".
- At most **3 settings a proposal**, each by at most **20%**.
- Warnings never get shorter than 9 ticks. The Coffer stays slower than the hero at every difficulty.
- The accepted numbers must also hold on **1,000 seeds it never tuned on**, or it has only learned the seeds.
- If the targets cannot be met inside the limits, it says so and asks. It does not change the map or the limits.

### The report

For each bot and difficulty: win rate with its error, time, and health left. For each room: deaths, health lost, which monster did it, and share of sword and fireball. It records map hash, balance hash, seeds and commit, as other results here do.

### Checking the bots against Kieron

- The game saves each played game as a small log: map, seed, difficulty, balance hash and every command with its tick. The same rules then replay it exactly. A replay needs the same commit.
- Logs stay on his device until he copies them, and never go in this public repo.
- Compare **health lost and time in each room**, weapon share and the win rate, then set the Regular bot's reaction, aim and dodging to match.
- **Win rate alone says little:** 20 wins out of 20 only shows that he wins more than about 86%. Rooms give nine figures a game, so about 10 to 20 games should do for a first fit.
- Until then the win rates are the bots', not his.

## 5. Build order

☐ to do · ◐ PR open · ☑ merged · ▶ Kieron plays. Sizes as in [the bestiary](bestiary.md#7-build-order): S, M, L. Each PR updates its row.

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| 1. Coffer and Shade numbers | ☑ | [#89](https://github.com/stickleprojects/dungeon-crawler1/pull/89) | – | S |
| 2. The aimed cast: one ball a release, wind-up, splash 1.6; the aim arc on Android (#86, not reproduced) | ☑ | [#97](https://github.com/stickleprojects/dungeon-crawler1/pull/97) | – | M |
| 3. Monsters notice only what no wall hides, on every map | ☑ | [#99](https://github.com/stickleprojects/dungeon-crawler1/pull/99) | – | S |
| 4. Winning: a goal chest and a "level cleared" screen; an "always there" mark for a placed monster | ☑ | [#101](https://github.com/stickleprojects/dungeon-crawler1/pull/101) | – | M |
| 5. Chests give what the map says: a potion or an item; the hero can start with the sword only. Healing itself is done (D5, [#92](https://github.com/stickleprojects/dungeon-crawler1/pull/92)) | ☑ | [#102](https://github.com/stickleprojects/dungeon-crawler1/pull/102) | – | M |
| 6. The map, `level-1.tmj`, the live map; **Kieron has not yet seen or approved it** ([picture](../screenshots/level-1-map.png)) | ☑ | [#103](https://github.com/stickleprojects/dungeon-crawler1/pull/103) | 3, 4, 5 | M |
| 7. The instant cast | ☑ | [#104](https://github.com/stickleprojects/dungeon-crawler1/pull/104) | 2, 5 | M |
| **▶ Kieron plays level 1** | ▶ | – | 6, 7 | – |
| 8. The bots, on `Game.Core` alone | ☑ | [#114](https://github.com/stickleprojects/dungeon-crawler1/pull/114) | 2, 4 | L |
| 9. The balance run: targets, limits, report ([results](report-2026-12-29-level1-balance.md)) | ◐ | [#138](https://github.com/stickleprojects/dungeon-crawler1/pull/138) | 8 | M |
| 10. Save played games, and replay them | ☐ | – | 2 | M |
| 11. Fit the Regular bot to Kieron's games | ☐ | – | 9, 10, his games | S |
| 12. First balance PR for level 1 | ☐ | – | 6, 7, 9; better after 11 | S |
| **▶ Kieron plays it at all three difficulties** | ▶ | – | 12 | – |

- **Steps 8 and 10 can run beside the map work.** Step 10 early means his first games are already saved.
- **Step 6:** the layout was written from the sketch by a one-off script; the `.tmj` is now the source, so edit it in Tiled. He was asleep, so it was committed before he saw it: he judges it on the PR. Choices taken: the chests not named give a potion (room 4's gives the instant cast since step 7); the `always` monsters are room 2's Banshee, room 3's Shade, room 4's Warden, room 6's Coffer and room 9's Warden.
- **[plan-monsters](plan-monsters.md):** this level does the job of P1's "is medium fair?" and uses D5's healing. The bestiary calls the Old Cellars the first level; this maze would take that place.

## 6. Decisions

Kieron, 27 Dec 2026.

1. **Walking and casting:** a tap on the floor walks and hold, aim and release casts, as today. #86's "a tap on the floor casts" will not be done.
2. **What wins the level:** opening the last chest, in room 9. Its monsters need not be dead ("open the final chest and you win"; this replaces the earlier answer). Locked chests come later ([ROADMAP](../ROADMAP.md)).
3. **Win rates:** easy 90%, medium 65%, hard 35%.
4. **The instant cast:** found in room 4. A tap on a monster then throws a quick ball of 4 to 5 damage instead of 6 to 9; hold, aim and release is the full cast.
5. **Room size:** 14 x 11.
6. **Walls:** monsters stop noticing the hero through them, on every map.
7. **The first chest** holds the fire staff; the hero starts with the sword only.

## What was not checked

- Nothing was built, played or run on a phone. The throwing spots, torch counts, doors and distances come from a small script that copies the formulas in `FireballTrace` and the torch rule, not from the game.
- Win rates, bot settings and every starting number are guesses until the bots and Kieron have played.
- The simulation time is worked out from a tick measured with other monsters on another map.
