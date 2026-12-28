# Plan: level order

28 Dec 2026. Kieron asked for "a simple config file so we can juggle the levels if we want": winning a level leads to the next one. He has [answered the questions](#decisions) of the first version. Nothing is built yet.

## The file

`data/levels/levels.cfg`, beside the maps and `balance.cfg`:

```
# The levels, in the order they are played. One map file a line; "#" starts a comment.
level-1.tmj
cinder-halls.tmj
```

Move a line to change the order; put `#` in front of it to leave a level out. The first line is where a new game starts.

- It has the same comments and blank lines as `balance.cfg`, but no `name = value`: the order of the lines is the setting.
- It ships with `level-1.tmj` only. The Cinder Halls map (step D6 of [plan-monsters](plan-monsters.md)) adds its own line.
- On the desktop, edit the copy in the `levels` folder beside the game and restart, or edit the one in `data/levels` and rebuild. On Android it is inside the app, so a change needs a new build, as for `balance.cfg`.

## What happens in play

| When | What happens |
|---|---|
| **He wins** | "LEVEL CLEARED - TAP TO GO ON"; the next level loads and he keeps everything |
| **He wins the last level** | "YOU WON - TAP TO PLAY AGAIN"; the first level loads with a fresh hero, at the same difficulty |
| **He dies**, or R is pressed | The level he is on starts again, and he has exactly what he had when he entered it |
| **The game is closed and opened** | "CONTINUE" on the start screen loads the last level he reached, with what he had when he entered it |

The tap still counts only from one second after the end, as now.

### What he keeps

- **Everything:** health, the fire staff, the instant cast, every other equipment slot, the weapon in his hand, and the torch, lit or not. Orders, waits and potions left on the floor are not his, so they stay behind.
- **What he carries replaces what the map gives him.** `sword_only` on a map counts only when a new game starts there, or when the map is played alone.
- **It works both ways.** If he missed the fire staff in level 1, he enters the next level without it. So a later map that needs the staff should have a chest that gives it.
- **A chest with something he already has** gives a healing potion instead. Today it gives nothing, and a map that would surely give him a second fire staff is refused. That check stays, but it looks at one map alone and cannot see what he brings with him.

**A risk to watch: low health.** If he enters level 2 with 3 hit points, every retry starts with 3. Kieron chose to keep everything, so the plan does that. The simple help is in the map: a potion chest near the start of each later level. If it still feels bad in play, healing him between levels is a small change.

### The saved game

- **What:** the level's file name, what he had on entering it, the difficulty and the seed. The same seed means the same monsters, so reopening the game gives the same level as dying does.
- **When:** at the moment of a win, for the next level, so a win is never lost by closing the game before the tap. Winning the last level removes the save.
- **Where:** `progress.cfg`, beside the sound settings in the player's own data folder (on Android, the app's private files). It is written the same safe way, so a game stopped half way does not leave half a file.
- **Changing the order is safe:** the save names the level, not its number. After it, the new order applies.

**Starting over from level 1:** the start screen gets one more button, "CONTINUE", shown only when there is a save, and highlighted. The three difficulty buttons mean **a new game** from the first level. No other menu is needed. The old save stays until the new game wins its first level, so a wrong tap loses nothing. There is still no way back to the start screen without closing the game.

**A save that cannot be used** (damaged, from another version of the format, or for a level no longer in the list): the start screen says "SAVED GAME CANNOT BE USED", the log says why and names the wrong value, and only a new game is offered. It does not stop the game: on a phone nobody could remove the file, so the game would never open again.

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

What he had on entering is now part of what a level is, so map, seed and difficulty are no longer enough to play it again.

- **`RUN_START`** is written for each level loaded, and gains one key, `hero=`, with what he entered with. `LEVEL_SHOWN` is also written for each level.
- **`--hero`** (Android `--es hero`) takes that same text, so a line from the log plays the level again. It also tries a later level with full gear: `--map cinder-halls.tmj --hero ...`. Without it, `--map` starts him as the map says.
- **Playtester:** one run stays one level. Its log's first line records what he started with, and a replay starts him with it and refuses a log without it. Older logs already need their own commit to replay.
- **The bots and saved games** planned in [plan-level1](plan-level1.md) need the same: one log for each level, with the start in it. The balance of a later level now depends on what he arrives with, so the bots must be given a typical start, or play the levels in order.

## How it is built

- **`LevelOrder`** (new, in `Game.Client/Maps`): takes the text and gives the names in order, and which comes after a given one. It replaces the constant `Rooms.LiveMap`, so which level is live becomes data. Errors are a format exception that names the line, as `BalanceFormatException` does.
- **What he carries** is one small unchangeable record in `Game.Core`. A world can say what its hero has, and can be set up with it. Death and R make a fresh world from the same record, so "exactly what he had" needs no undo. One function writes it as text and one reads it, for the save, the log and `--hero`.
- **Changing level:** `GameShell` loads the map and builds the running game around it once. It must be able to do that again. The tap only asks for the next level; `GameShell` makes the change between two frames, because the tap arrives in the middle of an update. "LOADING..." shows meanwhile, as after the start screen.
- **The save** is a store behind an interface, as the sound settings are, so tests write no real file.
- **Packaging:** one more file in `src/Levels.props`, which both the desktop and the Android build use, and in the test projects that embed the levels.

**The main technical risk is memory.** Today the game builds once and leaves most clean-up to the end: `RunningGame.Dispose` releases only the HUD's picture. Building again for each level would leave the old level's drawing buffers and generated textures behind, and would load the sounds a second time. Step 3 has to release the first and keep the second. This matters most on the phone.

## Build steps

Sizes as in [the bestiary](bestiary.md#7-build-order).

| Step | Needs | Size |
|---|---|---|
| 1. `levels.cfg`, its reader and checks, packaging; the first entry is the live map. Nothing changes in play | – | S |
| 2. What the hero carries, in `Game.Core`: read it from a world, start a world with it, as text and back; a chest with something he has gives a potion | – | M |
| 3. Release everything a level holds, and load a second level in the same run. A test changes level several times and checks that textures do not pile up | 1 | M |
| 4. The start in the logs: `hero=` in `RUN_START`, `--hero`, the playtester's log and replay | 2 | S to M |
| 5. A win leads on with everything he has, death restores it; the new texts, the last level, the loading text. Checked on the desktop and the virtual phone, with memory before and after | 2, 3, 4 | M |
| 6. The save, "CONTINUE" on the start screen, and a save that cannot be used. Checked by closing and reopening on the desktop and the virtual phone | 5 | M |
| 7. Add Cinder Halls to the list, in the PR that makes its map (D6), with a potion chest near its start | 5, D6 | one line |

Keeping everything and saving it make this roughly twice the first version, which had one M step; this has four. Steps 2 and 3 can be built at the same time.

Until step 7 the list has one level. A win then says "YOU WON" and starts it again, almost as today, and there is never a save. Steps 1 to 6 are tested with small maps, so they do not have to wait for Cinder Halls.

Tests check the list's reader with small made-up lists. For the real file they check only that every entry loads and can be won, never the order, so the levels can be moved about freely.

**Left out:** choosing a level from a menu, several saved games, saving in the middle of a level, branching paths, and names or settings for each level. If a level needs a setting one day, it belongs in its map.

## Decisions

Kieron, 28 Dec 2026: "Keep Everything between levels, if you die we reload the last level, display you won once you complete the last level and restart", and then "We reload the last level you made it to".

1. **After the last level:** "YOU WON", then start again from the first level, with a fresh hero.
2. **Death:** the level he is on is loaded again.
3. **Between levels:** he keeps everything.
4. **Closing the game:** it reopens at the last level he reached. This is how his second message was read; he did not name closing the game.

**The agent's choices, for Kieron to change:** death gives back exactly what he had on entering the level, low health included; carried gear replaces a map's `sword_only`; a chest with something he has gives a potion; "CONTINUE" beside the difficulty buttons, which start a new game; the old save stays until the new game's first win; a save that cannot be used is reported and not loaded.

## What was not checked

This comes from reading the code. Nothing was built or run. The time to load a second level and the memory it leaves behind are not measured, on the laptop or the phone.
