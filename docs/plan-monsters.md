# Plan: monsters, difficulty and themed levels

Started 27 Dec 2026. Kieron agreed the [bestiary](bestiary.md), its six recommendations and its build order that day. This page tracks the work; the designs and reasons stay in the bestiary.

**Next:** Kieron plays the three difficulties (P1), once the start screen (B5) is merged.

**Keep it current:** each PR that does a step updates its row here.

- **Status:** ☐ to do · ◐ PR open · ☑ merged · ▶ Kieron plays, and the steps that need it wait
- **Size:** S, M and L as in [bestiary section 7](bestiary.md#7-build-order). `~` marks a size first guessed in this plan.
- **Needs:** steps that must be merged (or played) first.

## Where Kieron plays

| Play | Question | Holds up |
|---|---|---|
| **P1**, after C | Is medium fair? Do easy and hard feel different? | D6, the first level's numbers |
| **P2**, after D6 | **Is lava fun when the hero walks round it by himself?** | D7 and E3: how many hazards to build |
| **P3**, in E | Does the Quaternius bat look right beside the hero? | E4, the Gloom Bat's art |
| **P4**, after E6 | Are many weak flyers fun, and smooth on the phone? | F |
| **P5**, after F7 | Which monster do I kill first? Is the boss fair? | G |
| **P6**, after G3 | Is putting the torch out a real choice? | What comes after |

## A. Balance config

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| A1. Balance numbers in a config file | ☑ | [#78](https://github.com/stickleprojects/dungeon-crawler1/pull/78) | – | ~M |

## B. Difficulty

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| B1. Varying, recorded seed for live play | ☑ | [#82](https://github.com/stickleprojects/dungeon-crawler1/pull/82) | – | S |
| B2. Allowed monster kinds for each level | ☑ | [#82](https://github.com/stickleprojects/dungeon-crawler1/pull/82) | – | ~S |
| B3. Easy, medium, hard | ☑ | [#82](https://github.com/stickleprojects/dungeon-crawler1/pull/82) | A1 | ~M |
| B4. Spawn chance | ☑ | [#82](https://github.com/stickleprojects/dungeon-crawler1/pull/82) | B1, B3 | ~S |
| B5. Start screen with the difficulty choice | ◐ | [#84](https://github.com/stickleprojects/dungeon-crawler1/pull/84) | B3 | ~M |

- **B1:** the live seed is always 7 today, so the same monsters would appear every time. Log the seed, so a run can be repeated. Screenshots, stress runs and the playtester keep a fixed seed.
- **B2:** a map property. A placed monster that is not on the list is a load error that names it. A map without the property allows whatever it places.
- **B3:** modifiers on top of the config file; medium is the balanced baseline. Chosen without a rebuild (a launch option on the desktop), and recorded with each result.
- **B4:** each placed monster appears at 60% on easy, 80% on medium and 100% on hard. A map's only monster of a kind always appears.
- **B5:** how the difficulty is picked on the phone (Kieron, 27 Dec). The game has no start screen today.

## C. Balance changes

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| C1. Fireball range 9 to about 7 units | ☑ | [#83](https://github.com/stickleprojects/dungeon-crawler1/pull/83) | A1 | ~S |
| C2. Shorter Hollow Warden wind-up (18 ticks today) | ☑ | [#83](https://github.com/stickleprojects/dungeon-crawler1/pull/83) | A1 | ~S |
| C3. Cinder Shade: faster shots | ☑ | [#83](https://github.com/stickleprojects/dungeon-crawler1/pull/83) | A1 | ~S |
| C4. Corpses fade | ☑ | [#83](https://github.com/stickleprojects/dungeon-crawler1/pull/83) | – | ~S |
| **P1. Kieron plays all three difficulties** | ▶ | – | B4, B5, C1 to C4 | – |

- **C3:** faster shots first (Kieron, 27 Dec). Leading its aim is new behaviour; think about it again after P1.

## D. Batch 1: Cinder Halls

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| D1. Look slots by level; load only its kinds | ◐ | [#87](https://github.com/stickleprojects/dungeon-crawler1/pull/87) | B2 | M |
| D2. Terrain and elements, and lava that glows | ◐ | [#90](https://github.com/stickleprojects/dungeon-crawler1/pull/90) | – | M to L |
| D3. Ember Wisp | ◐ | [#94](https://github.com/stickleprojects/dungeon-crawler1/pull/94) | D1, D2 | S to M |
| D4. Slag Crawler | ◐ | [#96](https://github.com/stickleprojects/dungeon-crawler1/pull/96) | D1, D2 | M |
| D5. Chests heal | ◐ | [#92](https://github.com/stickleprojects/dungeon-crawler1/pull/92) | A1 | ~S |
| D6. Cinder Halls map | ◐ | [#125](https://github.com/stickleprojects/dungeon-crawler1/pull/125) | D3 to D5, P1 | S |
| **P2. Kieron plays: is lava fun?** | ▶ | – | D6 | – |
| D7. Lava jets, the first hazard that hurts | ☐ | – | P2 | ~S to M |

- **D2:** the hero cannot enter lava but can shoot across it. Each creature has an element, and a table in `balance.cfg` says how much each terrain (fire, chasm, water, mud) hinders each element, from 0 to 1 (Kieron, 27 Dec; [the table](bestiary.md#terrain-and-elements)). Lava is a look of fire terrain. Check the glow on Android.
- **D3:** its burst also hurts other monsters.
- **D5:** the amount healed goes in the config file.
- **D6:** `data/levels/cinder-halls.tmj`: six halls, Cinder Shades across the lava. Built before P1 was played.
- **P2, how to play it:** `dotnet run --project src/Game.Desktop -- --map cinder-halls.tmj` (add `--difficulty easy|medium|hard`, or pick on the start screen). On Android: the `map` intent extra, `--es map cinder-halls.tmj`. It is not the live map.
- **D7:** still lava hurts nobody, so the damage rule starts here: jets hurt the hero and monsters, except the kinds that belong there. The bestiary's batch 1 table left jets out; this plan puts them after P2.

## E. Batch 2: the Roost

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| E1. Crop the sprite sheets | ☐ | – | – | M |
| E2. Try one Quaternius bat at game size | ☐ | – | – | ~S |
| **P3. Kieron judges the bat** | ▶ | – | E2 | – |
| E3. Pits | ☐ | – | D2, P2 | S |
| E4. Gloom Bat | ☐ | – | D1, P3 | M |
| E5. Harpy | ☐ | – | D1, E3 | M |
| E6. Roost map; phone test with mixed kinds | ☐ | – | E1, E3 to E5 | ~S |
| **P4. Kieron plays the Roost** | ▶ | – | E6 | – |

- **E2:** check the pack's licence file and commit it beside the model.
- **E6:** 28 monsters on hard; the phone is measured at 30, banshees only.

## F. Batch 3: the Barrow

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| F1. Add KayKit skeletons (CC0) | ☐ | – | – | ~S |
| F2. 8 look slots; check on Android | ☐ | – | D1 | ~S |
| F3. Bone Soldier | ☐ | – | D1, F1, P4 | M |
| F4. Bone Archer | ☐ | – | D1, F1, P4 | S to M |
| F5. Bone Caller | ☐ | – | F3 | M |
| F6. Boss health bar and an end to the fight | ☐ | – | – | ~M |
| F7. Barrow King and the Barrow map | ☐ | – | E1, F2 to F6 | L |
| **P5. Kieron plays the Barrow** | ▶ | – | F7 | – |

- **F1:** agreed for now, so it need not wait for its batch.
- **F5:** what it raises must be on the level's allowed list.

## G. Batch 4: the torch

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| G1. Gargoyle | ☐ | – | D1, P5 | M |
| G2. Gloam Stalker | ☐ | – | D1, P5 | M |
| G3. Unlit Vault map | ☐ | – | G1, G2 | ~S |
| **P6. Kieron plays the Vault** | ▶ | – | G3 | – |

G1 and G2 are built together.

## Any time

| Step | Status | PR | Needs | Size |
|---|---|---|---|---|
| Cellar Rat | ☐ | – | D1 | S |
| Cave Troll | ☐ | – | D1 | S |
| Echo Knight | ☐ | – | D1 | M |
| Record where the banshee model came from, and its licence | ☐ | – | – | ~S |

## Later, no order yet

- **The Mire** and its monsters (Ooze, Acid Slug, Web Spinner, Drowned Clutcher, Spore Cap): needs water, mud and patches on the floor.
- **The Labyrinth** and its monsters (Grave Worm, Goblin Sapper, and the Cave Troll above): needs dirt, barrels and pillars. The Sapper's bombs also hurt other monsters.
- **Goblin Thief:** waits for loot.
- **In the bestiary but in no batch:** the Old Cellars map; Ash Hound, Candle Moth, Wick Snuffer, Grave Shieldbearer, Rime Wight; the bosses other than the Barrow King.

## Experiments, not scheduled

- **Generated monster variants:** after A1 and more hand-made families. [Bestiary section 6](bestiary.md#6-generated-monsters).
- **Theme packs,** each with an optional DLL of monster behaviours: saved for the future; see "Theme packs" in [ROADMAP.md](../ROADMAP.md).
