# Plan: level order

28 Dec 2026. Kieron asked for "a simple config file so we can juggle the levels if we want": winning a level leads to the next one. This is a proposal. Nothing is built or decided yet; the [four questions](#questions-for-kieron) are at the end.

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

| When | Today | Proposed |
|---|---|---|
| **He wins** | "LEVEL CLEARED - TAP TO RESTART"; the same level again | "LEVEL CLEARED - TAP TO GO ON"; the next level loads |
| **He wins the last level** | The same | "YOU WON - TAP TO PLAY AGAIN"; the first level loads |
| **He dies** | "YOU DIED - TAP TO RESTART"; the same level again | No change |
| **R key** | The same level again | No change, also after a win |
| **The game is closed and opened** | Level 1 | The first level in the file; progress is not saved |

The tap still counts only from one second after the end, as now.

**What carries over: nothing.** Each level starts with full health and with what its own map gives him: `hero_start` has both weapons, or the sword only if it is marked `sword_only`. So each level can be played, tested and balanced alone, and the order can change without breaking one. The cost is that he loses the instant cast after level 1, unless the next map has a chest that gives it.

The difficulty and the seed stay the same for the whole game. The difficulty is asked for once, on the start screen.

## When the file is wrong

The game checks the whole list at launch and stops with an error that names the line and the entry. A mistake in level 2 must not wait until somebody has won level 1.

| Mistake | Result |
|---|---|
| `levels.cfg` is missing, or lists no level | Error |
| An entry has no such map file, or is a path and not a file name | Error (capitals matter, as they do on Android) |
| The same map is listed twice | Error: more likely a slip than a wish |
| A listed map does not load | Error, with the map's own reason |
| A listed map has no `goal` chest | Error: it could never be won, so the next level could never be reached |

Checking means reading every listed map at launch, but not its sprites. With two maps this should be quick; step 1 measures it.

## Which runs use the list

| Run | Map | After a win |
|---|---|---|
| A normal game | The list | The next level |
| `--map FILE` (Android `--es map`) | Only that map; the list is not read | The same map again, as today |
| Playtester, play scripts and other automatic runs without `--map` | The first level in the list | As today; the playtester stops at the win |
| Screenshots, `--tune`, stress runs | Their own fixed maps | As today |

To try a later level on its own, use `--map cinder-halls.tmj`. It still asks for the difficulty.

**Logs.** `RUN_START` and `LEVEL_SHOWN` are written once for each level loaded, with its map name, so a log shows the order played. The seed is the same for each level, so `--map`, `--seed` and `--difficulty` from one `RUN_START` line play that level again.

**Playtester.** One run stays one level: its log has one map name and one map hash, and a replay needs both. Nothing changes there. To test level 2, give it `--map`. The bots and saved games planned in [plan-level1](plan-level1.md) should also keep one log for each level.

## How it is built

- **`LevelOrder`** (new, in `Game.Client/Maps`): takes the text and gives the names in order, and which comes after a given one. It replaces the constant `Rooms.LiveMap`, so which level is live becomes data. Errors are a format exception that names the line, as `BalanceFormatException` does.
- **Changing level:** `GameShell` loads the map and builds the running game around it once. It must be able to do that again. The tap only asks for the next level; `GameShell` makes the change between two frames, because the tap arrives in the middle of an update.
- **Restart stays as it is:** a fresh world on the loaded map, with no loading.
- **"LOADING..."** shows while the next level loads, as it does after the start screen.
- **Packaging:** one more file in `src/Levels.props`, which both the desktop and the Android build use, and in the test projects that embed the levels.

**The main risk is memory.** Today the game builds once and leaves most clean-up to the end: `RunningGame.Dispose` releases only the HUD's picture. Building again for each level would leave the old level's drawing buffers and generated textures behind, and would load the sounds a second time. Step 2 has to release the first and keep the second. This matters most on the phone.

## Build steps

Sizes as in [the bestiary](bestiary.md#7-build-order).

| Step | Needs | Size |
|---|---|---|
| 1. `levels.cfg`, its reader and checks, packaging; the first entry is the live map. Nothing changes in play | Answers below | S |
| 2. Release everything a level holds, and load a second level in the same run. A test changes level several times and checks that textures do not pile up | 1 | M |
| 3. A win leads on: the new texts, the last level, the loading text; checked on the desktop and the virtual phone, with memory before and after | 2 | S to M |
| 4. Add Cinder Halls to the list, in the PR that makes its map (D6) | 3, D6 | one line |

Until step 4 the list has one level. A win then says "YOU WON" and starts it again, almost as today. Steps 1 to 3 are tested with small maps, so they do not have to wait for Cinder Halls.

Tests check the reader with small made-up lists. For the real file they check only that every entry loads and can be won, never the order, so the levels can be moved about freely.

**Left out:** saved progress, a level menu, branching paths, and names or settings for each level. If a level needs a setting one day, it belongs in its map.

## Questions for Kieron

1. **After the last level?** *Recommended:* say "YOU WON", and a tap starts again from the first level.
2. **When he dies in level 2, where does he start again?** *Recommended:* at the start of level 2, as now. Going back to level 1 would be much harsher.
3. **Does he keep anything from one level to the next (health, weapons, the instant cast)?** *Recommended:* no. Each map says what he starts with.
4. **Should the game remember the level when it is closed?** *Recommended:* not yet. It starts at the first level each time; look at this again when there are three or more levels.

## What was not checked

This comes from reading the code. Nothing was built or run. The time to load a second level and the memory it leaves behind are not measured, on the laptop or the phone.
