# Plan: level order

28 Dec 2026. Kieron asked for "a simple config file so we can juggle the levels if we want": winning a level leads to the next one. He has [answered the questions](#decisions) of the first version. Step 1 is built ([#126](https://github.com/stickleprojects/dungeon-crawler1/pull/126)), and so is a level menu on the start screen ([#128](https://github.com/stickleprojects/dungeon-crawler1/pull/128)), with Cinder Halls in the list. Later on 29 Dec he chose [save slots](adr/137-save-slots.md), which changed the save and the steps that use it. Steps 1 to 6 and 8 are now built; step 7 (credits and hard+, [#156](https://github.com/stickleprojects/dungeon-crawler1/issues/156)) is deferred until most of the game is there (Kieron, 1 Jan 2027).

## The file

`data/levels/levels.cfg`, beside the maps and `balance.cfg`:

```
# The levels, in the order they are played. One map file a line; "#" starts a comment.
level-1.tmj
cinder-halls.tmj
```

Move a line to change the order; put `#` in front of it to leave a level out. The first line is the level the start screen highlights.

- It has the same comments and blank lines as `balance.cfg`, but no `name = value`: the order of the lines is the setting.
- It ships with `level-1.tmj`, then `cinder-halls.tmj` (the Cinder Halls map, step D6 of [plan-monsters](plan-monsters.md); added 29 Dec, when Kieron asked to choose between levels).
- On the desktop, edit the copy in the `levels` folder beside the game and restart, or edit the one in `data/levels` and rebuild. On Android it is inside the app, so a change needs a new build, as for `balance.cfg`.

## What happens in play

| When | What happens |
|---|---|
| **He wins** | "LEVEL CLEARED - TAP TO GO ON"; his state is saved for the next level, this level is torn down, and the next is loaded with the hero from the save |
| **He wins the last level** | "YOU WON - TAP FOR MAIN MENU"; the tap returns to the start screen and nothing is written (#154). The [harder step](#harder-after-each-win) is step 7 |
| **He dies**, or R is pressed | The level he is on starts again by the same load, so he has exactly what he had when he entered it |
| **The game is closed and opened** | He picks a slot. Then "CONTINUE" loads that slot's last level reached, with what he had when he entered it; or "NEW GAME", then a difficulty and a level, and has the state the slot holds for that level, or a new hero's if it holds none |

The tap still counts only from one second after the end, as now.

### The hero's state

- **Everything:** health, the fire staff, the instant cast, every other equipment slot, the weapon in his hand, and the torch, lit or not.
- **One rule:** the hero is the new hero's state overlaid with whatever state was loaded, all of it, a part or none. The new hero's state is defined once, `HeroState.NewHero(balance)`: full health, the sword and no fire staff, the torch carried and unlit, the other slots empty. A picked level the slot has nothing for is no state.
- **A state replaces what the map gives him.** `sword_only` on a map, or its lack, counts only when the map is played by itself with no state.
- **It works both ways.** If he missed the fire staff in level 1, the state saved for level 2 lacks it. So a later map that needs the staff should have a chest that gives it.
- **A chest with something he already has** gives a healing potion instead. Today it gives nothing, and a map that would surely give him a second fire staff is refused. That check stays, but it looks at one map alone and cannot see what is in his state.

**A risk to watch: low health.** If he enters level 2 with 3 hit points, every retry starts with 3. Kieron chose to keep everything, so the plan does that. The simple help is in the map: a potion chest near the start of each later level. If it still feels bad in play, healing him between levels is a small change.

### Harder after each win

**The ladder** climbs one step for each win of the last level, from the difficulty he chose: easy, medium, hard, hard+, hard++, hard+++, and so on, with no cap. The game keeps a **loop count**, how many times it has been won: the chosen difficulty and the loop count together give the step. Each slot keeps its own loop count (the agent's proposal). Open: whether picking a difficulty for a slot starts it again at no pluses.

**Each round starts fresh**, with a new hero's state. "Keep everything" is between levels, not between rounds. Open: what winning the last level writes in the slot, which already holds states from the round before.

**The formula** fits how difficulty works now: `balance.cfg` gives hard a factor for every monster's health, damage and speed, and health and damage are rounded to whole numbers. Each + adds a fixed share of hard's factor, by two new settings:

```
hard_plus.enemy_hp_step = 0.2        # each + adds this share of hard's hit points
hard_plus.enemy_damage_step = 0.15   # and this share of hard's damage
```

With n pluses: health factor = `hard.enemy_hp_factor` x (1 + 0.2 x n), and damage in the same way with 0.15.

| | Medium | Hard | hard+ | hard++ | hard+++ |
|---|---|---|---|---|---|
| Health factor | 1 | 1.25 | 1.5 | 1.75 | 2 |
| Damage factor | 1 | 1.25 | 1.44 | 1.63 | 1.81 |
| Banshee, hit points | 12 | 15 | 18 | 21 | 24 |
| Hollow Warden, damage of a blow | 7 to 10 | 9 to 13 | 10 to 14 | 11 to 16 | 13 to 18 |

- **Speed stays at hard's.** The Coffer already does 3.96 units a second on hard and the hero does 4, so any more and he could not get away.
- **The number of monsters stays too:** on hard, every placed monster already turns up.
- **It ends by itself.** The hero has 30 hit points and is no stronger at hard+++ than on easy. From ten pluses, the Warden's hardest blow kills him from full health.
- The start screen keeps its three buttons. Steps past hard are reached only by winning, or with `--difficulty hard++` for a test.

### Save slots

[ADR 137](adr/137-save-slots.md) has Kieron's words.

- **Three slots.** A slot holds one hero state for each level, under the level's file name, not its number, so changing the order is safe.
- **The slot comes first**, before anything else ([ADR 140](adr/140-continue-per-slot.md)).
- **"CONTINUE":** shown only when the chosen slot has a save, and highlighted; it names the level and the step, such as hard+. So each slot remembers the level last reached, the difficulty, the loop count and the seed: the same seed means the same monsters.
- **"NEW GAME":** beside it; then difficulty, level, load. A level the slot has a state for starts with that state; any other is loaded with no state, so with a new hero's. Today the level is picked first and a difficulty button starts the game, so step 6 changes the screen. Built already: a level picked there is loaded with no state ([ADR 134](adr/134-new-hero-on-the-start-screen.md)). There is still no way back to the start screen without closing the game.
- **When:** at the moment of a win, the state is saved for the next level, so a win is never lost by closing the game before the tap. The next level is then loaded from that save: there is no other way for the hero to reach it.
- **Winning a level again:** the developer's setting `replay_overwrites_next_level_state` says whether the next level's saved state is replaced. It has no control in the game. The agent proposes replace as the default. With keep, he starts the next level with the older state.
- **Where:** the player's own data folder (on Android, the app's private files), written the same safe way as the sound settings, so a game stopped half way does not leave half a file.
- **Room to grow:** later the save-as and load screens show each save's level name, date last saved, XP and so on. The save has its own version, and a property added later has a default. None of that is built now.

**A save that cannot be used** (damaged, or from another version of the format): the start screen says "SAVED GAME CANNOT BE USED", the log says why and names the wrong value, and it is not loaded. It does not stop the game: on a phone nobody could remove the file, so the game would never open again. Open for Kieron: what such a slot then offers.

## When the list is wrong

The game checks the whole list at launch and stops with an error that names the line and the entry. A mistake in level 2 must not wait until somebody has won level 1.

| Mistake | Result |
|---|---|
| `levels.cfg` is missing, or lists no level | Error |
| An entry has no such map file, or is a path and not a file name | Error (capitals matter, as they do on Android) |
| The same map is listed twice | Error: more likely a slip than a wish |
| A listed map does not load | Error, with the map's own reason |
| A listed map has no `goal` chest | Error: it could never be won, so the next level could never be reached |

Checking means reading every listed map at launch, but not its sprites. With two maps this should be quick; step 1 measures it.

## Which runs use the list and the save

| Run | Map | After a win | Save |
|---|---|---|---|
| A normal game | The list | The next level | Read and written |
| `--seed` or `--difficulty`, without `--map` | The list, from the first level | The next level | Not touched |
| `--map FILE` (Android `--es map`) | Only that map; the list is not read | The same map again, as today | Not touched |
| Playtester, play scripts and other automatic runs without `--map` | The first level in the list | As today; the playtester stops at the win | Not touched |
| Screenshots, `--tune`, stress runs | Their own fixed maps | As today | Not touched |

### Logs and replays

What he had on entering is part of what a level is, so map, seed and difficulty are no longer enough to play it again.

- **`RUN_START`** is written for each level loaded, and gains one key, `hero=`, with what he entered with. `LEVEL_SHOWN` is also written for each level.
- **The loop:** `difficulty=` gives the step played, such as `hard++`, and a new key, `loop=`, the loop count. The playtester's log records both. A replay plays at the logged step and refuses another one, as it does today for the difficulty.
- **`--hero`** (Android `--es hero`) takes that same JSON ([ADR 132](adr/132-carried-hero-json.md)), so what a log line holds plays the level again. It also tries a later level with full gear: `--map cinder-halls.tmj --hero ...`. What it leaves out is the new hero's, not the map's. Without it, `--map` gives a new hero the map's weapons.
- **Playtester:** one run stays one level. Its log's first line records what he started with, and a replay starts him with it and refuses a log without it. Older logs already need their own commit to replay.
- **The bots and saved games** planned in [plan-level1](plan-level1.md) need the same: one log for each level, with the start in it. The balance of a later level now depends on what he arrives with, so the bots must be given a typical start, or play the levels in order.

## How it is built

- **`LevelOrder`** (new, in `Game.Client/Maps`): takes the text and gives the names in order, and which comes after a given one. It replaces the constant `Rooms.LiveMap`, so which level is live becomes data. Errors are a format exception that names the line, as `BalanceFormatException` does.
- **The hero's state** is one small unchangeable record in `Game.Core`. A world can say what its hero's state is, and can be set up with one. A new hero's state is defined once. A win, death and R all make a fresh world from the state saved for the level, so "exactly what he had" needs no undo. One function writes it as JSON and one reads it, for the save, the log and `--hero`.
- **Changing level:** there is one load path: tear the level down, then load the level and the hero from the save. `GameShell` loads the map and builds the running game around it once; it must be able to do that again. The tap only asks for the next level; `GameShell` makes the change between two frames, because the tap arrives in the middle of an update. "LOADING..." shows meanwhile, as after the start screen.
- **The step** is a new small value, a difficulty and a number of pluses. `Difficulty` stays easy, medium and hard, because the start screen makes a button for each. `DifficultyScale` is the one place that applies the formula.
- **The two new settings change `balanceHash`** for every run, although no number up to hard changes. Results from before then will not match by hash.
- **The save** is a store of three slots behind an interface, as the sound settings are, so tests write no real file.
- **Packaging:** one more file in `src/Levels.props`, which both the desktop and the Android build use, and in the test projects that embed the levels.

**The main technical risk is memory.** Today the game builds once and leaves most clean-up to the end: `RunningGame.Dispose` releases only the HUD's picture. Building again for each level would leave the old level's drawing buffers and generated textures behind, and would load the sounds a second time. Step 3 has to release the first and keep the second. This matters most on the phone.

## Build steps

Sizes as in [the bestiary](bestiary.md#7-build-order).

| Step | Needs | Size |
|---|---|---|
| 1. `levels.cfg`, its reader and checks, packaging; the first entry is the live map. Nothing changes in play | – | S |
| 2. The hero's state, in `Game.Core`: read it from a world, start a world with it, as JSON and back; a chest with something he has gives a potion | – | M |
| 3. Release everything a level holds, so a level can be torn down and one loaded in the same run, the same level included. A test changes level several times and checks that textures do not pile up | 1 | M |
| 4. The start in the logs: `hero=` in `RUN_START`, `--hero`, the playtester's log and replay | 2 | S to M |
| 5. A win saves, tears down and loads the next level with the hero from the save; death and R load the same way; the new texts, the last level, the loading text. Checked on the desktop and the virtual phone, with memory before and after | 3, 4, 6 | M |
| 6. Save slots: the store and its format, the developer's overwrite setting, the slot first on the start screen, then "CONTINUE" or "NEW GAME" (difficulty, then level), a new hero where the slot has no state, and a save that cannot be used. Checked by closing and reopening on the desktop and the virtual phone | 2 | M |
| 7. The ladder: the formula and its two settings, the loop count in the game, `RUN_START` and the playtester's log (and the save, if it is kept there), and the step's name on the screen | 5 | M |
| 8. Add Cinder Halls to the list, in the PR that makes its map (D6), with a potion chest near its start | 5, D6 | one line |

Step 6 comes before step 5, because a win reaches the next level only through the save. Keeping everything, saving it and the ladder make this well over twice the first version, which had one M step; this has five. Steps 2 and 3 can be built at the same time.

**Built:** steps 1 to 6 and 8. Step 5 is #154, and the developer's setting is in `data/levels/developer.cfg`. Step 8's potion chest is #157, in the Gatehouse beside the start.

**Deferred:** step 7, credits and hard+ ([#156](https://github.com/stickleprojects/dungeon-crawler1/issues/156)), until most of the game is there (Kieron, 1 Jan 2027). Until then a win of the last level returns to the start screen (#154).

Steps 1 to 7 are tested with small maps, so they do not have to wait for Cinder Halls. Its line was added early, on 29 Dec 2026, with a level menu on the start screen (Kieron asked for both); step 8's potion chest followed (#157).

Tests check the list's reader with small made-up lists. For the real file they check only that every entry loads and can be won, never the order, so the levels can be moved about freely.

**Left out** (choosing a level from a menu was too, until Kieron asked for it on 29 Dec 2026; it is built): saving in the middle of a level, branching paths, and names or settings for each level. If a level needs a setting one day, it belongs in its map.

## Decisions

Kieron, 28 Dec 2026: "Keep Everything between levels, if you die we reload the last level, display you won once you complete the last level and restart", then "We reload the last level you made it to", then "Continue after winning increases difficulty, so we might need to add that to game state, a formula to apply to all monsters on hard+++". To the ladder and its amounts, proposed to him that day, he said "Agreed".

1. **After the last level:** "YOU WON", then start again from the first level, one step harder.
2. **Death:** the level he is on is loaded again.
3. **Between levels:** he keeps everything.
4. **Closing the game:** he picks his slot, and "CONTINUE" reopens it at the last level he reached. Since 29 Dec there are also [save slots](adr/137-save-slots.md).
5. **The ladder:** it climbs from the difficulty he chose; each + adds 20% monster health and 15% monster damage over hard, set in `balance.cfg`, with no cap.
6. **Each round** starts fresh, with the sword only.

7. **29 Dec:** three save slots with a hero state for each level, no state meaning a new hero, one load path, and a developer's setting for replacing a state ([ADR 137](adr/137-save-slots.md)).

**The agent's choices, for Kieron to change:** monster speed and numbers stay at hard's past hard; death gives back exactly what he had on entering the level, low health included; a state replaces a map's `sword_only`; a chest with something he has gives a potion; a win replaces the next level's saved state unless the setting says keep; a save that cannot be used is reported and not loaded.

## What was not checked

This comes from reading the code. The table of steps is worked out from `balance.cfg`, not played; whether hard+ is fun or fair is a guess until it is. Nothing was built or run. The time to load a second level and the memory it leaves behind are not measured, on the laptop or the phone.
