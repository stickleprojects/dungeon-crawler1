# Plan: music and sound effects

27 Dec 2026, asked for by Kieron. A plan: of it, steps 1 and 5 are built, and from step 2 the potion gulps ([build order](#7-build-order)). Every number is a first proposal. "Checked" means read in the source or measured today; the rest is marked as an estimate or judgement.

**In short**

- The music follows the danger in **four grades**: calm, hunted, fight, desperate.
- A track is a **small text score**, not an audio file. Our own small sequencer turns it into looping layers when the level loads, and danger fades the layers in and out.
- Effects come first: the game already reports most of the moments that need one.
- **First step for you:** listen to the three sample clips ([section 7](#7-build-order)). They decide the style before any code.

**Contents:** [Today](#1-what-exists-today) · [Music](#2-when-each-music-plays) · [Danger](#3-how-danger-is-worked-out) · [Effects](#4-sound-effects) · [Playing it](#5-how-to-play-it) · [Making it](#6-how-to-make-it) · [Build order](#7-build-order) · [Settings, data, tests](#8-settings-data-and-tests) · [Decisions](#9-decisions-for-kieron)

## 1. What exists today

| Part | State |
|---|---|
| Any sound | Step 1 effects (27 Dec); no music |
| Events to hang effects on | Yes: 10 kinds of `WorldEvent` |
| Main menu | None: the game opens in the level |
| Loading screen | None: nothing is drawn until the level is ready |
| Level themes | A design ([bestiary](bestiary.md#5-themed-levels)); no map names its theme |
| Boss, end of a fight | Not built |
| Hero death | Yes, then a restart |
| Saved settings | Sound volume and mute (27 Dec) |

So menu, loading, boss and victory music wait for those features. Effects, level music and danger can start now.

## 2. When each music plays

| State | Music | Can be built |
|---|---|---|
| Menu | The game's main tune, slow | With the menu |
| Loading | A short, quiet loop | With a loading screen |
| Level | The theme's calm layer | Now |
| Danger | Up to three more layers on top | Now |
| Boss | A track of its own | With the first boss |
| Hero dies | Music fades in 1 s, one low bell | Now |
| Victory | A short phrase, then calm | With "room cleared" |

One rule picks the state, highest first: dead, victory, boss, danger, calm.

**A sound for each theme** (the Old Cellars and Cinder Halls clips exist; the rest are ideas):

| Theme | Sound |
|---|---|
| Old Cellars | Plucked string, low drone, D minor |
| The Barrow | Slow choir, bone-dry clicks |
| The Roost | High, thin, restless; wind |
| Cinder Halls | Anvil, deep drone, E Phrygian |
| The Mire | Slurred bass, drips, no clear beat |
| The Labyrinth | A phrase that keeps turning back |
| The Unlit Vault | Almost nothing: one bell, long gaps |

## 3. How danger is worked out

**The idea: how many seconds would the hero last if he stood still?**

1. Take each monster that is **awake** and alive.
2. Its threat is its average damage a second, from the numbers it already has (damage and attack cooldown).
3. Scale by distance: full within 4 units, falling to nothing at 10.
4. Hero's health ÷ total threat = seconds left.

| Grade | When | You hear |
|---|---|---|
| Calm | Nothing awake within 10 units | Drone, plucks |
| Hunted | More than 15 s left | + pulse |
| Fight | 5 to 15 s left, or a blow by or on the hero in the last 3 s | + strings, drums |
| Desperate | Under 5 s left | + fast drums, clashing notes |

Worked out from today's numbers, all close to him:

| Situation | Seconds left | Grade |
|---|---|---|
| 1 banshee, full health | 13 | Fight |
| 1 Hollow Warden, full health | 9 | Fight |
| 3 banshees, full health | 4.4 | Desperate |
| 1 banshee, hero on 10 HP | 4.4 | Desperate |

A new monster, a boss or a difficulty setting needs no music rule: its damage numbers are enough.

**So that it does not flicker:**

- **Up** after 10 ticks (0.3 s) in the higher grade.
- **Down** one grade at a time, after 4 s, and only once the time left is a quarter past the limit (6.3 s to leave Desperate).
- Layers fade in over 0.6 s and out over 2 s.
- It counts ticks, not real time, so a replay gives the same grades.

**It must not spoil a surprise.** A Gnashing Coffer that still passes for a chest never counts, nor does a sleeping monster.

## 4. Sound effects

| Moment | Event today | Sound |
|---|---|---|
| Hero swings | `MeleeSwing` | Swish |
| Monster is hurt | `EntityDamaged` | Thud, by monster |
| Hero is hurt | `EntityDamaged` (hero) | Heavier thud, armour ring |
| Monster dies | `EntityDied` | One for each monster |
| Hero dies | `EntityDied` (hero) | Low bell |
| Fireball thrown | `FireballLaunched` | Whoosh; the Shade's is darker |
| Fireball bursts | `FireballLanded` | Boom |
| Fireball meets a wall | `FireballHitWall` | Short crack |
| Banshee strikes | `EnemyAttack` | Shriek |
| **Warning before a blow** | `EnemyWindUp` | **Rising scrape: the most useful one** |
| Coffer wakes | `EnemyWoke` | Creak, teeth |
| Chest opens | `ChestOpened` | Creak, chime |
| Potion drunk | `PickupTaken` | Three gulps (built) |

**No event today:**

- A Warden's or Coffer's blow that **misses** (one small new event in Core).
- Torch lit or put away, weapon changed, a tap refused: the client can see these itself.
- Coffer hops, footsteps: from the drawn movement. Footsteps last, if at all; with tap-to-move they may only annoy.
- Lava, jets, pits: add the sound with the feature.

**Rules for all of them:** left or right by place on screen, quieter with distance, small random changes of pitch (never from the fight's random numbers, or replays would break), and at most 3 of the same sound in a tick (one fireball can hurt six).

## 5. How to play it

We use MonoGame 3.8.6.1, which plays through OpenAL on both desktop and Android. Four ways:

| | A. Long files | B. Recorded layers | C. Tracker library | D. Our sequencer |
|---|---|---|---|---|
| Danger grades | Poor | Good | Good | Good |
| Download, 7 themes | about 13 MB | about 24 MB | small | **a few kB** |
| Memory, one theme | small | 13.5 MB | small | 13.5 MB |
| Work while playing | small | very small | steady | very small |
| New package | none | none | needed | **none** |
| Can change a note in a PR | no | no | awkward | **yes** |

Sizes are worked out, not measured. A: one 2-minute stereo track a theme at 128 kbps. B: four 38 s layers, 22 kHz stereo, ADPCM. Memory for B and D: the same layers uncompressed; double it at 44 kHz. For scale, the APK is 14.6 MB and the sprites take 87 MiB of memory.

**A. Long mp3 or ogg (`Song`).** Checked in the source:
- Android has **one** player for all songs, so two cannot be crossfaded. That rules out danger music.
- The build converts to a different format for each system (ogg on desktop, AAC on Android).

**B. Recorded layers.** Plays as well as D, but the download grows with every theme.

**C. A tracker library.** Trackers (MOD, XM, IT) are your "sequencer" idea in its classic form. Checked on NuGet today:

| Package | Licence | Problem |
|---|---|---|
| LibOpenMPT.NET 0.8.10 | MPL-2.0 (libopenmpt itself: BSD) | Native library for Windows only; we would build Linux and Android |
| LibXmp.Managed 4.7.4.1 | MIT | All .NET, so it should run on both; but six weeks old, under 300 downloads |
| MeltySynth 2.4.1 (MIDI) | MIT | Last release May 2023; also needs an instrument file, with its own licence |

They also need samples from somewhere, and their files cannot be read in a PR.

**D. Our own small sequencer: recommended.** A score is text; one line is one instrument:

```
tempo 100
stem fight
string 0.5 | D3 D3 F3 D3 A3 D3 G#3 A3
kick   1   | D1 .  D1 .
```

It renders each layer **once**, at load, to a loop. MonoGame then plays the loops as ordinary looping sounds, and danger only moves their volumes.

- **Why not stream it live** (`DynamicSoundEffectInstance`)? MonoGame feeds that from the game's main loop (checked), so a slow frame or a level load can leave a gap in the music. A loop already handed over keeps playing by itself. Live streaming only earns its place if the music must change notes, not layers.
- **Do the layers stay together?** Tried today with the real MonoGame desktop audio, recorded to a file: two loops started together were in step in 20 of 20 tries, with no gap at the loop point. A slip of up to one 20 ms sound block is still possible in theory. Not tried on Android.
- **Our dependency rule** says not to write what a maintained package does. None of the packages above both runs on Android as it is and has a track record. The prototype's sequencer, instruments and echo are about 100 dense lines. If you prefer a package, LibXmp.Managed is the one to try.

**Cost of rendering a theme** (four layers of 38 s, laptop, one core, prototype):

| Quality | Time |
|---|---|
| 44 kHz | 2.7 s |
| 22 kHz | 1.1 s |

**The phone will be slower, and is not measured.** So render in the background and fade the music in when ready. If that takes too long, render at build time instead and ship the layers (option B): the scores and everything else stay the same.

**Android, checked in MonoGame's source**
- 32 sounds at once (256 on desktop). Music takes 4; keep effects to 16.
- It asks for the phone's low-delay sound path. The real delay is not measured.
- The OpenAL library is already in our APK, so sound adds no native code.
- It pauses sound when the app goes to the background. On desktop we must do that ourselves.
- It never asks Android for "audio focus", so we would play over a podcast. **Proposal:** if other music is already playing, keep ours silent and play only effects; ask for focus otherwise.

## 6. How to make it

The repo is public, so everything in it must be ours to give away.

| Source | Public repo? | Verdict |
|---|---|---|
| **Our synth, with scores an agent writes** | Yes: no outside material | **Use for music and first effects** |
| CC0 packs, such as [Kenney RPG Audio](https://kenney.nl/assets/rpg-audio) (50 files) | Yes, with the licence file | Good for effects that sound too synthetic: doors, cloth, metal |
| Suno | No | Free tier: personal use only. Paid: rights assigned, but it [does not promise any copyright](https://suno.com/terms). Two big labels were still suing it at last report (Nov 2025) |
| MusicGen | No | Model licence is [non-commercial](https://huggingface.co/facebook/musicgen-small) |
| ACE-Step 1.5 | Perhaps | [MIT, and says commercial use is fine](https://huggingface.co/ACE-Step/Ace-Step1.5); its claims about training data are its own. Gives finished audio, not editable notes |

- **Be aware:** the US Copyright Office says [prompts alone do not make you the author](https://www.copyright.gov/newsnet/2025/1060.html). That may apply to scores an agent writes too: we could use them freely, but perhaps not stop others copying them. This is my reading, not legal advice.
- **An honest limit:** synth music from an agent will sound like a good retro game, not an orchestra. And the agent cannot hear: it checks levels and pitch by measurement, so **your ears are the only real test**.

## 7. Build order

Sizes as in [bestiary section 7](bestiary.md#7-build-order): S 15 to 20 min, M 20 to 60 min of agent time, plus checks and approval. All are guesses.

| Step | Size |
|---|---|
| **▶ L0. You listen to the three clips (now)** | – |
| 1. **Built, 27 Dec.** Three effects in live play: swing and hit, fireball, the Warden's warning. Mute key; volume and mute on an options screen | M |
| 2. The other effects; the "missed blow" event | S to M |
| **▶ L1. You play on the phone: do the warnings help? Is anything annoying?** | – |
| 3. Sequencer, and the calm layer of one level. Measure rendering on the phone | M |
| 4. Danger grades and layers | M |
| **▶ L2. You play: does the danger music rise and fall at the right moments?** | – |
| 5. Volume settings, saved (**built with step 1**; the music step only has to read `MusicGain`) | S to M |
| 6. Cinder Halls music, with its map | S |
| 7. Menu, loading, boss and victory music, each with its feature | S each |

**L0, the clips.** Made today by a throwaway prototype of option D; they are on the laptop, not in the repo:

1. **Old Cellars** (72 s): calm, hunted at 0:14, fight at 0:24, desperate at 0:43, fight at 0:53, then down to calm at 1:02.
2. **Cinder Halls** (51 s): calm, fight at 0:23, calm at 0:46.
3. **Effects** (17 s): swing and hit, banshee dies, fireball thrown, burst, Warden's warning, its blow, Coffer wakes, chest, hero dies.

Listen on the **phone's own speaker** too: the first version had over half its energy below 80 Hz, which a phone speaker hardly plays, so it was remixed.

## 8. Settings, data and tests

**Settings**
- Music volume, effects volume, and one mute button in the HUD, away from the weapons. Start with sound on and music lower than effects.
- Remembered between runs. This would be the game's first saved setting.
- **Silent always:** screenshots, stress, tune, trace and playtester runs. Also silent, with one log line, when a machine has no sound device.

**Data, so a theme pack can carry its audio**

```
data/audio/effects.cfg       event and monster -> sound file
data/audio/effects/*.wav     and their licence file
data/audio/cellars.score     the music of one theme
data/audio/danger.cfg        limits, distances, fade times
```

- A map names its music in a map property. An unknown name stops the load and says which name is wrong.
- A pack ([#79](https://github.com/stickleprojects/dungeon-crawler1/pull/79)) brings its own files of the same kinds. The instruments stay in the game, as the shaders do.
- Plain files read at run time, like the maps. Not through the content build: `ShaderCheck` takes a top-level `.xnb` for a shader.

**Code**
- Core stays silent and pure. It gains only the "missed blow" event.
- In `Game.Client/Audio`, four small classes with no MonoGame in them: how much danger, which music, which effect, and score to samples.
- One thin class plays through MonoGame, behind a small interface. A silent one stands in for it elsewhere.

**Tests, with no sound device**
- Danger: each grade, both sides of each limit, no flicker, the disguised Coffer ignored.
- Every event kind has a sound or is listed as silent, so a new event cannot be forgotten.
- Score: a bad note or instrument names the wrong value; the loop has the right length; the same score gives the same samples on one machine.
- Playback: OpenAL can record to a file instead of a speaker (used today), so one test can check that layers are in step.

## 9. Decisions for Kieron

**Answered, 27 Dec 2026:** the recommendations are approved: our own sequencer (2), CC0 packs for effects only and no AI music (3), music may warn of a monster behind a wall (4). The options screen with separate volume and mute for music and sound is added to step 1.

1. **Is the style of the clips right?** If not, say which game or film is closer. I recommend judging mood and danger steps now, and polish later.
2. **Our own sequencer (D)?** I recommend yes: tiny download, no new package, and you can ask for "slower" or "darker" as a text change.
3. **Outside sound?** I recommend CC0 packs for effects where ours sound thin, and no AI music services.
4. **May the music warn of a monster he cannot see?** With the rule above it reacts to one that is awake behind a wall. I recommend yes: it is on its way to him. Sleeping and disguised ones stay secret.

## What was not checked

- Nobody has listened to the clips yet; only their levels were measured.
- Nothing was run on a phone or emulator: rendering time, delay, loudness and layers in step are open there.
- No sound pack was downloaded, and no tracker package was tried.
- Danger grades were worked out on paper, not played.
