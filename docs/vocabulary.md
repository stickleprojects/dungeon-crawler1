# Vocabulary

The names to use in code, documents and talk. Decided by the owner. Nothing has been renamed yet.

## Rules

- A name says clearly and unambiguously what it holds or does in its domain: a noun for values and types, a verb phrase for changes. There is no list of banned words.
- That existing code uses a name is no reason to copy it, if it fails the rule above.
- Where D&D has a term whose meaning matches, use it. The source is the [System Reference Document 5.2.1](https://www.dndbeyond.com/srd) (SRD).
- One term has one meaning in its area, and one meaning has one term. Ordinary English and the framework's own names (`List`, `Parse`, `Dispose`) need no entry. If no term here fits, add one in the same pull request.

## Terms: the game

| Term | Meaning |
|---|---|
| creature | Anyone who lives and acts, the hero included (SRD p. 179). |
| monster | A creature the game controls (SRD p. 185). Not "enemy". |
| hero | The creature the player controls. |
| entity | Anything in the world with an id and a position: a creature or a chest. An item on the floor is not one. |
| order | An instruction given to a creature, such as move to or attack. The game accepts or refuses it. |
| action | What a creature does. |
| weapon | A physical thing held and used to attack: sword, fire staff. Not only the hero's. |
| wielder | The creature that holds a weapon. |
| spell | Something cast, by any caster. A weapon may cast one: the fire staff casts fireball. Every spell travels as a missile, over a distance that may be zero. |
| missile | Anything that travels to its target: a fireball, an arrow, a thrown spell. A fireball is never a weapon type. |
| attack type | Melee or ranged (SRD p. 15), for weapons and spells. Not "reach". |
| effect | What a weapon or spell does: harm, heal, freeze. Elemental or spiritual. |
| aimed cast, instant cast | Two ways of targeting a spell. |
| area of effect | Where a spell or a death spreads its effect: an initial effect, a radius and a dropoff. Replaces splash, burst and blast radius. |
| hit points (`Hp`) | How much damage something can still take (SRD p. 16). At 0 it is dead. |
| wind-up, cooldown | The warning time before a blow or throw; the ticks before the next one. |
| behaviour | The way one type of monster fights: the set of states it is built from. |
| state | What a creature is doing now (idle, approaching, winding up), and when it moves on. |
| stat block | A creature's numbers: reach, speed, damage (SRD p. 188). |
| range | The greatest distance at which something works, in units. |
| notice range | How near a monster notices the hero. |
| attack cancel range | The distance past which a monster gives up an attack it has started. |
| element | What a creature is made of (earth, air, fire, water, spirit). |
| map | The grid of tiles and the objects placed on it, as read from one map file. |
| `GameLevel` | A map played as one stage. |
| room | An area of a map enclosed by walls and doorways. |
| tile, unit | One square of the grid; its side is the unit of length. |
| wall, floor, terrain | A tile with height; a tile without; what a floor is made of (fire, chasm, water, mud). |
| hindrance, home, refuge | How much a terrain slows a creature; the terrain it lives in; the tile it goes to, to heal. |
| chest, goal | A container opened once; the winning chest. |
| item, pickup | Something the hero can own or use; an item lying on the floor. |
| destination, target | Where a path ends; what is attacked or aimed at. |
| appearance | How a creature or terrain looks on screen. Never what it does. |
| presence | Whether a placed monster is there when the level starts (`PresencePercent`). |
| difficulty | Easy, medium or hard. |
| event | Something that happened on one tick, reported to be shown, heard or counted. |
| `GameLevelCompleted`, `HeroDied` | The goal was opened; the hero reached 0 `Hp`. |
| outcome, result | Which way something ended; the full record of it. |

**Verbs.** *Attack*, *cast*, *throw*, *strike* (a melee blow), *hit*, *heal*, *open*, *wake*, *notice*, *sprint* (the hero running), *search*, *face* (turn towards). *Spawn*: be created during play. *Pick up* and *drop*: items only. *Restart*: play the level again. *Refuse*: say no to an order or a value, with the reason.

## Terms: tools and testing

| Term | Meaning |
|---|---|
| game | One play of a level. |
| run | One launch of the game or a tool, with its settings and results. |
| session | The playtester's held game, and nothing else. |
| held game | A game that stands still until its driver asks for the next frame. |
| command | Only what is typed on a command line. |
| bot, player | A program that plays by rules we wrote; whoever decides what the hero does. |
| journey, play script, step | A scripted way through the game that passes or fails; a list of timed touches; one item of either. |
| sighting, `CreatureVisibility` | Everything a bot saw on a tick; how much of one creature shows in a picture. |
| trace | A recording of measurements. |
| record, replay, playback | Keep what happened; run it again to check it ends the same; replay it drawing every frame. |
| gate, referee, finding, verdict | A check that stops a run; what runs the gates; one fault reported; a judgement against a standard. |
| win rate target | The share of games a bot should win at a difficulty. Always said in full. |
| balance, tune values | The numbers of game strength; the appearance values changed live. |
| seed, state hash | The number that fixes all randomness; a fingerprint of the world. |

## Terms: programming

| Term | Meaning |
|---|---|
| tick, frame, turn | 1/30 s of game time; one picture drawn, or one of an animation; one actor's go. A rotation is an **angle**. |
| draw, picture, screenshot | Put on screen or into an image; a drawn image; one saved to a file. Never "shot". |
| render target | The framework's drawing surface. |
| pointer, touch, tap | Input from finger or mouse; only what a device reports as touch; press and release at once. Not "click". |
| select, pick, highlight | The player's choice; find what is under a pixel; mark out a button. |
| mark | Something drawn. |
| `…Tag`, `CommandNames.X`, `…Name` | The start of a log line; a command's name; any other written name. |
| text | Writing a person reads, or a file's unparsed contents. Never one value. |
| type | Which one: `WeaponType`, `OrderType`, `AttackType`. The record of one's numbers is named for what it holds. |
| volume | Loudness of sound. "Level" is not used for it. |
| share, percent, factor, scale | 0 to 1; 0 to 100; a multiplier; drawn size only. |
| parse, load, read, save, `Try...` | Text to a typed value or throw; fetch and make ready; get without changing; keep after closing; answer yes or no without throwing. |

## Renames

Counts are approximate uses in `src` and `tools`, without tests or comments; one use can fall in two rows. **Written** says whether text in a file, log or screen changes.

| Current | New | Uses | Written |
|---|---|---|---|
| `Command`, `MoveTo`'s base (D3) | `Order` | 70 | No |
| `CommandResult`, `.Reject` | `OrderResult`, `.Refuse` | 70 | No |
| `CommandOrder` | `OrderType`, or removed | 37 | Check the playtester's JSON |
| `IGameCommands`, `CommandSource`, `PlayerCommands`, `RecordCommand`, `DeliverTouchCommand` and the like | `…Orders`, `OrderSource` and so on (command-line `…Command` types stay) | 85 | No |
| `DropOrder` | `CancelOrder` | 16 | No |
| `HeroOrders` | name to be chosen (Still open) | 3 | No |
| `Enemy*`, `IsEnemy`, `LivingEnemies` (D1) | `Monster*` | 400 | **Yes:** `EVENT` names `EnemyAttack`, `EnemyWindUp`, `EnemyWoke` |
| `EnemyType`; `ItemType` (D17) | `MonsterStatBlock` (SRD "stat block", p. 188); `ItemDefinition` | 30; 4 | No |
| `WeaponKind.Melee`, `.Fireball` (D2) | `WeaponType.Sword`, `.FireStaff` | 65 | Saves already write `sword`, `fire_staff` |
| `FireballOnly` (bot and weapon choice) | `FireStaffOnly` | 7 | **Yes:** `journey.json`, balance reports |
| weapon labelled `"fireball"` in hit-point figures | `"fire staff"` | 1 | **Yes:** balance report |
| `WeaponKind`, `EventKind`, `BotKind`, `PickKind`, `PickupKind` (D17) | `…Type` | 230 | Check JSON property names; the values do not change |
| record `EntityType`; then `EntityKind` (D25) | `EntityDefinition`; then `EntityType` | 90 | No |
| `LevelOrder`, `DrawOrder` (a sequence) (D25) | `LevelList`, `DrawSequence` | not counted | Check data keys and file names |
| `ThrownBall`, `SeenBall`, `Balls`, `GatheringBall` (D2) | `…Missile` | 40 | No |
| `HasShot` | `HasClearThrow` | 2 | No |
| `FireballTrace` (D24) | `MissileFlight` | 10 | No |
| `FireballSplash`, `BallSplash`, `Splash`, `BurstRadius` (D9) | `AreaOfEffect` (initial effect, radius, dropoff) | 45 | Setting keys: Still open |
| `MaxHp`, `HpFactor`, `HeroHp` (D4) | no change; `HitPoints…`, `…Health…` become `…Hp…` | 20 | Check JSON property names |
| `Level` (D5) | `GameLevel` | 60 | No |
| `Rooms` (loads maps); `StressRun.Room` | `MapLoader`; `Map` | 15 | No |
| `MaxLevel`, `MusicLevel`, `EffectsLevel` (sound) | `…Volume` | 15 | Setting keys: Still open |
| `WorldSession` (D6) | `RestartableWorld` | 40 | No |
| `MeleeRun`, `HoldRun` | `MeleeSprint`, `HoldSprint` | 5 | No |
| `HeldStep`; `StepWorld` (D7) | `HeldFrame`; `TickWorld` | 24; 5 | No |
| `ShotFiles`, `ShotClock`, `ShotTarget`, `BeginShot`, `autoShot*` (D8) | `ScreenshotFiles`, `RunTicks`, `ScreenshotTarget`, `BeginScreenshot`, `autoScreenshot*` | 65 | No |
| `Render*`, `Rendering` (but not render targets) | `Draw*`, `Drawing` | 230 | No |
| `LevelCleared`, `GameEnd.Won`, `*WonLevel`, `*LevelWon` (D10) | `GameLevelCompleted`, `…CompletedLevel` | 55 | **Yes:** `EVENT` line, `run.jsonl` type `cleared`. Banner text stays |
| `HeroDead`, `GameEnd.Died` | `HeroDied` | 15 | Check the playtester's JSON |
| `GameEnd`, `GameResult.End`, `PointerOutcome` | `GameOutcome`, `.Outcome`, `PointerResult` | 15 | No |
| `goalX`, `goalZ` (a path's end) (D11) | `destinationX`, `destinationZ` | 12 | No |
| `LevelGoals` (wanted win rates) | `LevelTargets` | 10 | No |
| `CharacterLook`, `TerrainLook`, `LevelLooks`, `…Look` (D12) | `…Appearance` | 130 | Check data keys |
| `HeldStep.Look`; `LookFor`, `LookAt` | `KeepPicture`; `SearchFor`, `Face` | 15 | No |
| `TakePickups`; `TakeBool`; `TakeRefuge`; `PickupTaken` (D13) | `PickUpItems`; `ReadBool`; `GoToRefuge`; `ItemPickedUp` | 15 | **Yes:** `EVENT` name |
| `SpawnRoll`, `SpawnPercent` (D14) | `PresenceRoll`, `PresencePercent` | 13 | No: `spawn_percent` stays |
| `RequestLevelReload`, `ReplayLevelBannerText`, `Rejected` (D15) | `RequestLevelRestart`, `RestartLevelBannerText`, `Refused` | 30 | No: banner text stays |
| `WinShare` (holds percents); `DifficultyScale` (D16) | `WinPercent`; `DifficultyFactors` | 4; 7 | No |
| `ClicksLandGate`, `FingerDriver` (D18) | `TapsLandGate`, `PointerDriver` | 6 | Check the gate's name in `run.jsonl` |
| `PickedSlotNumber`, `Chosen`, `StartPickedLevel` (D19) | `SelectedSlotNumber`, `Selected`, `StartSelectedLevel` | 30 | No |
| `PickedSlotData` | `SelectedSave` | 3 | No |
| `CommentMark`, `MarkHit`, `PartTimer.Mark` (D20) | `CommentPrefix`, `RecordHit`, `StartLap` | 15 | No |
| playtester `Sighting`, `Sightings` (D21) | `CreatureVisibility`, `CreatureVisibilities` | 10 | Check field names in `review.json`, `ai.json` |
| `AggroRange`; `LeashFactor`, `LeashRange` (D22) | `NoticeRange`; `AttackCancelRange` | 7; 10 | **Yes:** `aggro_range` becomes `notice_range`; `leash_factor` becomes `attack_cancel_range`, a distance (banshee 1.5 = 1.2 × 1.25) |
| `SessionWord`, `ScriptedWord`, `ReplayWord`, `PlaybackWord`, `AiWord`, `ReviewWord`, `JourneyWord` | `CommandNames.Session` and so on | 23 | No, if the values stay |
| `UnusableLogWord`, `UnsavedWinLogWord` | `UnusableSaveTag`, `UnsavedWinTag` | 4 | No, if the values stay |
| `ButtonLogWord`, `TorchButtonWord`, `WordOf`, `_actionWords`, `_entityWords`, `_buttonWords`, their `Word` field | `ButtonLogName`, `TorchButtonName`, `NameOf`, `_actionNames` and so on, `Name` | 29 | No, if the values stay |
| `VerdictWords`, `VerdictWordConverter`, `DifficultyWordConverter`, `BotKindWords`, `Word(bot)` | `VerdictNames`, `VerdictNameConverter`, `DifficultyNameConverter`, `BotNames`, `NameOf` | 16 | No, if the values stay |
| `mapWord`, `targetWord` and the other goals-file entry names; `mapWords` and the like | `mapEntryName` and so on; `mapEntryPartCount` and so on | 35 | No |
| `TuneSetFromLogWord` | `TuneLogSourceName` | 3 | No |
| `Word(key, value)` in the two JSON readers; `Str` | `ReadName`; `ReadNameProperty` | 15 | No |
| `word`, `words` (parameters and locals) | what each names: `terrainName`, `botName`, `entryParts` | 90 | No |
| `WORD_SETTING`, `WORD_SUFFIX` (Python) | `DIFFICULTY_SETTING_NAME`, `ELEMENT_SETTING_SUFFIX` | 3 | No |
| `HeldThing`, `Things`, `thing` | `EntityOnScreen`, `EntitiesOnScreen` | 90 | No |
| `StressInfo`, `MeasuredRunInfo`, `InfoText`, `TileInfo` | `RunConditions`, `MeasuredRunSettings`, `RunSettingsText`, `TilesetTile` | 17 | No |

## Decisions

| Id | Decided |
|---|---|
| D1 | Creature is anyone, monster is game-controlled. Not enemy. |
| D2 | Weapon, wielder, spell, missile, attack type and effect as above. A fireball is never a weapon type. |
| D3 | Order is given to a creature; action is what it does; command is only typed on a command line. Nothing is named after the receiver (no `HeroOrder`). |
| D4 | `Hp`. |
| D5 | `GameLevel`, map, room. Sound uses volume. |
| D6 | Game, run, session (the playtester's only), sprint. |
| D7 | Tick, frame, step, turn. A rotation is an angle. |
| D8 | Draw, picture, screenshot. Never shot. |
| D9 | Settled by area of effect. |
| D10 | `GameLevelCompleted` (not cleared or won; banner text unchanged), `HeroDied`, outcome, result. |
| D11 | Goal, destination, target, win rate target, render target. |
| D12 | Appearance, search, face. |
| D13 | Pick up and drop are for items only; otherwise read, go to, cancel. |
| D14 | Spawn is creation during play; presence is for placed monsters. `spawn_percent` stays. |
| D15 | Restart, replay (recorded runs only), refuse. |
| D16 | Share, percent, factor, scale (drawn size only). |
| D17 | Type is which one. `MonsterStatBlock`, `ItemDefinition` (it holds no stats). `TerrainType`, the list, keeps its name. |
| D18 | Pointer, touch, tap. |
| D19 | Select, pick, highlight. |
| D20 | Mark only something drawn; `CommentPrefix`, `RecordHit`, `StartLap`. |
| D21 | `Sighting` stays the bot's; the playtester's is `CreatureVisibility`. |
| D22 | `NoticeRange`, `AttackCancelRange`; settings `notice_range`, `attack_cancel_range`. |
| D23 | Text only for writing a person reads, or a file's unparsed contents. |
| D24 | Trace is a recording; `FireballTrace` is `MissileFlight`. |
| D25 | Order means only what is given to a creature: a sequence is `LevelList`, `DrawSequence`. The `EntityType` record is `EntityDefinition`, which frees `EntityType` for `EntityKind`. |

## Still open

- **`HeroOrders`** needs its new name.
- **Burst as an act:** `EnemyBehaviour.Burst`, `EventKind.Burst`, `SoundCue.FireballBurst`, `ImpactBurstTicks`. D9 covers the area, not the explosion or its flash.
- **Setting and log keys the decisions do not cover:** `fire_staff.splash`, `*.ball_splash`, `*.burst_radius`, `enemy_hp_factor`, `enemy_damage_factor`, `enemy_speed_factor`, `music_level`, `sound_level`, the sound `fireball_burst`, and `enemies=` in result lines.
- **`ScriptStep.TargetText`** is one value, which D23 rules out, but it is not always a name (`floor@x,z`).
