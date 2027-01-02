# 184: results

Measured 3 Jan 2027 on the shared laptop. Before is `origin/main` at `6dd5c7a`; after is this change. All builds are Release.
Runs alternate before and after, so that drift in load falls on both.

## Nothing changed (AC5)

- The pinned state and event hashes of `PinnedRunTests` are unchanged.
- A fingerprint of every tick's state hash and events is identical for 1083 runs: every map in `data/levels`, three difficulties,
  every bot, seeds 1 to 8, and the stress room at each difficulty for 3000 ticks.
- The balance check of level 1 (seeds 1 to 100, every bot and difficulty, with diagnostics) writes the same two reports but for the
  time it took.

## Tick time (AC6)

The stress run `--stress 8:30`: `stress-room.tmj` (30 by 30, 147 wall tiles, one chest, mapHash `0aad7451906e936b`), 8 lights,
30 enemies, balanceHash `cb4656da7f98c54a`, medium, seed 11, 5 s warm-up and 60 s measured. Its enemies are all banshees, so it
times the melee behaviour only. Figures are the game's `tickAvg` and `tickWorst`, milliseconds of ticking per drawn frame.

| Where | Runs each | tickAvg before | tickAvg after | tickWorst before (median) | tickWorst after (median) |
|---|---|---|---|---|---|
| Desktop, Xvfb, 1280x720 | 5 | 0.11 (all runs) | 0.12 (all runs) | 1.71 | 1.77 |
| Virtual phone (`S24`, headless, software GL) | 4 | 5.93 (median; 5.67 to 6.34) | 6.28 (median; 5.87 to 6.48) | 16.4 | 24.3 |

- **Desktop:** the average is 0.01 ms higher in every run. That is about 10% of a very small number; the tick is 33 ms.
- **Virtual phone:** the after figures are a little higher but the ranges overlap. It draws under one frame a second and runs many
  ticks in each, so its figures compare the two builds and say nothing about a real phone.
- **Every behaviour, as a check:** 30 games of level 1 for each of two bots at each difficulty, one at a time, took 23.1 s before
  and 23.2 s after (median of 5; 22.3 to 23.3 and 22.6 to 23.4).

## Guidance (AC7)

![the diff of the coding guidance](guidance-diff.png)
