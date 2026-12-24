# Measurement baseline (24 Dec 2026)

PR 1 of [the plan](plan-gameshell-and-framepainter.md): step 0 of the [FramePainter review](report-2026-12-24-framepainter-perf.md). It compares the game **before** the two GameShell fixes (G1: render targets rebuilt every frame in small windows; G2: per-frame allocations) with the game **after** them, both with the same instrumentation.

| Side | Code |
|---|---|
| Old | `5ea96f2` plus the instrumentation commit cherry-picked (local commit `c8ad40a`, one conflict in `GameShell.cs`: keep only the `_profile` line) |
| New | `main` at `40d88de` plus the instrumentation |

## Verdict

- **Allocations fell by 74 to 89%,** and gen0 collections during `Draw` almost stopped. At full screen size this is G2's effect alone: G1 does nothing there (see "G1: small window" below).
- **Average frame time and Draw CPU time did not change** on the desktop (Draw CPU moved by 0.03 to 0.08 ms). The review's 0.3 ms noise line came from phone runs, so it is the wrong yardstick here: judge desktop changes by the per-part times and the counts.
- **The worst frame in run A got slightly worse,** consistently and unexplained (see below).
- The light pass takes 0.03 to 0.06 ms less CPU, in every run. It is real and too small to matter on the desktop.
- **The phone is not measured yet.** It is the machine that matters; see "Phone runs" below.

## Desktop results

Intel UHD Graphics 620, i7-8565U laptop. Real GPU, Release, back buffer 2340 x 1080, height 176, vsync on (so frame time sits at 16.7 ms whatever the CPU does). 60 s measured after 5 s warm-up. Three runs a side, old then new in every round; each figure is the mean of the three. No run was redone: the display was on and the window had focus throughout.

Runs: **A** worst case (stress room, 8 lights, 30 enemies). **B** fixed cost (stress room, 1 light, no enemies). **E** scripted walk, banshees dead after about 6 s (`sample-room.tmj`, 3 torches, 2 banshees at the start), driven by `--play-script`. **E is not normal play:** the script's first taps attack and kill both banshees. An offscreen replay of the same script has them dying at ticks 98 and 145 (3.3 and 4.8 s), before the 5 s warm-up ends, so every measured frame has no enemies. Map hashes: stress room `0aad7451906e936b`, sample room `25995eb7787533f5`.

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
- The HUD is 0.23 ms in run A (F2). Do not take E's 0.09 ms as the HUD's cost in normal play: it is too low for that; use A's figure. B (no enemies) also reads about 0.1 ms.
- The counts are the same on both sides, as they should be: G1 and G2 change nothing that is drawn.
- The review estimated 132 draw calls for the three scene passes of the stress room; 95 were measured for the whole frame. F3 has less to save there than the review assumed.

### Run A worst frame: a small, consistent change

The three runs of each side do not overlap:

| Run A, three runs | Old | New |
|---|---|---|
| Worst frame, ms | 18.2 to 19.5 | 20.6 to 21.4 |
| Worst tick (`tickWorst`), ms | 1.57 to 1.67 | 3.94 to 4.73 |
| Frames over 20 ms, per run | 0 | 1 |

The cause is not known. A possible one, not proven: the collections that remain on the new side now land in the simulation step, which `gc0` (it covers `Draw` only) does not count. Averages and percentiles to p95 are unchanged.

## G1: small window

G1 only acts when the window is shorter than the internal height (176), or narrower than 64 internal px: the old code then rebuilt its four render targets every frame. The runs above, and the S24 FE's screen, never do that, so **they measure nothing of G1.** A second set ran runs A and B in a 640 x 160 window on the same real GPU, same builds, 60 s after 5 s warm-up, three runs a side with the order swapped on alternate rounds. No run was redone and the window kept focus.

| Per frame, 640 x 160 | A old | A new | B old | B new |
|---|---|---|---|---|
| Bytes allocated | 9833 | 807 | 5896 | 752 |
| Gen0 collections in 60 s | 8 | 0 | 5.7 | 0 |
| Draw CPU, ms | 2.40 | 2.28 | 2.23 | 2.08 |
| Light pass, ms | 0.17 | 0.09 | 0.14 | 0.08 |
| Frame time avg / p95, ms | 16.68 / 17.27 | 16.68 / 17.22 | 16.68 / 17.03 | 16.68 / 16.99 |
| Worst frame, ms | 19.1 | 20.9 | 22.1 | 18.8 |
| Worst tick, ms | 2.1 | 4.2 | 2.3 | 0.8 |

- **G1 was worth 2624 bytes a frame in a small window.** The old side allocates exactly that much more here than at full size, in both runs; the new side allocates the same at both sizes.
- **G1's CPU time is not measured.** The Draw CPU timer starts after the targets are checked and rebuilt, so the rebuild is in neither Draw CPU nor any part, and vsync hides it from the frame time. The Draw CPU difference above is not G1.
- The run A worst frame and tick move the same way as at full size.

## Phone runs (not done)

The phone is available from 25 Dec. Both APKs are built (Release, assemblies embedded) and kept in `~/.local/share/dungeon-crawler1/perf-baseline/apk/` as `old.apk` and `pr1.apk`. From the repo root, with the phone awake, unlocked and connected, and `S` set to its serial (`adb devices`):

```bash
B=$HOME/.local/share/dungeon-crawler1/perf-baseline
STAY=$(adb -s $S shell settings get global stay_on_while_plugged_in | tr -d '\r')
for round in 1 2 3; do for side in old pr1; do
  adb -s $S install -r $B/apk/$side.apk
  KEEP_AWAKE=1 OUT=$B/phone/$side-$round tools/phone-stress.sh $S \
    one "176 8 30 1" one "176 1 0 1" one "176 8 30 32" one "176 8 30 40" one "352 8 30 1"   # A, B, C, C, D
  TIMING=1 OUT=$B/phone/$side-$round/E tools/phone-route.sh $S $side stresswarm=2 stressdur=18   # E
done; done
adb -s $S shell settings put global stay_on_while_plugged_in $STAY
grep -r STRESS_SUMMARY $B/phone
```

- The full summary lines, with the new keys, are in `raw/*.frames.txt` and `E/log.txt`; `stress.csv` keeps only its old columns. Battery temperature is in `stress.csv` and `E/temps.txt`.
- It takes well over an hour: 36 runs, each with a cool-down wait.
- `TIMING=1` leaves out the camera log and the on-screen fps, which add to Draw CPU, HUD time and sprite counts, and the screen recording, which skews timings. Run E therefore has no `rec.mp4`.
- **Phone run E is not normal play either:** its first taps attack too, and on the virtual phone both banshees were dead by the end.
- The route starts at the game's first `FRAMES` line, because an idle hero dies about 9 s in (offscreen replay: tick 261).
- `stresswarm=2 stressdur=18` is meant to end before the route does, which is about 23 s by adding up its holds. That length and these options have not been tried on the phone. If `E/log.txt` has no summary line, the warm-up plus measured seconds did not end before the route did: with no recording, the script reads the log and stops the game as soon as the route ends.

## What else was run

- Full client and core tests with coverage.
- `tools/verify/lookgame-artefacts.sh`: screenshots, debug passes, play script, jitter trace, tune and stress artefacts byte-identical between `main` and `main` plus the instrumentation.
- Virtual phone (AVD `S24`, headless): both APKs installed, launched and drew the stress room, the new one also the live map; each printed its summary line and logcat showed no crash. Its timings are meaningless (software GL) and are not reported.
- `tools/phone-route.sh` with `TIMING=1` on the virtual phone, new APK, function only: the hero was alive when the route started, the taps were accepted and he was still alive at the end.

## Not measured

- Anything on the phone, including runs C (light-pass GPU cost) and D (height 352), which the review runs on the phone only.
- GPU time of anything: MonoGame has no GPU timer, and vsync hides it on the desktop.
- Allocations outside `Draw` (the simulation step).
- Run E played by hand, or any run of normal play with enemies alive.
- G1's CPU time (see "G1: small window").

## How to repeat the desktop runs

Build both sides in Release, then `tools/perf-desktop.sh <outdir> 4 old=<old Game.Desktop.dll> pr1=<new Game.Desktop.dll>` (an even number of rounds, so each side goes first equally often). It opens a window, holds the heavy lock and the quiet marker, and takes about 28 minutes. For G1, put `WINDOW=640,160 CASES="A B"` in front. The raw results of this session are in `~/.local/share/dungeon-crawler1/perf-baseline/desktop/results.txt` and `desktop-g1/results.txt` on the laptop. The old side's code is the local branch `perf/baseline-old-side` (`c8ad40a`, not pushed).
