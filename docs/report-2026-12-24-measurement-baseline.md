# Measurement baseline (24 Dec 2026)

PR 1 of [the plan](plan-gameshell-and-framepainter.md): step 0 of the [FramePainter review](report-2026-12-24-framepainter-perf.md). It compares the game **before** the two GameShell fixes (G1: render targets rebuilt every frame in small windows; G2: per-frame allocations) with the game **after** them, both with the same instrumentation.

| Side | Code |
|---|---|
| Old | `5ea96f2` plus the instrumentation commit cherry-picked (local commit `c8ad40a`, one conflict in `GameShell.cs`: keep only the `_profile` line) |
| New | `main` at `40d88de` plus the instrumentation |

## Verdict

- **Allocations fell by 74 to 89%,** and gen0 collections during `Draw` almost stopped.
- **Frame time and Draw CPU time did not change** on the desktop. The change in Draw CPU (0.03 to 0.08 ms) is well under the review's 0.3 ms noise line.
- The light pass takes 0.03 to 0.06 ms less CPU, in every run. It is real and too small to matter on the desktop.
- **The phone is not measured yet.** It is the machine that matters; see "Phone runs" below.

## Desktop results

Intel UHD Graphics 620, i7-8565U laptop. Real GPU, Release, back buffer 2340 x 1080, height 176, vsync on (so frame time sits at 16.7 ms whatever the CPU does). 60 s measured after 5 s warm-up. Three runs a side, alternating old and new; each figure is the mean of the three. No run was redone: the display was on and the window had focus throughout.

Runs: **A** worst case (stress room, 8 lights, 30 enemies). **B** fixed cost (stress room, 1 light, no enemies). **E** normal play (`sample-room.tmj`, 3 torches, 2 banshees), driven by a `--play-script` walk rather than by hand. Map hashes: stress room `0aad7451906e936b`, sample room `25995eb7787533f5`.

| Per frame | A old | A new | B old | B new | E old | E new |
|---|---|---|---|---|---|---|
| Frame time avg / p95, ms | 16.68 / 16.96 | 16.67 / 16.96 | 16.68 / 16.88 | 16.68 / 16.88 | 16.67 / 16.90 | 16.68 / 16.91 |
| Worst frame, ms | 18.8 | 21.0 | 18.6 | 19.0 | 23.3 | 21.5 |
| **Draw CPU, ms** | **2.34** | **2.26** | **1.85** | **1.82** | **1.45** | **1.39** |
| Scene build, ms | 0.30 | 0.30 | 0.22 | 0.22 | 0.12 | 0.11 |
| Colour pass, ms | 0.55 | 0.56 | 0.51 | 0.51 | 0.40 | 0.39 |
| Normal pass, ms | 0.46 | 0.46 | 0.40 | 0.40 | 0.30 | 0.29 |
| Height pass, ms | 0.47 | 0.46 | 0.40 | 0.40 | 0.28 | 0.28 |
| Light pass, ms | 0.18 | 0.12 | 0.11 | 0.08 | 0.11 | 0.08 |
| Glows, ms | 0.02 | 0.01 | 0.01 | 0.01 | 0.04 | 0.04 |
| Present, ms | 0.11 | 0.10 | 0.08 | 0.08 | 0.08 | 0.08 |
| HUD, ms | 0.24 | 0.23 | 0.10 | 0.09 | 0.10 | 0.09 |
| **Bytes allocated** | **7209** | **807** | **3272** | **752** | **3408** | **888** |
| Gen0 collections in 60 s | 8.7 | 0 | 3 | 0 | 3 | 0.7 |
| Draw calls / sprites | 95 / 2421 | 95 / 2421 | 80 / 2099 | 80 / 2099 | 80 / 815 | 80 / 815 |
| Texture changes / target switches / clears | 110 / 5 / 10 | 110 / 5 / 10 | 95 / 5 / 10 | 95 / 5 / 10 | 95 / 5 / 10 | 95 / 5 / 10 |

What it says about the next items:

- **The three scene passes are most of Draw:** about 1.45 of 2.26 ms in run A. F3 and F4 aim at these.
- The HUD is 0.23 ms in run A and about 0.1 ms otherwise (F2).
- The counts are the same on both sides, as they should be: G1 and G2 change nothing that is drawn, and G1 only acts in small windows, which these runs do not use.
- The worst frame varies by several ms from run to run; do not read the A difference as a change.

## Phone runs (not done)

The phone is available from 25 Dec. Both APKs are built (Release, assemblies embedded) and kept in `~/.local/share/dungeon-crawler1/perf-baseline/apk/` as `old.apk` and `pr1.apk`. From the repo root, with the phone awake, unlocked and connected, and `S` set to its serial (`adb devices`):

```bash
B=$HOME/.local/share/dungeon-crawler1/perf-baseline
STAY=$(adb -s $S shell settings get global stay_on_while_plugged_in | tr -d '\r')
for round in 1 2 3; do for side in old pr1; do
  adb -s $S install -r $B/apk/$side.apk
  KEEP_AWAKE=1 OUT=$B/phone/$side-$round tools/phone-stress.sh $S \
    one "176 8 30 1" one "176 1 0 1" one "176 8 30 32" one "176 8 30 40" one "352 8 30 1"   # A, B, C, C, D
  OUT=$B/phone/$side-$round/E tools/phone-route.sh $S $side stresswarm=10 stressdur=25       # E
done; done
adb -s $S shell settings put global stay_on_while_plugged_in $STAY
grep -r STRESS_SUMMARY $B/phone
```

- The full summary lines, with the new keys, are in `raw/*.frames.txt` and `E/log.txt`; `stress.csv` keeps only its old columns. Battery temperature is in `stress.csv` and `E/temps.txt`.
- It takes well over an hour: 36 runs, each with a cool-down wait.
- Run E records the screen while it runs, as `phone-route.sh` always has.
- The E timing options have not been tried on the phone. If `E/log.txt` has no summary line, the route ended before the warm-up plus measured seconds.

## What else was run

- Full client and core tests with coverage.
- `tools/verify/lookgame-artefacts.sh`: screenshots, debug passes, play script, jitter trace, tune and stress artefacts byte-identical between `main` and `main` plus the instrumentation.
- Virtual phone (AVD `S24`, headless): both APKs installed, launched and drew the stress room, the new one also the live map; each printed its summary line and logcat showed no crash. Its timings are meaningless (software GL) and are not reported.

## Not measured

- Anything on the phone, including runs C (light-pass GPU cost) and D (height 352), which the review runs on the phone only.
- GPU time of anything: MonoGame has no GPU timer, and vsync hides it on the desktop.
- Allocations outside `Draw` (the simulation step).
- Run E played by hand.

## How to repeat the desktop runs

Build both sides in Release, then `tools/perf-desktop.sh <outdir> 3 old=<old Game.Desktop.dll> pr1=<new Game.Desktop.dll>`. It opens a window, holds the heavy lock and the quiet marker, and takes about 21 minutes. The raw results of this session are in `~/.local/share/dungeon-crawler1/perf-baseline/desktop/results.txt` on the laptop.
