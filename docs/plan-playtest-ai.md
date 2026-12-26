# Plan: an AI that playtests the game

25 Dec 2026. **Agreed; steps 1 to 5 are built** (`tools/Playtest`; how to run it is in `README.md`). Of the detector table, "clipped at its frame edge" is not built yet. "Missing drawing" is covered by the "state is visible" gate, for living enemies and once a turn.

## Aim

An AI plays the game as a person would: it looks at the screen, clicks where things appear to be, and gets attacked. Afterwards the run is played back and checked, frame by frame, for shader faults, animation faults and jerky motion. Time may stand still while the AI thinks.

## The one rule

**The player sees only the screen. The referee sees only the facts.**

- The **player** (the AI) gets a picture and answers with a click, a key or "wait". It is never told where a ghost is. If it cannot see a ghost, it cannot attack it, and that is a finding.
- The **referee** (plain code) reads the game state. It never helps the player. It compares what happened with what was clicked and drawn: a click on a visible ghost that did nothing, a ghost that is alive but not on screen, a screen that stopped changing.

## Parts

```
            picture                      click / key / wait N ticks
  game ───────────────▶  player (AI)  ───────────────────────────▶  game
   │
   ├─▶ referee (every turn): gates and facts
   └─▶ run log: map, seed, settings, every input with its tick
                         │
                         └─▶ playback ─▶ every frame ─▶ detectors ─▶ flagged clips ─▶ reviewer (AI) ─▶ report
```

### 1. The play session

A desktop program that holds the game still, hands out a picture, takes one input, advances the ticks and repeats. It talks in lines of JSON on standard input and output, so any AI or script can drive it.

- Input goes through the **real pointer path** (the one `--play-script` already uses), in screen pixels. Broken buttons and wrong hit areas are then found.
- An input takes effect a few ticks after the picture it answers (default 8, about a quarter of a second), so enemies can strike first, as with a real player.
- "Wait" ends early when something happens (the hero is hit, an enemy dies), so the AI is not asked 30 times a second.

### 2. The player

Two, behind the same protocol:

- **A scripted player** that finds ghosts in the picture by simple rules. It is free and repeatable, and it is for building and testing everything else.
- **The AI player**, a vision model. It gets the current picture and a short memory of what it did, not the whole history.

### 3. Referee gates

Checked every turn; a failed gate stops the run and reports why, so a broken game is not driven for 20 minutes.

| Gate | Fails when |
|---|---|
| Screen alive | the picture is black or one colour, or does not change over many ticks while the game state does |
| State is visible | a living enemy that should be on screen changes no pixels (draw the frame with and without it and compare) |
| Clicks land | a click on something visible has no effect, several times running |
| Progress | no damage, kill, chest or new ground for a set time |
| Budget | the turn, time or cost limit is reached |

### 4. Playback

The run log is replayed with the same build, map, seed and settings. `Game.Core` is deterministic, so the same inputs give the same game; the state hash is compared at intervals and the first differing tick is reported.

The playback draws **60 frames per game second**, two per tick, so faults in the smoothing between ticks show too. It runs at its own pace, not in real time.

### 5. Detectors, then the reviewer

Code looks at every frame. The AI looks only at what the code flags, plus a few samples, as strips of frames side by side (built as rows of three, so the frames are not shrunk when sent).

| Fault | How code spots it |
|---|---|
| Shader faults | black, blown-out or one-colour areas; light that pops on or off between frames; flicker with nothing moving |
| Jumps and stutter in motion | a sprite or the camera moving further in one frame than its speed allows, or stopping and starting |
| Animation faults | an animation cut off early, restarted, or shown without its cause; frames skipped or stuck; a sprite clipped at its frame edge |
| Missing drawing | something in the state that drew no pixels |

The reviewer AI gets each clip with what was meant to happen ("the knight casts a fireball; the sword is not swung"). Without that, a wrong but smooth animation looks fine.

## Proof that it works

Each detector and gate must first catch a fault planted on purpose: a black shader, an invisible ghost, a skipped animation frame, a jittering camera, the old sword swing during a cast. One that does not catch its fault is not trusted.

## Steps, one PR each

1. **Play session and run log**, with the gates for a live screen and clicks landing. Done when a script can play a fight and the replay matches by state hash.
2. **Playback to frames and the detectors**, with the planted faults. Useful on its own with the scripted player.
3. **Referee "state is visible"** and the report.
4. **The AI player.**
5. **The AI reviewer.**
6. Later: replay the same log on the phone, timing only.

Code goes in a new desktop-only tool project under `tools/`; the game itself gains only what the session needs to be held, stepped and pictured.

## What it will not catch

- **Faults that only the phone's GPU has.** Playback is drawn on the laptop, and in a hidden display by a software renderer. Step 6 would need pictures from the phone to close this.
- **Slow frames.** Playback has no timing. Real-time speed stays a separate measurement.
- **Whether it is fun**, or comfortable under a thumb.

## Cost

A picture of the game at its present size is about 1,000 input tokens (an estimate from 1024 x 704 pixels). Two minutes of game with a look every half second of game time is about 240 looks, so roughly a quarter of a million tokens for the pictures alone, if old pictures are dropped. Smaller or less frequent pictures cut this. Measure it in step 4 before long runs.

Measured 26 Dec 2026 (sample room, haiku, one 40-turn run): about 2,240 tokens in a look (the picture, the rules and the memory), 300 out, $0.024 at list price for the run. The 240 looks above would be about half a million tokens in and $0.14.

Review measured 26 Dec 2026 (sonnet, 3 strips): about 2,500 tokens in, 700 out, $0.017 a strip.

## Decided (Kieron, 25 Dec 2026)

- A cheaper model plays; a stronger one reviews.
- It runs through Claude Code, not a separately billed API key.
- Run logs and flagged clips are kept, outside git, so they can be analysed later and bugs raised from them. Each run gets its own folder, by default under `~/.local/share/dungeon-crawler1/playtests/` (changeable), holding the run log, the build's commit, the report and the flagged clips.
- Step 1 is to be built now.
