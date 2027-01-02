# Dungeon crawler prototype

A one-room, low-resolution mobile dungeon crawler prototype (MonoGame, C#). It exists to prove three things on a real phone: the lighting, the tap controls and the frame rate. It is not the start of the full game. The brief is `PROMPT.md`; running decisions are in `DECISIONS.md`.

## Inspiration

- **Gameplay style: Dungeon Madness** (Android, Google Play: https://play.google.com/store/apps/details?id=com.pancik.android.dungeonmadness). Dark mossy dungeon, real-time combat, a spell/skill bar along the bottom, floating damage numbers. Our graphics are at a different resolution (higher than Dungeon Madness, per Kieron); the reference is for the gameplay feel, not the pixel size.
- **Visual target:** `reference/banshee-fireball-scene.gif` (diagonal brick room, torch light, a banshee and an orange fireball lighting the walls and floor).

## How work is tracked (trial)

Trial items are GitHub issues whose label is their state, and new decisions are ADRs in `docs/adr/`: see [docs/ways-of-working.md](docs/ways-of-working.md). `.github/workflows/issue-labels.yml`, `refine.yml` and `pr-criteria.yml` apply its rules with the scripts in `tools/issues` (tests: `python3 -m unittest discover -s tools/issues -p 'test_*.py'`). Refinement needs the `CLAUDE_CODE_OAUTH_TOKEN` secret.

## Layout

- `src/Game.Core`: simulation rules, no MonoGame, fixed 30 Hz timestep, seeded randomness. Its folders are its namespaces: `Maps` (tile map, the Tiled `.tmj` loader `TiledMap.cs`, terrain and how much it hinders, map checks), `Entities` (the entity, its parts for hero control, the enemy brain, opening and equipment, and the type tables, `TypeTables.cs`, which hold each enemy's behaviour and shape), `Balancing` (the numbers, read from the balance file), `Combat` (weapons, fireballs and damage), `Items` (chest rewards and floor items), `Movement` (footing, pathfinding, walking and the enemy crowd), `State` (what a world holds, its event log and state hash), `Heroes` (the hero's orders and turn) and `Enemies` (one class for each behaviour, and the enemies' turn); `World` (the only public entry to the simulation, which wires those together), the commands, events and settings stay at the top.
- `tests/Game.Core.Tests`: xUnit tests for Core, in folders and namespaces that match Core's (`Maps`, `Entities`, `Combat`, `Movement`, `Items`, `State`, `Heroes`, `Enemies`, `Balancing`); tests of the top-level types stay at the top, and the shared helpers are in `Support`. The other test projects follow the same rule.
- `src/Game.Bots`: players that are programs ("Bots", below). It references `Game.Core` and `Game.Screenplay`; `tests/Game.Bots.Tests` tests it on small inline maps.
- `src/Game.Screenplay`: our own small core of the Screenplay pattern (an actor, abilities, tasks, questions), with no dependencies ([why not a library](docs/adr/159-screenplay.md)); `tests/Game.Screenplay.Tests` tests it.
- `tests/Game.ShaderCases`, `tests/Game.Android.ShaderTests`: the shader cases, and the separate test app that runs them on Android.
- `src/Game.Client`: shared rendering, input and audio (no game rules). A real multi-target library (`net10.0` with MonoGame DesktopGL, `net10.0-android` with MonoGame Android) referenced by `Game.Desktop`, `Game.Android` and `Game.Client.Tests`. It also holds the typed launch options (`Launch/`) and reads Android's intent extras (`IntentOptions`); the desktop command line is read in `Game.Desktop` (`DesktopArguments`, System.CommandLine), so the launchers stay thin. Its folders are its namespaces; `Rendering` is divided into `Scene` (the draw list and its passes), `Lighting`, `Sprites` (sheets, generated pictures and animation), `Looks` and `Overlay` (HUD and overlays), and `Diagnostics` into `Stress`, `Frames` and `Jitter`, each with what fits none at its top.
- `src/Game.Desktop`, `src/Game.Android`: thin launchers. Each ships the levels (listed once in `src/Levels.props`) as plain files: Desktop copies them to `levels/` beside the executable, Android packs them as `levels/` assets.
- `data/levels` (Tiled maps and tileset) and `data/content` (shaders and sprite sheets, built by the MonoGame content pipeline): what the game is made of at build time. Source models stay in `assets/`.
  Lighting is one pass (`data/content/Lit.fx`): torches and fireballs light each pixel, and walls and characters cast shadows. `--map two-rooms.tmj` shows the wall shadows best, and `--map lava-room.tmj` shows lava, which glows by itself and uses no light slot. `--map cinder-halls.tmj` is the Cinder Halls, a whole level of six halls built round lava (the second level, after the live map; pick it on the start screen; [overview](screenshots/cinder-halls/map.png)). A map may place any number of torches: the 8 light slots go to those nearest the view (`TorchLightSelector`), and every torch shows its flame. The hero carries a torch of his own, put away at the start: the button right of the weapons lights it (play-script word `btn:torch`).
- `tools/sprites`: Blender export script and helpers that turn the 3D models into the sprite sheets (colour, normal and height images).
- `tools/ShaderCheck`: build step that fails on a compiled shader `break` that can never fire (run by `src/ShaderCheck.targets`).
- `tools/tiled`: builds the Tiled tileset (`data/levels`) from a manifest of models, and checks sample maps; see its README.
- `tools/new-map.py`: makes a room-grid map in `data/levels` (`tools/new-map.py NAME --size 20 --seed 2`; `--help` lists the room, monster, chest and torch counts) and a PNG preview drawn by the Tiled snap. Play it with `--map NAME.tmj`, or on Android with `--es map NAME.tmj` (the map must be in the APK, so build after making it). Tests: `python3 -m unittest discover -s tools -p 'test_new_map.py'`. `dungeon-20.tmj` was made with its defaults.

## Controls and weapons

- **Tap the floor** to walk there, a **chest** to open it. The buttons at the bottom choose the sword or the fire staff (where he starts with the sword only, the staff's button appears once he opens the chest that holds it).
- **Sword:** tap an enemy to fight it until it dies; hold on the floor to run after your finger.
- **Fire staff:** hold, aim and release. Each release throws one ball; without the instant cast (below) a tap never casts, so a tap on an enemy walks to where it stands. An enemy over lava, or other ground the hero cannot enter, is the exception: a tap on it casts at it. A ball aimed farther than the range (`fire_staff.range`), on the floor or at an enemy, flies only as far as that: the hero stays where he is, and the aim line ends where the ball will. The hero stands still for two thirds of a second (`fire_staff.wind_up_ticks`) before the ball leaves; moving cancels it, being hit does not. Casts are 2 s apart (`fire_staff.cooldown_ticks`), counted from the start of the wind-up; a release before then is remembered and thrown when the wait is over. A ball aimed at an enemy goes where it stands when the ball leaves.
- **Instant cast:** an item from a chest (level 1's is in the fourth room); the fireball button then shows a small bolt. With the fire staff chosen, a tap on a monster throws a ball at once, with no wind-up, for 4 to 5 damage instead of 6 to 9 (`fire_staff.instant_damage_min` and `max`). Range, splash and the 2 s wait are the full cast's: a tap during the wait is remembered, and a ball at a monster out of range falls short of it. Hold, aim and release is still the full cast, and a tap on the floor still walks. Found before the fire staff, it is kept and works once he has the staff.

## Sound and options

A game you play has effects for the sword swing, a monster hit, a fireball (thrown, burst, against a wall), a drunk potion and the Hollow Warden's warning, louder when near and to the side it happens on. There is no music yet.

The cog button, bottom left (desktop: also Escape), opens the options screen and pauses the game: volume and mute for music and for sound, and Back. (A phone's own Back button leaves the game, as before.) M mutes or unmutes both. The choices are saved in `settings.cfg` in the user's application data (Linux: `~/.local/share/dungeon-crawler1/`; Android: the app's private files).

Screenshot, trace, tune, play-script, stress and playtester runs make no sound, read no saved settings or games and have no options button.

The effects are our own, made by `python3 tools/audio/make_effects.py` into `data/audio/effects` (CC0); `data/audio/effects.cfg` says which file each one plays. They ship as `audio/` beside the desktop game and inside the APK.

## Running (desktop)

Shaders compile through Wine on Linux: `export MGFXC_WINE_PATH=$HOME/.winemonogame` before building.

The bar at the top left is the hero's health. The one at the top right names a monster you are fighting (hurt in the last 3 s) or are near (within 7 units, no wall between); otherwise there is none, and a disguised coffer is never named.

    dotnet build src/Game.Desktop
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll              # play (mouse = one finger; T or the torch button lights the carried torch; R restarts)
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --tune       # live look tuning (keys listed in docs/archive/DECISIONS-to-2026-12-23.md); add --tune-factory for the old neutral values
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --screenshot <prefix> --ticks 0,6   # fixed command list, saves PNGs
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --screenshot <prefix> --play-script "5,tap,banshee" --ticks 20   # drive the pointer headless (options at the top of src/Game.Desktop/DesktopArguments.cs)

**Level order.** `data/levels/levels.cfg` lists the levels in the order they are played: one map file name a line, `#` starts a comment, and the first line is the level the start screen highlights and a launch that skips it plays. Move a line to change the order; put `#` in front of it to leave a level out. It ships as a plain file in the `levels` folder beside the desktop game: edit that copy and restart (a rebuild from the repo copies the repo's file over an older edited copy), or edit the repo's file and rebuild. Android ships it inside the app, so a change needs a new build. The whole list is checked at launch: the game stops, naming the line and the entry, if the file is missing or lists nothing, or an entry is a path, has no map file (capitals matter), is listed twice, does not load, has no `goal` chest, or (where the start screen is shown) has a name its button cannot write (the font has Latin letters, digits and a few marks). A run given `--map` does not read it, nor do screenshots, `--tune` and stress runs. Winning a level leads to the next one in the list ([plan](docs/plan-level-order.md)).

**Level 1** (`data/levels/level-1.tmj`, 40 x 31 units) is the level the game plays: nine rooms, three by three. The hero starts with the sword only; the first room's chest holds the fire staff, the fourth room's the instant cast, and opening the last room's chest wins; on hard the fourth room has no monster ([plan](docs/plan-level1.md), [top-down picture](screenshots/level-1-map.png)). Two walls are lower: a fireball can be thrown over them into the next room from the right spot.

**See-through walls.** A wall that hides a monster, a closed chest, a potion or floor within the fire staff's range of the hero is drawn faded, and a tap or aim goes through it to what is behind ([before](screenshots/wall-fade/room5-before.png) and [after](screenshots/wall-fade/room5-after.png)). Only the picture and the pointer change: the wall still hides the hero from sleeping monsters and stops him walking.

**The Proving Hall** (`data/levels/proving-hall.tmj`, 22 x 16 units, `--map proving-hall.tmj`) was the live map before it: open floor, pillars and short walls to run round, and no monster near enough to notice the hero where he starts.

### Enemies

- **Banshee:** drifts to the hero and touches; no warning. It wakes when you come within 6 units with no wall between you, or when you hurt it from anywhere. Every monster wakes this way, at its own range: a wall of any height hides you from a sleeping one, but one already awake keeps coming.
- **Hollow Warden:** walks slowly to the hero, stops, raises its blade for 13 ticks and strikes where it was facing, so stepping out of reach or round it avoids the blow. It then stands still until 75 ticks after the wind-up began. It never overlaps another enemy. Level 1 and the Proving Hall have them. Numbers: `data/levels/balance.cfg`; design: `docs/enemy-designs.md`; how its sprites are made: `tools/sprites/hollow_warden.py`.
- **Cinder Shade:** stays 4 to 6 units off and backs away from a nearer hero. A ball of fire grows in its hands for 20 ticks, then it lobs it, at 8 units a second, at the spot where the hero stands; keep moving. Its fire hurts only the hero. Few hit points and slower than the hero: run it down. Level 1 and the Proving Hall have them. Sprites: `tools/sprites/cinder_shade.py`.
- **Gnashing Coffer:** passes for a chest; watch for a lid that moves. It wakes when you come within 1.5 units, try to open it or hurt it (a fireball on the floor beside a chest tests it safely), then hops after you and bites; step away while it gapes. Killing it counts as opening a chest, potion and all. Level 1 and the Proving Hall have them. Sprites: `tools/sprites/gnashing_coffer.py`.
- **Ember Wisp:** a drifting coal that crosses lava. Within 1 unit of you it swells and whitens for 15 ticks, then bursts; it bursts too when killed. The burst takes 5 to 7 from everything within 1.4 units that no wall shields, you and other monsters alike, so shoot it from afar, leave it behind, or set it off among them. One burst sets off the next. It is not on the live map yet: try `--map lava-room.tmj`. Its pictures are drawn by the game (`Rendering/Sprites/EmberWispTexels.cs`).
- **Slag Crawler:** a low beast of cooling rock that lives in lava and is faster in it than out. It wades out, its cracks brighten for 14 ticks, then it bites. Under half health it goes back into the lava and heals 3 hit points a second until whole, so get between it and the lava and finish it on stone. Not on the live map yet: `--map slag-pools.tmj`. Sprites: `tools/sprites/slag_crawler.py`.

### Chests and potions

Opening a chest drops a healing potion on the floor beside it; a Gnashing Coffer drops one when it dies, and nothing before. The potion lies there until the hero walks over it while hurt, and then gives back `healing_potion.heal` hit points (10 of his 30), never past full. At full health he leaves it where it is, so remember where it was. A chest the map says gives the fire staff drops nothing: the staff is his at once, and the same goes for the instant cast. If he has the one it gives already, it drops a healing potion instead. There is no inventory screen. The potion's picture is drawn by the game (`Rendering/Sprites/PotionTexels.cs`).

### Winning

A map may mark one chest as the goal (the object property `goal`; `tools/tiled/README.md`). Opening it wins at once, with monsters still alive: he takes no more orders, the monsters stop, "LEVEL CLEARED" shows, and a tap after a second starts the level again, as after dying. Level 1's last chest is one.

A map may also start the hero with the sword only (`sword_only` on the hero start) and say what a chest gives (`gives`: `healing_potion`, the default, `fire_staff` or `instant_cast`; `tools/tiled/README.md`). Level 1 does both. `sword_only` counts only in a run that does not start from the level buttons of the start screen, which always starts him without the staff. A map that could give him a second fire staff (he starts with it, or two chests give it) does not load.

### Balance
**Terrain.** A map may have a tile layer `terrain` that makes a floor tile fire, chasm, water or mud, with a look for it (lava is the one drawn look, of fire). It stops walking, never sight or shots. Each creature, the hero too, is one element (earth, air, fire, water or spirit), and the balance file says how much each terrain hinders each element, from 0 (not at all) through a share of its speed to 1 (cannot enter); paths go round slow tiles when that is quicker. The table and the reasons are in [docs/bestiary.md](docs/bestiary.md#terrain-and-elements). A tap on a tile the hero cannot enter does nothing, like a tap on a wall.

Health, speed, damage, ranges and timings of the hero, his two weapons and every enemy are in one text file, `data/levels/balance.cfg` (`name = value`, `#` comments, units in the file). It ships as a plain file in the `levels` folder beside the desktop game: edit that copy and restart, or point the game at another with `--balance FILE`. No rebuild is needed (a rebuild from the repo copies the repo's file over an older edited copy, so edit the repo's file there, or use `--balance`). Android ships the file inside the app. Every setting must be given exactly once: a missing, unknown or unusable one stops the launch and names it. Shapes (heights, wall clearance) stay in code, since the sprites are drawn to fit them. A dead enemy lies for `corpse.linger_ticks` (3 s), then fades over `corpse.fade_ticks` (1 s) and is gone; a dead Gnashing Coffer too, while a real chest stays.

Results record the balance they ran with: `balanceHash=`, `difficulty=` and `seed=` on `STRESS_START` and `STRESS_SUMMARY` lines and in the playtester's report, and a playtester replay refuses another balance or difficulty. The hash is of the numbers, so editing a comment or the `difficulty` line does not change it.

### Difficulty

Three difficulties: `easy`, `medium` and `hard`. Medium is the balanced baseline: the file's numbers as written. Easy and hard multiply every enemy's hit points, damage and speed by their factors in the balance file (`easy.enemy_hp_factor` and so on); the hero and his weapons are the same at all three. The easy and hard values are first choices, not yet played.

| | easy | medium | hard |
|---|---|---|---|
| Chance that each placed monster is there | 60% | 80% | 100% |
| Enemy hit points | x 0.8 | as written | x 1.25 |
| Enemy damage | x 0.75 | as written | x 1.25 |
| Enemy speed | x 0.9 | as written | x 1.1 |

A map's only monster of a kind on the difficulty played is always there, and so is one marked `always` on the map (`tools/tiled/README.md`). A monster can be limited to some difficulties (the object property `difficulties`, such as `hard`); on the others it is not there. A level never adds a monster: its monsters are those placed on the map, and the map property `allowed_monsters` (text, type names separated by commas) says which kinds it may place; a placed monster not in the list stops the load and is named. A map without the property allows whatever it places. Those kinds are also what the level loads: the sprite sheets of the hero and of each allowed kind (placed or not), and a slot each in the light shader's look arrays. There are 5 slots, so a level has room for 4 kinds; more is a load error that names them. A stress run loads its own room's characters (the hero and the banshee).

A live game opens on a **start screen** that asks first for one of three **save slots**; nothing is highlighted, so the screen never guesses one. Each slot shows the level last reached and the date saved, that it is empty, or `SAVED GAME CANNOT BE USED`. An empty slot offers **NEW GAME**: a difficulty, then a level of the [level list](#running-desktop) (the map's file name in words), which starts the game. A saved slot offers **CONTINUE** (the level last reached, with the difficulty and monsters the slot kept), a level pick at the slot's difficulty (with the state saved for that level, if any) and **DELETE**, which asks before it acts. Another slot can be picked at any step. Tap or click a button, or move the highlight with the arrows and press Enter or space. Every level is free to choose. A level played from these buttons with no saved state starts with a new hero's state (full health, the sword, no fire staff, an unlit torch), whatever its map gives him, and so does restarting it. A game given `--map` has no level buttons. A launch that names its run skips the screen: `--difficulty easy|medium|hard` or `--seed N` (Android `--es difficulty hard`, `--es seed N`) and plays the first level, as do screenshots, `--tune`, the jitter trace, `--play-script`, stress runs and the playtester. The only way back to the screen from a running game is to win the last level; otherwise close the game and open it again (on Android, remove it from the recent apps).

**Saved games.** Winning a level saves the next level's state in the picked slot at that moment, before any tap; only a win writes. The win screen says `LEVEL CLEARED - TAP TO GO ON`; the tap shows `LOADING...`, releases the level and loads the next one with the hero from the save. After the last level it says `YOU WON - TAP FOR MAIN MENU` and the tap returns to the start screen; that win writes nothing, so **CONTINUE** offers the last level again. Dying (and R) loads the level again the same way, with the hero as he entered it. A game that skips the start screen or names its hero goes from level to level too, but writes no file; with `--map`, and in automatic runs, the tap after a win starts the same level again (`LEVEL CLEARED - TAP TO RESTART`).

**Developer settings.** `data/levels/developer.cfg` (shipped like `levels.cfg`) has `replay_overwrites_next_level_state`: `true` (as shipped) and winning a level again replaces the hero state saved for the next one; `false` and he starts it with the older state. There is no control for it in the game. Each slot is a file, `save-slot-1.json` to `save-slot-3.json`, in the same folder as `settings.cfg`, written beside the old one and then moved over it. A save that is damaged, of another format version or of a level no longer listed is never loaded; the log says why (`SAVE_UNUSABLE slot=... `) and the slot offers only DELETE. A run given `--map`, `--hero`, `--seed`, `--difficulty` or `--play-script`, and every automatic run, neither reads nor writes a save.

Which monsters turn up comes from the world seed. A live game gets a new seed each launch and prints it (`RUN_START map=... balanceHash=... difficulty=... seed=... hero={...}`, one for each level loaded; on Android `adb logcat -s DOTNET`); R (and the tap after dying) loads the same level again with the same difficulty and seed, without the start screen. `--seed N` (Android `--es seed N`) plays it again, on the first level unless `--map` names another. A launch that skips the start screen keeps the map's own weapons, unless it names the hero.

**The hero at the start.** `hero=` at the end of that line is the state he entered the level with, as compact JSON ([ADR 132](docs/adr/132-carried-hero-json.md)). Give it back with `--hero` (Android `--es hero`) to play the level as he did; it also tries a later level with full gear. What the JSON leaves out is a new hero's, not the map's; `version` is needed. It wins over the new hero of a level picked on the start screen, and a stress run ignores it. A bad value stops the launch, naming it. The shell must pass it as one word:

    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --map cinder-halls.tmj --seed 5 --hero '{"version":1,"hp":3}'
    adb shell am start -n com.dungeoncrawler.prototype/crc644849253111735a62.Activity1 --es map cinder-halls.tmj --es seed 5 --es hero "'{\"version\":1,\"hp\":3}'"

 Every other run (screenshots, `--tune`, the jitter trace, `--play-script`, stress and the playtester) uses a fixed seed and medium, whatever the file says, unless asked otherwise, so it repeats and compares with earlier results. A stress run has every enemy its spec asks for.

### Enemy spacing

Banshees keep at least 1 unit from each other (`EnemyType.Spacing`, `src/Game.Core/Movement/EnemySpacing.cs`): a blocked one slides round or waits, and leftover overlap is pushed out. Sprites are wider than that on screen, so neighbours still overlap visually. Plan and limits: `docs/plan-enemy-separation.md`.

### Map checks

Every map that loads is checked (`src/Game.Core/Maps/MapRules.cs`; the numbers are in `MapLimits.cs`), and each finding is printed as a `MAP_WARNING` line (on Android, `adb logcat -s mono-stdout`). The game then runs, unless strict maps are on (desktop `--strict-maps`, Android intent extra `--es strictmaps 1`): then the launch stops with an error that lists the findings. A map that cannot be loaded fails either way.

| Rule | Finds |
|---|---|
| `hero-start` | no `hero_start` (the game cannot run such a map), or more than one (only the first is used) |
| `enemy-count` | more than 30 enemies: a warning threshold, not a limit, because no bigger load has been measured |
| `torches-per-screen` | more than 6 torches within one screen of floor (the 8 light slots less one for a fireball and one for a carried torch) |

To add a rule, implement `IMapRule` and list it in `MapValidator.Rules`.

Core tests: `dotnet test tests/Game.Core.Tests`; bot tests: `dotnet test tests/Game.Bots.Tests`; Screenplay tests: `dotnet test tests/Game.Screenplay.Tests`; input logic tests: `dotnet test tests/Game.Client.Tests`; shader build check: `dotnet test tests/ShaderCheck.Tests`.

**Shader cases on Android.** The shader tests are written once in `tests/Game.ShaderCases`; the client tests run them on the desktop, and `tools/emulator-shader-test.sh` runs them on the virtual phone (AVD `S24`, headless) in a separate test app, `tests/Game.Android.ShaderTests`, which is not part of the game. Run it after a shader change. CI does not.

While editing, `tools/test-changed.sh` runs only the tests named after the files you have changed (`tools/test-changed.sh origin/main` for the whole branch). Run the full suites before a PR.

**Mutation testing.** `~/.local/bin/heavy tools/run-mutation-tests.sh` (without `heavy` elsewhere) checks what the Core tests notice: [Stryker.NET](https://github.com/stryker-mutator/stryker-net) (5.3.0, Apache-2.0, a local tool in `dotnet-tools.json`, not part of the game) plants one small fault at a time in `src/Game.Core` and the script lists those no test failed on, with the score; the HTML report is in `coverage/mutation/reports/`. All of Core takes about half an hour; `--since:main` mutates only the files changed since `main`. It needs `jq`. On a pull request that touches Core or its tests, `.github/workflows/mutation.yml` does the same for the change and puts the list in the run's summary; no score fails it (`docs/adr/173-mutation-testing.md`).

Run `tools/format.sh` before every push: it formats the C# as `.editorconfig` says (whitespace and layout). CI runs `tools/format.sh --check` and fails on anything it would change.

### Version

The git tags are the one source of truth; the release workflow works out the next one (below). [MinVer](https://github.com/adamralph/minver) (build only, set up in `src/Directory.Build.targets`) reads the latest `v*` tag into every assembly: `v1.2.3` builds as `1.2.3`, and a commit after it as `1.2.4-alpha.0.N` (N commits later; `0.0.0-alpha.0.N` before the first tag). Android's `versionName` is that version and `versionCode` is the number of commits, so both need the full history (no shallow clone). Live play shows the version and short commit, faint, bottom right; screenshots, traces, tune and stress runs do not.

### CI and releases

`.github/workflows/ci.yml` runs on pull requests and on pushes to `main`: the Core, Screenplay, bot, client and shader check tests with the coverage gate (the shader check's run with the Core tests; the playtester's tests run with the client's, and the balance check's with either, as it uses the bots), then, side by side, `tools/ci/package.sh desktop` (self-contained Linux and Windows builds, and a screenshot run of the packaged Linux build) and `tools/ci/package.sh android` (the APK, and a check of its version stamp). The packages are kept as workflow artifacts for 14 days. Beside them, `tools/Playtest/run.sh journey all` plays the desktop [journeys](#journeys), when the game or the journeys changed; a failed journey fails CI. Passed or failed, their run folders and `journeys.log` (the printed result lines) are kept for 14 days as the artifact `journey-evidence-desktop`. The Windows build is cross-published on Linux and is not run by CI.

A pull request runs only what its own changes (against its base branch) need, as decided by `tools/ci/changes.sh` (tested by `tools/ci/changes-test.sh`, which CI runs first) from the paths `tools/ci/changed-paths.sh` lists (tested by `tools/ci/changed-paths-test.sh`). Pushes to `main` and releases run everything. The format check covers all the C# and runs every time, whatever changed.

| Changed | Core tests | Client tests | Desktop build | Android build | Desktop journeys |
|---|---|---|---|---|---|
| Docs only: `*.md`, `docs/`, `reference/`, `assets/`, `screenshots/` (not `*.hash`), `.gitignore`, the `*.png` and `*.tiled-project` files in `data/levels/`, `tools/` scripts CI does not use | | | | | |
| `screenshots/*.hash` | | yes | | | |
| `data/levels/balance.cfg` | yes | yes | yes | yes | yes |
| `tests/Game.Core.Tests/`, `tests/Game.Bots.Tests/`, `tests/Game.Screenplay.Tests/` (the bot and Screenplay tests run with Core's) | yes | | | | |
| `src/Game.Bots/`, `src/Game.Screenplay/` | yes | | | | yes |
| `tests/Game.Client.Tests/`, `tests/Playtest.Tests/`, `tests/BalanceCheck.Tests/`, `tools/BalanceCheck/` | | yes | | | |
| `tools/Playtest/` (the journeys are part of it) | | yes | | | yes |
| `src/Game.Desktop/` | | yes | yes | | yes |
| `src/Game.Android/` | | | | yes | |
| `src/Game.Client/`, the rest of `data/` | | yes | yes | yes | yes |
| Anything else (`src/Game.Core/`, props and targets, the solution, `.github/`, `tools/ci/`, an unknown path) | yes | yes | yes | yes | yes |

Static analysis runs only for the code a pull request changes (`tools/ci/changes.sh` decides this too):

| Changed | Scans |
|---|---|
| C# and .NET build files (`*.cs`, `*.csproj`, `*.props`, `*.targets`, `*.sln`, `global.json`, NuGet and tool manifests) | CodeQL C# |
| `*.py`, `ruff.toml`, `pyproject.toml` | CodeQL Python and Ruff |
| `.github/workflows/`, `.github/actions/` | CodeQL Actions |
| `codeql.yml`, `changes.sh`, `changed-paths.sh` | all of them |
| `ci.yml` (it holds the Ruff step) | CodeQL Actions and Python, Ruff |

CodeQL is `.github/workflows/codeql.yml`: security findings show on the pull request and under Security > Code scanning. A push to `main` and a weekly run scan every language, so `main` always has results to compare with. It is not part of `CI gate` and not a required check. A pull request that skips a language may show GitHub's "configurations not found" note on its code scanning check. Ruff runs in the `Detect changes` job with its rules in `ruff.toml` and its version pinned in `ci.yml`, so a finding fails `CI gate`; run `pipx run ruff==0.17.8 check` before pushing Python.

The job `CI gate` always runs, and fails if a job the change needed failed or was cancelled. It is the check to require on `main`; the others may be skipped. Changing only the base branch of a pull request does not start CI again: push to it, or close and reopen it.

To release: GitHub > Actions > Release > Run workflow, on `main`. `release.yml` takes the latest release tag and bumps it by the labels of the PRs merged since: `semver:major`, else `semver:minor`, else patch (no label needed). The first release is `v0.1.0`. It runs CI with that version, then publishes the packages as a GitHub release, which creates the tag. Pushing a `v*` tag by hand still works (a `-suffix` makes a pre-release).

#### Android signing

Android installs an update only if it is signed with the same key as the installed app. Without the secrets below, a release APK is signed with the build machine's throwaway debug key, so the app must be uninstalled before each update (which loses its data). To sign with a stable key, once:

1. Make the key outside the repo and back it up (if it is lost, every installed copy must be uninstalled to update): `keytool -genkeypair -v -keystore ~/dungeon-release.keystore -alias dungeon -keyalg RSA -keysize 4096 -validity 10000`
2. On GitHub: Settings > Environments > New environment `release`; under "Deployment branches and tags" add the branch rule `main` and the tag rule `v*`, so that only release builds can read the key.
3. Add the secrets to that environment (each `gh secret set` asks for the value):

        base64 -w0 ~/dungeon-release.keystore | gh secret set ANDROID_KEYSTORE_BASE64 --env release
        gh secret set ANDROID_KEYSTORE_PASSWORD --env release
        gh secret set ANDROID_KEY_ALIAS --env release        # dungeon
        gh secret set ANDROID_KEY_PASSWORD --env release     # the store password, unless you chose another

4. Uninstall the debug-signed app from the phone once; later releases then install over each other.

### AI playtester

`tools/Playtest` plays the game from pictures (`docs/plan-playtest-ai.md`, steps 1 to 5). Linux only; `run.sh` gives it a private display, so no window opens.

```
dotnet build tools/Playtest
tools/Playtest/run.sh session            # a player on stdin/stdout, one JSON line each way
tools/Playtest/run.sh scripted           # the built-in crude player fights the live map (it will not get through level 1; --map proving-hall.tmj is one room)
tools/Playtest/run.sh ai                 # a model plays, through Claude Code (needs `claude` on PATH, logged in)
tools/Playtest/run.sh replay <run folder>  # play the log again and compare the state hashes
tools/Playtest/run.sh playback <run folder>  # draw every frame and look for faults
tools/Playtest/run.sh review <run folder>    # after playback: a stronger model looks at the strips
```

Options for `session` and `scripted`: `--map <file>`, `--seed` (default 7), `--difficulty` (default medium), `--delay-ticks` (default 8), `--hash-interval` (30), `--out <folder>` (default `~/.local/share/dungeon-crawler1/playtests/`), `--max-turns` (scripted 200, ai 40). For `ai` also `--model` (default `haiku`) and `--max-cost-usd` (default 0.10, at the list price Claude Code reports; checked before each ask, so a run goes over by one ask at most).

The AI player is sent each picture, the picture of the turn before it, and a short note of its last 8 turns, besides fixed rules (how taps work, what the enemies look like, two tactics); nothing of the game's state. Every ask is a new `claude -p` with no tools, no MCP servers and no customisations, in an empty folder, so it cannot read the run's log or report; the run is refused if the session says otherwise, or would bill an API key. What it was asked, answered and cost, and the full ID of the model that answered, is in `ai.json` in the run folder. Measured on the sample room with haiku (26 Dec 2026): about 2,240 tokens in and $0.0006 a look; 40 looks took about 3 minutes and cost $0.024.

Each run folder gets a `report.md` for people: what the run ran on, which gate stopped it (if one did) or that the level was cleared, and, after `playback`, each finding with its strip of frames. A run stops when the screen is black or frozen, taps on visible things do nothing, or a living ghost that should be on screen changes no pixels for 3 turns running (the game is drawn with and without it, walls left out; this about doubles a session's run time).

Input lines: `{"type":"tap","x":500,"y":300}` (also `down`, `move`, `up`, `cancel`), `{"type":"key","key":"torch"}` (or `restart`), `{"type":"wait","ticks":30}` (ends early when the hero is hit, an enemy dies or the level is cleared), `{"type":"quit"}`. Each is answered with the next picture's path, size and tick, and nothing of the game's state. A win ends the run with a `cleared` line. A bad line ends the run with an error naming the value.

A run stops when the screen is black, one colour or frozen, or three taps running on something visible do nothing. A run's folder holds `run.jsonl` (first line: map, seed, settings, commit and the hero he started with; then inputs with ticks and state hashes), `game.log` and the pictures; keep it out of git. A replay starts him with the logged hero and refuses a log without it (one made before 29 Dec 2026). It needs the same commit, map and screen; uncommitted changes are not detected.

`playback` replays the run drawing two frames a tick and looks at each one: a black or blown-out picture or a jump in its light; sprites or the camera jumping, shaking or stuttering; animations without their cause, cut off, restarted, or with frames skipped or stuck. It writes `playback.json` (each finding with the frame, the tick and what had happened just before) and, in `clips/`, strips of the frames around each finding plus three samples. It fails on any finding, or if the state hashes differ.

`review` sends each strip of a playback to a model (`--model`, default `sonnet`; through Claude Code, shut in as the player is), with what was meant to happen and the frame the code flagged. It writes each verdict (fault, fine or unsure, with a few words) to `review.json` and `report.md`, and fails on any fault or if it could not judge every strip and finding. It refuses a playback whose replay diverged. `--max-cost-usd` (default 0.75) limits it. Measured 26 Dec 2026 with sonnet (3 strips of a scripted fight): about 2,500 tokens in, 700 out and $0.017 a strip, so a full 33 strips is about $0.56. A strip is 6 frames, a tenth of a second, so it cannot show what happens over longer.

#### Journeys

A journey plays the real game by touch, from the start screen, and passes or fails, naming the failed step (issue #159):

```
tools/Playtest/run.sh journey all           # every journey below, each with its own pass or fail
tools/Playtest/run.sh journey <name>        # one of them
```

| name | what it does | level |
|---|---|---|
| `new-game` | new game on easy; the Expert bot wins level 1, and the hero is carried to the next | shipped |
| `die-and-retry` | monsters kill him; a tap starts the level again with him whole | own small map |
| `continue` | he takes the fire staff and wins; the game is closed and opened again; CONTINUE gives him the next level as he won | own small maps |
| `potion-chest` | hurt, he opens the chest, takes the potion and is healed | own small map |
| `attacks` | the sword, an aimed fireball and an instant cast each hurt a monster | own small map |

Each journey is a class that implements `IJourney`; `journey all` finds them all and runs them in the order of their names. Every step states what must be true before it (he is whole, no potion is lying, the monsters took the hit points he lost), so that it cannot pass for another reason.

The small maps are in `tools/Playtest/Journey/Levels`; balance and tile sets are the shipped ones. A journey takes `--seed` (default 1) and `--out`. All of them take about three and a half minutes, most of it `new-game`. The same seed gives the same inputs and the same final state.

Each run folder has one folder per journey: `journey.json` (pass or fail, seed, the bot and its settings, every pointer event with its frame, and the "unintended touches"), `steps.jsonl` (a line per named step, with its tick, inputs and picture), `pictures/`, `game.log` and `saves/` (never your own). "Close and open again" is a new game object over the same save files in one process.

"Unintended touches" are where a finger could not do what the bot meant. They do not fail a journey. The known kinds:

- a walk to floor hidden behind a wall, or off the screen: the finger taps the nearest usable floor towards the hero instead;
- a walk or a chest tap on or beside an enemy: the game takes it as an attack or an instant cast;
- a chest off the screen: the tap becomes a walk;
- a tap on an enemy that has died since the bot saw it: the tap becomes a walk.

### Bots

`src/Game.Bots` plays a whole level with the commands a player sends (step 8 of [the level 1 plan](docs/plan-level1.md); the many-game report is step 9, below). `BotGame.Play(setup, BotSettings.For(kind))` gives `Won`, `Died` or `TimedOut` (10 minutes of game time), the ticks taken and the health left; the difficulty is the balance's and the seed the setup's, and the same ones give the same game. The balance check runs it.

Each bot is a Screenplay actor (`BotPlayer`). Its turn (`PlayTick`) sees the game through one ability (`IGameView`) and sends commands through another (`IGameCommands`), so the turn does not know whether it plays a simulated world, as here, or something else; the deciding is `BotBrain`'s.

The five kinds (`Beginner`, `Regular`, `Expert`, `SwordOnly`, `FireballOnly`) share their code and differ in `BotSettings`: reaction time, chance of dodging a warned blow, weapons, fireball accuracy, and what they know. A fireball is released on the monster, as a player's is, so it goes to where the monster stands when the wind-up ends. Each aimed throw is a seeded roll against the bot's accuracy (Beginner 70%, Regular and the one-weapon bots 85%, Expert 100%); a failed one lands on the floor wide of the splash. With the instant cast and the staff, a bot that uses both weapons taps a monster that has noticed it, out of the sword's reach and within 4 units. The Beginner collects and kills everything he sees: he fetches a potion whenever he is hurt at all (the other four only under half health) and goes after each monster before he opens another chest. A bot uses only what is on its screen (the camera's 28 x 25 units, `ScreenView`, a copy of the client's numbers), remembers the chests, potions, monsters and walls it has seen, and takes a sleeping Coffer for a chest.

### Balance check

`tools/BalanceCheck` has each bot play a level many times at each difficulty and writes a Markdown report: the targets (met, missed or cannot tell, allowing for the sampling error), wins, deaths and time-outs, and for each room the health lost, the monster that did it and the share of sword and fireball (by where the hero stood).

```
~/.local/bin/heavy tools/BalanceCheck/run.sh --out /tmp/balance.md                      # 200 games a cell, all 15 cells
~/.local/bin/heavy tools/BalanceCheck/run.sh --out /tmp/cell.md --bots expert --difficulties hard --games 1000
```

Options: `--map`, `--balance <file>` (proposed numbers, refused if they break `limits.cfg`), `--targets`, `--limits`, `--games` (200), `--first-seed` (1), `--bots` (`beginner,regular,expert,sword_only,fireball_only`), `--difficulties`, `--jobs` (half the cores), `--out`, `--diagnostics <file>` (a second report: for each bot, the games won beside those lost, with where and why the hero died, who was awake, what he did and took), `--bot-settings name=value,...` (for experiments: changes a trait of every bot played, such as `hunts_all_it_sees=false` or `reaction_ticks=5`; the names are in `BotOverrideParser.cs`). The targets and rooms are in `tools/BalanceCheck/level-1-targets.cfg`. The same inputs give the same report but for its `Commit:` and `Took:` lines.

### Measuring

A stress run (`--stress 8:30`) or a normal live run with `DC_LOG=1` prints one `STRESS_SUMMARY` line after the warm-up and the measured seconds: frame times, CPU time per part of `Draw`, draw and sprite counts, bytes allocated per frame, gen0 collections, commit, configuration, back buffer size and the map. `tools/perf-desktop.sh` runs the desktop comparison runs on the real GPU (it opens a window and takes the heavy lock); `tools/phone-stress.sh` does the phone's. Results: `docs/report-2026-12-24-measurement-baseline.md`.

**Level shown.** When the first frame of a level has been presented, the game writes `LEVEL_SHOWN map=<file> sinceStartMs=<n> sinceLoadMs=<n> levelMs=<n> deviceMs=<n> spritesMs=<n> shadersMs=<n> setupMs=<n> firstFrameMs=<n>` (stdout on desktop; on Android `adb logcat -s DOTNET`): the time since the process started, since the load began, and in each stage of the load (the stages add up to `sinceLoadMs`; `LoadStage.cs` says what each covers). It is written once per load; in a game somebody plays, dying and R load the level again, and so write it again. Time spent at the start screen is left out of `sinceLoadMs` and the stages (`sinceStartMs` still counts it); the screen writes `START_SCREEN selected=<highlighted key or none> <key>=x,y ...` when first drawn and each time its buttons change (keys: `slot1`..`slot3`, `new`, `continue`, `delete`, `confirm`, `keep`, `easy`, `medium`, `hard`, `level:<map>`). Scripts wait for this line (`tools/level-shown.sh`) rather than sleeping. `tools/emulator-smoke.sh [--apk FILE] [--map NAME]` installs the app on the virtual phone and launches it twice with a difficulty extra (so no start screen is timed), then once through the start screen, where it taps slot 1, NEW GAME, hard and the first level and checks that a hard game starts. It prints the lines, saves screenshots and fails with the app's log if the screen or the level does not appear.

### Coverage

Test package versions (xunit, runner, Test SDK, coverlet) are set once in `tests/Directory.Build.props`. To measure coverage and enforce the 90% line threshold:

```
dotnet test tests/Game.Core.Tests -p:CollectCoverage=true
dotnet test tests/Game.Bots.Tests -p:CollectCoverage=true
dotnet test tests/Game.Client.Tests -p:CollectCoverage=true
dotnet test tests/ShaderCheck.Tests -p:CollectCoverage=true
dotnet test tests/Playtest.Tests -p:CollectCoverage=true
dotnet test tests/BalanceCheck.Tests -p:CollectCoverage=true
```

A run below 90% line coverage fails. Reports (cobertura XML) go to `coverage/<project>/` (git-ignored). Scope: `Game.Core.Tests` measures `Game.Core`; `Game.Bots.Tests` measures `Game.Bots`; `BalanceCheck.Tests` measures the balance check; `Game.Client.Tests` measures the whole `Game.Client` library, rendering included. The rendering code is reached by tests that run `GameShell` in process (screenshot, play-script, debug passes, tune auto shot, jitter trace and stress modes), on a private virtual display; test files are excluded.

**Headless rendering tests.** The `GameShell` tests need `Xvfb` (package `xvfb`) on the PATH. `HeadlessDisplay` starts its own `Xvfb`, points the native `DISPLAY` at it, unsets `WAYLAND_DISPLAY`, forces `SDL_VIDEODRIVER=x11`, reads the native `DISPLAY` back and throws before any window exists if it is not the private one. So `dotnet test tests/Game.Client.Tests` from a normal terminal never opens a window on your screen, and you do not wrap it in `xvfb-run`. Rendering runs on the software GL driver (Mesa) and the whole suite takes about 45 s. The tests use a mock file system and a captured console. One process can only end one `Game.Run()` (a second crashes the SDL layer), so the tests drive frames with `RunOneFrame` until `GameShell.IsFinished`. `coverlet.collector` is also installed, for `dotnet test --collect:"XPlat Code Coverage"` (it has no threshold).

## Licence

Our own code and assets are under the MIT licence (`LICENSE`). Third-party files keep their own licences, kept beside them: the KayKit models and animations under `assets/` (CC0), and the MonoGame and SharpDX parts under `tools/ci/fxccs/`. The sound effects in `data/audio/effects/` are CC0.
