# Vocabulary

Draft for the owner's review. Nothing has been renamed.

**The rule.** A name says clearly and unambiguously what the thing holds or does, in the terms of the domain it serves. A noun that says only what form something has (text, a number, an entry) fails.

**Naming something:** use the noun or verb below whose definition fits. If none fits, add one with its definition in the same pull request.

**Reviewing a name:** for every noun and verb in it, ask what it means here, and whether that matches its definition below. No match means the name or the vocabulary is wrong; say which.

**One meaning each.** A term has one definition in its area, and a meaning has one term. Ordinary English and the framework's own names (`List`, `Parse`, `Dispose`) need no entry unless we use them in a special sense.

A number such as (D3) points to an open decision; the definition is then the one recommended there. Counts are uses in `src` and `tools` on the branch `feat/journeys-all`, without tests or comments, and are approximate.

## The game

### Nouns

| Term | Definition |
|---|---|
| hero | The one character the player controls. |
| map | The grid of tiles and the objects placed on it, as read from one map file. |
| level | A map as one stage of the game: played, won, and followed by the next in the level list. (D5) |
| balance | The numbers a game is played with (health, speed, damage, ranges, times), read from the balance file. |
| entity | Anything in the world with an id and a position: the hero, an enemy or a chest. An item on the floor is not one. |
| chest | A container the hero can open once. |
| enemy | A creature that fights the hero. A disguised one does not count until it wakes. (D1) |
| command | One instruction the client sends to the game: move, attack, open a chest. The game accepts or refuses it. |
| difficulty | Easy, medium or hard: how many enemies turn up and how strong they are. |
| tile | One square of the map's grid, one unit wide. |
| fireball | The ball of fire in flight, thrown by the hero or an enemy. Not the weapon that throws it. (D2) |
| torch | A flame that gives light: fixed to a wall, or carried by the hero. |
| event | Something that happened in the world on one tick, reported so that it can be shown, heard or counted. |
| weapon | What the hero fights with: the sword or the fire staff. (D2) |
| floor | Tiles without a wall, and the surface things lie on. |
| terrain | What a floor tile is made of when it is not plain floor: fire, chasm, water or mud. |
| item | Something the hero can own or use: a weapon, the torch, a potion, the instant cast. |
| order | What the hero has been told to do and is still doing. It comes from an accepted command. (D3) |
| brain | What an enemy is doing now, and how long until it can attack again. |
| ground | The flat plane that distances and directions are measured on, ignoring height. |
| hit points (`Hp`) | How much damage something can still take. At 0 it is dead. (D4) |
| wall | A tile with a height above 0. It blocks walking, and hides the hero from a sleeping enemy at any height. A fireball can pass over a low one. |
| room | An area of a level enclosed by walls and doorways. (D5) |
| wind-up | The warning time between starting an attack and the blow or throw. |
| cooldown | The ticks left before something can attack again. |
| behaviour | The way one type of enemy fights, such as keeping its distance or lying in wait. |
| range | The greatest distance at which something works, in units. |
| look | How a character or terrain appears on screen. Never what it does. (D12) |
| pickup | An item lying on the floor, waiting for the hero to walk over it. |
| burst | An enemy exploding and hurting everything near it. (D9) |
| contents | What a chest gives when opened. |
| impact | The place and tick at which a fireball landed or struck a wall. |
| home | The terrain a creature lives in and moves faster on. |
| splash | The distance from where a fireball lands within which it still hurts. |
| refuge | The tile of its home that a badly hurt creature goes to, to heal. |
| loadout | What is in the hero's equipment slots, and whether his torch is lit. |
| element | What a creature is made of (earth, air, fire, water, spirit). It decides how terrain slows it. |
| hindrance | How much a terrain slows a creature: 0 not at all, 1 it cannot enter. |
| goal chest | The chest that wins the level when opened. (D11) |
| save slot | One of the three places a player's game is saved in. |
| instant cast | The item that lets the hero throw a weaker fireball with no wind-up. |
| creature | Any living thing with an element, the hero included. Use it only where the hero counts too. (D1) |

### Verbs

| Term | Definition |
|---|---|
| attack | Fight a target, from walking up to it to the blow or throw. |
| open | Open a chest and release its contents. |
| cast | Carry out the hero's whole fireball attack: wind-up, then throw. |
| throw | Let a fireball go. (D2) |
| hit | Do damage to something: what a blow or fireball does when it connects. |
| strike | Deliver a close-range blow at the end of a wind-up. |
| heal | Give back hit points, never past the maximum. |
| wake | Stop being idle or disguised and start to fight. |
| notice | See the hero from within range, with no wall between. One of the causes of waking. |
| take | Pick up something and own it, or use it up. (D13) |
| drop | Leave an item on the floor. (D13) |
| spawn | Appear while the game runs. Things a map places are not spawned. (D14) |
| win | Finish the level by opening its goal chest. (D10) |

## Tools and testing

### Nouns

| Term | Definition |
|---|---|
| run | One launch of the game or a tool, from start to finish, with its settings and results. (D6) |
| bot | A program that plays by rules we wrote. It knows only what a player could see. |
| tune (values) | The appearance settings that can be changed live in tune mode. Game strength is balance. |
| journey | A scripted way through the real game by touch, which passes or fails. |
| picture | A finished drawn image of the game, as a player sees it. (D8) |
| result | The full record of how something finished, with its figures. (D10) |
| outcome | Which of the possible endings happened. (D10) |
| play script | A list of timed finger actions that drives the game without a person. |
| player | Whoever decides what the hero does: a person, a bot or an AI model. |
| replay | Playing a recorded run again to check that it ends the same. |
| playback | Replaying a recorded run while drawing every frame, to look for faults. |
| verdict | A judgement against a standard: fault, fine or unsure; target met or not. |
| finding | One fault that a check reports, with where it is. |
| gate | A check made during a run that stops it when it fails. |
| referee | What runs the gates. It sees the game's facts; the player never does. |
| target win rate | The share of games a bot should win at a difficulty. (D11) |
| held game | A game that stands still until its driver asks for the next frame. |
| seed | The number that fixes all randomness, so the same seed gives the same game. |
| state hash | A fingerprint of the whole world, used to prove that two runs match. |

### Verbs

| Term | Definition |
|---|---|
| record | Keep what happened, for a report or a replay. |
| press | Put a finger down on something and keep it there until release. |
| tap | Press and release at once, in one place. |
| aim | Choose where a fireball will land, before releasing it. |
| refuse | Say no to a command or a value, with the reason. (D15) |

## Shared programming terms

### Nouns

| Term | Definition |
|---|---|
| name | What a person or a file calls a thing. Two things of one sort never share a name. |
| tick | The smallest unit of game time, 1/30 second. All game times are counted in ticks. (D7) |
| state | Everything that must be kept to carry on from this moment. Say whose: `HeroState`, `WorldState`. |
| frame | One picture drawn to the screen, or one picture of a sprite's animation (say `SpriteFrame`). (D7) |
| key | The name to the left of `=` or `:` in a file or log line. A keyboard key says so: `TorchKey`. |
| settings | Values a person may change, read from a file or a screen. |
| options | What a launcher was asked for on its command line, fixed for the run. |
| unit | The world's measure of length: the side of one floor tile. |
| tag | The fixed name at the start of a log line, which tools search for. |
| slot | One of a fixed number of places that hold one thing each. Say which sort: save, equipment, light. |
| share | A part of a whole, from 0 to 1. (D16) |
| percent | A part of a whole, from 0 to 100. (D16) |
| factor | A number another is multiplied by. (D16) |

### Verbs

| Term | Definition |
|---|---|
| draw | Put something on the screen or into a picture. (D8) |
| parse | Turn text into a typed value, or throw saying what is wrong with it. |
| load | Fetch something from files and make it ready to use. |
| read | Get a value without changing anything. |
| save | Keep something so that it is still there after the game closes. |
| `Try...` | Attempt it and answer yes or no, without throwing for an ordinary no. |
| restart | Begin the same level again from its starting state. (D15) |
| reset | Put values back to what they were at first, with the level still running. (D15) |

## Needs your decision

Each row is one yes or no to the recommendation. The first six matter most.

| # | Terms | Meanings today, with an example | Recommendation |
|---|---|---|---|
| D1 | enemy, monster, creature, character | Enemy (360 uses, `EnemyType`) and monster (130, `SeenMonster`) are the same thing: the game says enemy, the bots and balance tools say monster. Creature (`creatureId`) usually means enemy too. Character (`CharacterLook`) is the hero or an enemy as drawn. | **Enemy** in code. Monster only in text players read and the map property `allowed_monsters`. Creature only when the hero counts too. Character only for drawing. |
| D2 | fireball, fire staff, sword, melee, ball, shot | `WeaponKind.Fireball` means the fire staff, `FireballSpeed` is about the ball in flight, and `BotKind.FireballOnly` means "fire staff only". `WeaponKind.Melee` means the sword, but `EnemyBehaviour.Melee` is a way of fighting. `ThrownBall` and `HasShot` are fireballs too. | Weapons are **sword** and **fire staff**; **fireball** is only the thing that flies; **melee** is only the enemy behaviour. Drop ball and shot for it. |
| D3 | command, order | A command is what the client sends (`MoveTo`). An order is what the hero is still doing (`OrderTargetId`). `CommandOrder` uses both for the second. | Keep both, as defined above. Rename `CommandOrder` to `HeroOrder`. |
| D4 | hp, hit points, health | `MaxHp`, `HitPointsTakenBySword` and `healthLost` are one quantity. | **`Hp`** in names, "hit points" in prose. |
| D5 | level, map, room | `Level` is a stage; `ChannelSettings.MaxLevel` is a sound volume. `Rooms` loads maps, and `StressRun.Room` is a whole map; `LevelGoals.Rooms` are real rooms. | Level is the stage, and sound uses **volume**. `Rooms` becomes `MapLoader`. |
| D6 | run, game, session | A run is a launch (`RunOptions`), a verb (`RunStep`) and the hero running (`MeleeRun`). `WorldSession` holds the world across restarts; `PlaySession` is one playtest. `BotGame` is one play of a level. | **Run** is one launch, and the verb "carry out". The hero **walks**. **Game** is one play of a level. **Session** is only the playtester's; `WorldSession` becomes `RestartableWorld`. |
| D7 | tick, step, frame, turn | `StepWorld` advances one tick. `HeldStep` is one frame. `ScriptStep` and a journey's `RunStep` are items in a list. A turn is part of a tick (`HeroTurn`), one picture and its answer (`Turn` in the playtester), or a rotation (`QuarterTurn`). | **Tick** for the clock, **frame** for drawing, **step** only for an item of a script or journey. **Turn** stays for whoever acts next; a rotation is an **angle**. |
| D8 | draw, render, picture, screenshot, shot, image | `Draw...` (60 names) and `Render...` (10) do the same job. `ShotFiles` and `ShotClock` shorten screenshot, next to `HasShot` for a fireball. | **Draw**. **Picture** is any drawn image; a **screenshot** is one saved by a screenshot run. Never "shot" alone. |
| D9 | burst, splash, impact, blast | `BurstRadius` is an enemy exploding; `ImpactBurstTicks` is a fireball's flash; comments also say blast. `FireballSplash` is a distance. | Burst is the enemy's. The fireball's picture is the **impact flash**. Blast is not used. |
| D10 | win, clear; die, dead; outcome, result, end | `GameEnd.Won`, `WorldOutcome.LevelCleared` and `DriverOutcome.LevelCleared` are one event; so are `Died` and `HeroDead`. `GameEnd` is an outcome by another name. | **Won** and **HeroDied**. An outcome is the one-of-several answer and a result the full record. Players still read "LEVEL CLEARED". |
| D11 | goal, target | Goal is the winning chest (`GoalChest`), a path's end (`goalX`) and a wanted win rate (`LevelGoals`). Target is what is attacked (`TargetId`), a drawing surface (`ShotTarget`) and a wanted win rate (`WinRateTarget`). | Goal is the chest; a path has a **destination**; a win rate has a **target**, always said in full; drawing keeps the framework's **render target**. |
| D12 | look, style, animation | `CharacterLook` is appearance. `HeldStep.Look` means "keep the pixels". `LookFor` and `LookAt` are verbs. `TerrainStyle` is appearance too. | Look is the noun only. Use **style** for nothing else but the map file's `style` property. Verbs: **search**, **face**. |
| D13 | take, drop | `TakePickups` picks up. `TakeBool` removes a JSON value. `TakeRefuge` goes somewhere. `DropPotion` leaves an item; `DropOrder` cancels. | Take and drop are for items. Otherwise **read**, **go to** and **cancel**. |
| D14 | spawn | The guidance says spawn is for run time, but `SpawnRoll` and `spawn_percent` choose which **placed** enemies are there when the level starts. | Call that **presence**: `PresencePercent`. |
| D15 | restart, reload, replay, rebuild, reset; refuse, reject | `RestartLevel`, `RequestLevelReload` and `ReplayLevelBannerText` are all "play this level again". `CommandResult.Reject` and `IsStrikeRecentlyRefused` are the same answer. | **Restart** and **refuse**. Replay is only for recorded runs. |
| D16 | share, percent, factor, scale, rate | `LevelBarShare` is 0 to 1, but `WinShare` holds percents. `HpFactor` and `DifficultyScale` both multiply. | Share is 0 to 1, percent 0 to 100, factor multiplies. Scale only for drawn size. |
| D17 | kind, type | `EntityKind`, `WeaponKind` and `EventKind` (about 250 uses together) list the possibilities; `EnemyType` and `ItemType` hold the numbers of one; `TerrainType` is a list again. | **Kind** is which one; **type** is the record describing it. `TerrainType` becomes `TerrainKind`. |
| D18 | pointer, touch, finger, press, click | `PointerPhase`, `_touchId` and `FingerDriver` are all the finger or mouse. `ClicksLandGate` is about taps. | **Pointer** is the input from finger or mouse; **touch** only where the device reports it; **tap** instead of click. |
| D19 | select, pick, choose, highlight | `SelectWeapon`, `PickedSlotNumber` and `StartMenu.Chosen` all mean the player's choice. `PickResult` is what lies under a pixel. | **Select** for the player's choice; **pick** only for finding what is under a pixel; **highlight** for the marked button. |
| D20 | mark | `MoveMark` is the ring on the floor, `CommentMark` the `#` in a file, `MarkHit` notes a tick, `PartTimer.Mark` starts a lap. | Mark is only something drawn for the player. Others: `CommentPrefix`, `RecordHit`, `StartLap`. |
| D21 | sighting | `Sighting` is two types: everything a bot saw on a tick, and one enemy's pixels in a picture. | Keep the bot's. The playtester's becomes `EnemyVisibility`. |
| D22 | aggro, leash | `AggroRange` and `LeashFactor` are gaming slang; the code that uses the first is called `Notices`. | `NoticeRange` and `GiveUpFactor`. |
| D23 | text | Like "word", it can be only a form. `DeathBannerText` is what the player reads; `TargetText` is a target as typed. | Allow it for writing shown to a person, or a file's unparsed contents (`ReadText`). Never for one value. |
| D24 | trace | `FireballTrace` works out a fireball's flight. `JitterTrace` is a file of measurements. | Trace is the recording. The other becomes `FireballFlight`. |

**Files and logs touched by these.** Renaming code is safe only if the written text stays. Balance file keys: `spawn_percent` (D14), `aggro_range` and `leash_factor` (D22). Sound settings keys: `music_level` and `sound_level` (D5). The `EVENT` log line prints event names straight from the code, `MeleeSwing` and `LevelCleared` among them (D2, D10). `journey.json` prints bot names the same way, `FireballOnly` among them (D2). The playtester's JSON files (`run.jsonl`, `playback.json`, `review.json`, `ai.json`, `journey.json`) also take their field names from the code, so renaming a property there changes the file.

## Fails the rule

These say only what form the thing has.

| Name today | What it really is | Proposed | Uses | Written to a file or log? |
|---|---|---|---|---|
| `SessionWord`, `ScriptedWord`, `ReplayWord`, `PlaybackWord`, `AiWord`, `ReviewWord`, `JourneyWord` | The playtester's command names | `SessionCommandName` and so on | 23 | **Yes:** `JourneyWord` is the `type` of each journey result line. All are typed on the command line. |
| `UnusableLogWord`, `UnsavedWinLogWord` | Tags that start a log line | `UnusableSaveTag`, `UnsavedWinTag` (as `RunStartTag`) | 4 | **Yes:** `SAVE_UNUSABLE`, `SAVE_SKIPPED` |
| `ButtonLogWord` | A button's key in the log line | `ButtonLogKey` | 3 | **Yes:** the `START_SCREEN` line, which the emulator scripts read |
| `WordOf`, `_actionWords`, `_entityWords`, `_buttonWords`, `TorchButtonWord`, and the field `Word` beside them | Names used in play scripts and player input | `NameOf`, `_actionNames`, `_entityNames`, `_buttonNames`, `TorchButtonName`, `Name` | 26 | **Yes:** the `SCRIPT` line and `run.jsonl` |
| `VerdictWords`, `VerdictWordConverter`, `DifficultyWordConverter`, `BotKindWords`, `Word(bot)` in a report | The written names of a verdict, difficulty or bot | `VerdictNames`, `VerdictNameConverter`, `DifficultyNameConverter`, `BotNames`, `NameOf(bot)` | 16 | **Yes:** `review.json`, `run.jsonl` and the balance reports |
| `mapWord`, `targetWord`, `roomWord`, `rangeWord`, `maxChangedWord`, `maxPercentWord`, `minWindUpWord`, `slowerWord`, `twoBallsWord` | Names of the entries in the goals and limits files | `mapEntryName`, `maxChangedSettingsEntryName` and so on | 29 | Read from those files, and shown in errors |
| `mapWords`, `targetWords`, `roomWords` | How many parts such a line has | `mapEntryPartCount` and so on | 6 | No |
| `TuneSetFromLogWord` | The value of `--tune-set` that means "use the tune log" | `TuneLogSourceName` | 3 | Typed on the command line |
| `Word(key, value)` in the two JSON readers | Reads a value that must be a name or text | `ReadName` for the hero, `ReadText` for the save slot | 8 | No |
| `word`, `words` (parameters and locals) | One value as written, or the parts of a line | What it names: `terrainName`, `elementName`, `botName`, `entryParts` | 88 | No |
| `Str` | Reads a text property of a map file | `ReadTextProperty` | 7 | No |
| `HeldThing`, `Things`, `thing` | An enemy or chest as last drawn on screen | `EntityOnScreen`, `EntitiesOnScreen` | 95 | No |
| `StressInfo`, `MeasuredRunInfo`, `InfoText`, `TileInfo` | The room and balance a run used; a measured run's settings; the text of its log line; a tileset tile's properties | `RunConditions`, `MeasuredRunSettings`, `RunSettingsText`, `TilesetTile` | 21 | Their **output** is the `STRESS_...` lines; the type names are not |
| `PickedSlotData` | The saved game in the chosen slot | `SelectedSave` | 3 | No |

"Word" alone is about 205 uses under 35 names in `src` and `tools`, and about 140 more in tests. Two Python constants in `tools/sprites/character_data.py` (`WORD_SETTING`, `WORD_SUFFIX`) fail the same way: they name the settings that are not numbers.
