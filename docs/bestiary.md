# Bestiary: monsters, room hazards and themed levels

27 Dec 2026. Kieron agreed the recommendations and the build order the same day; progress is in [plan-monsters.md](plan-monsters.md). Nothing here is built except where it says so. **Every number for a new monster is a starting proposal.** Names and designs are our own or common folklore. **Each monster and boss has its own page** with a design picture, its look in the game and its full sheet: tap a name [at a glance](#at-a-glance) or under [Bosses](#3-bosses). Where the pictures come from: [bestiary/README.md](bestiary/README.md).

**Contents:** [Can the game handle 30?](#1-can-the-game-handle-30) · [The monsters](#2-the-monsters) · [Bosses](#3-bosses) · [Room features and hazards](#4-room-features-and-hazards) · [Themed levels](#5-themed-levels) · [Generated monsters](#6-generated-monsters) · [Build order](#7-build-order) · [Decisions for Kieron](#8-decisions-for-kieron)

## 1. Can the game handle 30?

**30 on screen at once: yes, for the banshee.** Measured at 60 fps on your phone. A mix of kinds is not measured there.

**30 kinds in the game: yes, after two changes.** Load only the current level's monsters, and crop the sprite sheets. Without those, memory and loading grow too far.

**Are 30 worth having?** 22 of the 26 new ones ask the player for something new, 3 are cheap variants and 1 must wait for loot. I would build about 7 of them in the first three batches (section 7), play those, then pick more.

### 30 on screen at once

| What | Result | From |
|---|---|---|
| Phone frame, 8 lights, 30 banshees | 16.67 ms average, 18.4 ms p99 | Measured, [report](performance-s24fe-2026-12-23.md) |
| Same, wall shadows on | 16.67 ms average | Measured 25 Dec, `ROADMAP.md` |
| Rules, 30 banshees, laptop | 0.04 ms a tick | Measured 27 Dec |
| Rules, 30 of the four kinds mixed, laptop | 0.04 ms a tick | Measured 27 Dec |
| Rules, 60 mixed, laptop | 0.14 to 0.16 ms a tick | Measured 27 Dec |
| Rules, 100 mixed, laptop | 0.23 ms a tick | Measured 27 Dec |

One tick has 33 ms. The 27 Dec figures are from a throwaway program running `Game.Core` alone (Release build, i7-8565U, stress room, hero walking, nobody dies, 60 s after a 10 s warm-up, two runs each). They cover the rules, not drawing.

What gives way first above 30:

- **Shadows:** only the hero and the 11 nearest others cast one.
- **Lights:** 8 at once. A Cinder Shade's ball takes one, so several fire monsters compete with the torches.
- **Room round the hero:** only 3 to 6 of a crowd reach him; the rest queue.

**Not measured on the phone:** mixed kinds, and more than 30.

### 30 kinds

| Limit | Today | With 30 kinds |
|---|---|---|
| Light shader look slots | 5, all used | 31 needed if all load at once |
| Sprite memory | 87 MiB | about 414 MiB (estimate) |
| Loading sprites, emulator | 0.8 to 1.4 s for 40 MiB | about 9 to 15 s (estimate) |
| Models in the repo | knight, banshee, chest | most need new models |
| Behaviours in Core | 4 | about 18 more building blocks |

**Memory.** Sheets are kept uncompressed, 4 bytes a pixel, in three passes (colour, normal, height). Adding up the files gives 87 MiB: hero 36, Warden 33, Shade 7, Coffer 6, banshee 4. The four monsters average 12.6 MiB, so 30 would be 378 plus the hero. Thirty as big as the Warden would be about 1 GB.

**Most of that is empty space.** Every frame is as big as the widest swing. Cropping each frame to its drawn pixels takes the five characters from 87 to about 16 MiB (measured from the files; packing adds a little). All 30 kinds would then be about 90 MiB, close to today's total. **This is the most useful technical change in this document.**

**Loading.** On the software-drawn emulator, with only the hero and banshee, the sprite stage took 0.8 s and 1.4 s for 40 MiB. The 9 to 15 s simply scales that up. The real phone is not measured.

**Look slots.** A slot holds one character's brightness, contrast and rim settings. Slots are given out when a level loads (built, step D1; only that level's sprite sheets load), so today's 5 cover **the hero and 4 kinds a level, with no shader change**. A level with 5 kinds and a boss needs 7, so go to 8 slots then: a small shader change that must be checked on Android.

**Your level rule solves most of this.** "A level limits which kinds are allowed" is also the list of what to load.

**Art.** In `assets/`, the KayKit knight, sword, dungeon pieces and about 60 animations are CC0, with their licence files. The banshee model is there too, but the repo has no note of its origin or licence: one should be added. Anything humanoid can use those animations. For the rest I found these; none is in the repo yet:

| Pack | Useful for | Licence on its page |
|---|---|---|
| [KayKit Skeletons](https://kaylousberg.itch.io/kaykit-skeletons) (4 free) | All the bone monsters | CC0 |
| [Quaternius Animated Monsters](https://quaternius.itch.io/lowpoly-animated-monsters) | Bat, slime, dragon | CC0 |
| [Quaternius Easy Enemies](https://quaternius.itch.io/animated-easy-enemies) | Rat, spider, wasp | CC0 |
| [Quaternius Ultimate Monsters](https://quaternius.com/packs/ultimatemonsters.html) (50) | Spares | CC0 (its Sketchfab copy says CC BY) |

The contents of the Quaternius packs are from their tags and pictures; I did not download them. Their style may not match KayKit, and at about 22 pixels tall that matters less than usual. Before one lands: open it, check the licence file, and commit that file beside it.

## 2. The monsters

### How to read a sheet

- **Numbers** are hit points (HP), speed in units a second, damage, reach in units, ticks between attacks (the warning is part of them), and the range at which it notices the hero. 30 ticks are one second.
- **Compare with:** hero 30 HP, speed 4.0, sword 3 to 5 every 12 ticks at 1.3 units, fireball 6 to 9 every 45 ticks at 7 units. So 4 HP is about one sword hit.
- Your agreed balance changes (shorter fireball range, quicker Warden, faster Shade) are not in these numbers yet.
- **Nothing healed the hero when this was written** (chests now drop a healing potion: README, "Chests and potions"). That is why the small, fast ones do 1 or 2 damage.
- **Size:** **S** is mostly data, **M** one new behaviour, **L** several new parts. Section 7 says what those mean in time.

### At a glance

| Monster | Makes the player... | Kind |
|---|---|---|
| 1 [Banshee](bestiary/banshee.md) | trade blows or back off | Built |
| 2 [Hollow Warden](bestiary/hollow-warden.md) | step out of the swing | Built |
| 3 [Cinder Shade](bestiary/cinder-shade.md) | dodge, then close in | Built |
| 4 [Gnashing Coffer](bestiary/gnashing-coffer.md) | doubt a chest | Built |
| 5 [Gloom Bat](bestiary/gloom-bat.md) | time the swing | New, M |
| 6 [Harpy](bestiary/harpy.md) | sidestep a dive | New, M |
| 7 [Ember Wisp](bestiary/ember-wisp.md) | choose where it bursts | New, S to M |
| 8 [Candle Moth](bestiary/candle-moth.md) | put the torch out | Variant of 5, S |
| 9 [Wick Snuffer](bestiary/wick-snuffer.md) | guard the torch | New, S |
| 10 [Cellar Rat](bestiary/cellar-rat.md) | find a doorway | Variant of 1, S |
| 11 [Bone Soldier](bestiary/bone-soldier.md) | finish what is down | New, M |
| 12 [Bone Archer](bestiary/bone-archer.md) | break the line of sight | New, S to M |
| 13 [Grave Shieldbearer](bestiary/grave-shieldbearer.md) | get behind it | New, M |
| 14 [Bone Caller](bestiary/bone-caller.md) | pick the target order | New, M |
| 15 [Sentry Skull](bestiary/sentry-skull.md) | stay unseen | New, S to M |
| 16 [Ooze](bestiary/ooze.md) | choose the weapon | New, M |
| 17 [Acid Slug](bestiary/acid-slug.md) | fight it where it stands | New, M |
| 18 [Web Spinner](bestiary/web-spinner.md) | keep clear floor | New, M |
| 19 [Grave Worm](bestiary/grave-worm.md) | keep moving, then bait | New, M |
| 20 [Spore Cap](bestiary/spore-cap.md) | leave it or use it | New, S |
| 21 [Cave Troll](bestiary/cave-troll.md) | commit, and use fire | New, S |
| 22 [Goblin Sapper](bestiary/goblin-sapper.md) | give up a spot | Variant of 3, S |
| 23 [Ash Hound](bestiary/ash-hound.md) | mind his back | New, M |
| 24 [Slag Crawler](bestiary/slag-crawler.md) | cut off its retreat | New, M |
| 25 [Drowned Clutcher](bestiary/drowned-clutcher.md) | stay off the edge | New, M |
| 26 [Rime Wight](bestiary/rime-wight.md) | kill it from afar | New, S to M |
| 27 [Gargoyle](bestiary/gargoyle.md) | darken the room | New, M |
| 28 [Gloam Stalker](bestiary/gloam-stalker.md) | keep the light on | New, M |
| 29 [Echo Knight](bestiary/echo-knight.md) | swap weapons | New, M |
| 30 [Goblin Thief](bestiary/goblin-thief.md) | chase or let go | Waits for loot |

### Rules that several share

- **What a creature can cross follows its element**, not its height: see [terrain and elements](#terrain-and-elements). The bats and harpies are air, which crosses lava, water and pits (no creature crosses walls). The Ember Wisp is fire, so it crosses lava only.
- **Things that depend on your torch** (27 to 29) give the torch button a purpose in a fight. Core already knows whether the hero's torch is lit. It does **not** know about wall torches, so rooms for these should have few or none, or Core must learn about them.

### Cut or merged

- **Ghoul, zombie:** a slower banshee. Its grab went to the Drowned Clutcher.
- **Skeleton with an axe, big rat, fire bat, ice shade:** reskins. Use them as generated variants (section 6).
- **Priest that shields others:** the same decision as the Bone Caller, kill it first.
- **Living statue with a sword:** the Hollow Warden again.
- **Wolf:** the Ash Hound without the fire.
- **Dragon:** too large for our tile and sprite sizes. The fire boss takes its place.

## 3. Bosses

A boss is one of a kind, so under your agreed rule it always appears, at every difficulty. Each reuses its level's lesson. All are size **L** and need a boss health bar and an end to the fight ("room cleared").

**Size is limited.** A sheet is 12 frames wide and must stay under 2,048 pixels, so a frame can be at most 170 pixels wide; the Warden's is 104. At 1.5 times the Warden, a boss takes about 74 MiB uncropped, or about 13 cropped (estimates). So sheets must be cropped before the first boss.

| Boss | Level | Its lesson |
|---|---|---|
| [The Barrow King](bestiary/barrow-king.md) | the Barrow | finish the bones or press the King? |
| [The Cinder Mother](bestiary/cinder-mother.md) | Cinder Halls | dodge, wait, strike |
| [The Roost Queen](bestiary/roost-queen.md) | the Roost | sidestep without walking into a pit |
| [The Mire Heart](bestiary/mire-heart.md) | the Mire | the player sets the difficulty |
| [The Gate Bull](bestiary/gate-bull.md) | the Labyrinth | use the room, and it runs out |
| [The Vault Maw](bestiary/vault-maw.md) | the Unlit Vault | watch the lids |

## 4. Room features and hazards

**A plain truth about tap-to-move:** the hero finds his own way, so he will always walk round lava he can see. A still pool therefore works as **a wall you can see and shoot across**. The danger has to come from things that move, spurt or push.

| Feature | Hero | Monsters |
|---|---|---|
| **Lava** (fire terrain) | Cannot enter; can shoot across | By element: air and fire cross; others go round |
| **Lava jet** | 4 to 6 damage; the tile glows for 30 ticks first | Hurts all but fire kinds |
| **Pit** (chasm terrain) | Cannot enter; can shoot across | Only air crosses |
| **Deep water** (water terrain) | Cannot enter | By element: air, water and spirit cross |
| **Mud** (mud terrain) | Half speed on it | By element: earth and fire at half speed; others are not slowed |
| **Web, ice** | Half speed on it | Slows walkers; home kinds are immune |
| **Spike plate** | 5 damage, 12 ticks after a step | The same, so lure them |
| **Gas, acid, spores** | 1 damage every 15 ticks | Mire kinds immune, others hurt |
| **Draught** | Puts out the carried torch | Lets light-shy ones in |
| **Dirt or paving** | No effect | Worms need dirt |
| **Fire barrel** | Fireball bursts it, 2 units | The same |
| **Cracked pillar** | Cover until it breaks | Stuns the Bull |

### Terrain and elements

Built in step D2 (Kieron, 27 Dec 2026). Each creature has one **element**, and a table says how much each **terrain** hinders each element: **0** goes through freely, **1** cannot enter, in between is slowed by that share of its speed. Paths go round slow tiles when that is quicker. Terrain stops walking only, never sight or shots. Elements and the table are settings in `data/levels/balance.cfg`; how a tile looks (lava is one look of fire terrain) is the map's.

| Element | Fire | Chasm | Water | Mud |
|---|---|---|---|---|
| **Earth** (the hero too) | 1 | 1 | 1 | 0.5 |
| **Air** | 0 | 0 | 0 | 0 |
| **Fire** | 0 | 1 | 1 | 0.5 |
| **Water** | 1 | 1 | 0 | 0 |
| **Spirit** | 1 | 1 | 0 | 0 |

Which terrain is crossed or barred is agreed; the mud column is a first proposal.

| Element | Agreed | Proposed, not yet agreed |
|---|---|---|
| **Earth** | Hero, Hollow Warden, Gnashing Coffer; knights, worms, ghouls | Cellar Rat, Bone Soldier, Bone Archer, Bone Caller, Grave Shieldbearer, Sentry Skull, Acid Slug, Web Spinner, Spore Cap, Cave Troll, Goblin Sapper, Goblin Thief, Gargoyle, Barrow King, Gate Bull, Vault Maw |
| **Air** | Harpy and the bats | Candle Moth, Wick Snuffer, Roost Queen |
| **Fire** | Cinder Shade, Ember Wisp | Ash Hound, Slag Crawler, Cinder Mother |
| **Water** | Drowned creatures (Drowned Clutcher) | Ooze, Mire Heart |
| **Spirit** | Banshee, ghosts | Rime Wight, Gloam Stalker, Echo Knight |

**Which monster likes what**

| Feature | Favoured by |
|---|---|
| Lava | Cinder Shade, Ember Wisp, Slag Crawler, Ash Hound |
| Pit | Gloom Bat, Harpy |
| Deep water | Drowned Clutcher |
| Damp, narrow passages | Ooze, Acid Slug, Spore Cap, Web Spinner |
| Darkness | Gloam Stalker, Gargoyle, Candle Moth, Wick Snuffer |
| Dirt floor | Grave Worm |
| Pillars and low walls | Bone Archer, Gate Bull |

**What the code needs.** A tile was only a wall height, and the map's `floor` layer is for looks: Core ignores it. Five parts cover the whole list:

1. **Terrain (M). Built (step D2):** a `terrain` map layer that Core reads, giving a floor tile fire, chasm, water or mud; the [element table](#terrain-and-elements) says who it stops or slows. Gives lava, pits, water and mud. Dirt is still to add.
2. **Timed tiles (S).** A tile that warns, strikes and rests on a fixed beat, from the tick count, so replays still match. Gives jets and spikes.
3. **Patches (M).** Things on the floor for a few seconds: web, acid, spores, a fizzing bomb.
4. **Hero conditions (S to M).** Slowed, held, torch smothered. Each must show on screen.
5. **Breakable things (M).** Barrels and pillars. The map's walls cannot change during play today, and the light shader holds its own copy.

**Drawing lava. Built (step D2):** it glows by itself, without using light slots (there are only 8), through a small shader change ("this pixel is lit by itself"), which could also give the Warden and Coffer the glowing eyes they lack. It casts no light round it; one or two real lights a pool could, later.

## 5. Themed levels

This follows your rules: a level has its default monsters and limits which kinds are allowed; difficulty never adds a kind the level does not allow. Placed monsters appear at **60% on easy, 80% on medium, 100% on hard**, and a map's only monster of a kind always appears.

The table shows what that means for the number placed; easy and medium are averages.

| Level | Placed (hard) | Medium | Easy |
|---|---|---|---|
| Old Cellars | 12 | 10 | 7 |
| The Barrow | 18 | 14 | 11 |
| The Roost | 28 | 22 | 17 |
| Cinder Halls | 18 | 14 | 11 |
| The Mire | 16 | 13 | 10 |
| The Labyrinth | 16 | 13 | 10 |
| The Unlit Vault | 14 | 11 | 8 |

Two things to add to the rule: monsters that a boss or Caller creates must also be on the allowed list, and they count towards 30.

#### Old Cellars (first level)
- **Feel:** store rooms and short corridors. Learn to move and swing.
- **Monsters:** Banshee, Cellar Rat.
- **Hazard:** none. **Boss:** none; one Hollow Warden guards the way out.

#### The Barrow
- **Feel:** an old burial mound. Who do I kill first?
- **Monsters:** Bone Soldier, Bone Archer, Grave Shieldbearer, Bone Caller, Hollow Warden.
- **Hazard:** spike plates. **Boss:** the Barrow King.

#### The Roost (many flyers, fast but weak)
- **Feel:** a high cave of ledges and pits. Lots of movement; nothing takes long to kill.
- **Monsters:** Gloom Bat (18 of the 28), Harpy, Gargoyle, Wick Snuffer.
- **Hazard:** pits, which only the flyers cross. **Boss:** the Roost Queen.
- **Watch:** 28 plus the Queen's bats goes over the measured 30. Test this level first on the phone.

#### Cinder Halls (lava and cinders)
- **Feel:** a burnt-out forge. The floor is the enemy's.
- **Monsters:** Cinder Shade, Ember Wisp, Slag Crawler, Ash Hound.
- **Hazard:** lava, then lava jets. **Boss:** the Cinder Mother.

#### The Mire
- **Feel:** flooded tunnels. Slow and cramped; the clear floor shrinks.
- **Monsters:** Ooze, Acid Slug, Web Spinner, Drowned Clutcher, Spore Cap.
- **Hazard:** deep water, mud. **Boss:** the Mire Heart.

#### The Labyrinth
- **Feel:** dirt passages between paved crossings.
- **Monsters:** Cave Troll, Goblin Sapper, Grave Worm, Goblin Thief (later).
- **Hazard:** barrels, cracked pillars. **Boss:** the Gate Bull.

#### The Unlit Vault
- **Feel:** almost no wall torches. Your light is a choice.
- **Monsters:** Gloam Stalker, Gargoyle, Gnashing Coffer, Echo Knight, Candle Moth.
- **Hazard:** draughts. **Boss:** the Vault Maw.

Old Cellars, the Roost, Cinder Halls and the Labyrinth fit today's 5 look slots if slots are given out by level, but the Roost, Cinder Halls and (once it has the Thief) the Labyrinth have no slot left for a boss with a look of its own. The Barrow, the Mire and the Unlit Vault have five kinds, so they need 8 slots. The Rime Wight is a spare for a cold level.

## 6. Generated monsters

Your question: could the game make new monsters at the start, from components we have shaders for?

**Yes, as variants of hand-made families; no to free-form creatures.** A player beats these monsters by reading them: a raised blade means move. If body and behaviour are mixed freely, nothing can be learned, and nobody has checked that the result is fair.

**How it would work**
- A **family** is hand-made and fixed: body, behaviour, attack and warning. For example, the Bone Soldier.
- The game varies **colour, size, one or two parts, and one trait**.
- Each trait costs points: more health, faster, burns on death, wakes others. **Difficulty sets the budget.** The warning before a blow is never shortened by a trait.
- **Each trait has a visible part**, always the same one: a spiked collar always means "burns on death".
- Two or three variants a level, not one per monster, so the player can learn them during the level.

**Checked against the code**

| Part | Today | Cost |
|---|---|---|
| Numbers | Looked up by kind, not by monster | M: each monster carries its own row |
| Colour | Sprite shader ignores the tint in the colour pass | S: one line, no slot, no memory |
| True palette swap | Not there | M: a second colour sheet, made at load |
| Size | Scaling pixels looks rough | Export each size |
| Parts | No sprite layers yet | L; or export 2 or 3 versions a family |
| Repeatable | The live seed is always 7 | S: choose a seed, and log it |

- **The 5 look slots are not the obstacle.** A slot sets how a family is lit; variants can share it. A tint for each monster travels with the sprite. The banshee is the exception: her slot removes all colour, so a tint would not show.
- **"One line" still means a check on Android,** as for every shader change. A tint colours the whole sprite; it cannot turn only the cloth red.
- **Parts are the hard part.** Equipment as sprite layers is still a spike in `ROADMAP.md`. Until then, export two or three heads or weapons for each family; cropped, that is roughly 3 MiB a version (estimate).
- **Replays stay exact** if the variants come from the level's seed through their own random stream. Sharing the fight's stream would change every damage roll. Screenshots, stress runs and the playtester keep a fixed seed, and the state hash must include the variant.

**Recommendation: a good experiment, but not yet.** It needs the numbers in the config file first (in progress), and more families: varying four monsters gives little. Try it on one family with colour and one trait, and see whether you can tell the variants apart on the phone. It is in `ROADMAP.md` as an experiment (you agreed, 27 Dec).

## 7. Build order

**How long?** The last three monsters, measured from starting the branch to the first full commit with tests and sprites:

| Monster | Agent's time | Start to merged |
|---|---|---|
| Hollow Warden | 57 min | 7 h |
| Cinder Shade | 22 min | 1 h 45 min |
| Gnashing Coffer | 15 min | 5 h 35 min |

So the building is short; checks, fixes and approval take most of the time. All three reused models we already had. **Estimates from that, agent time only:** S 15 to 20 min, M 20 to 60 min, L 1 to 3 h. A monster from a new model has never been timed here: add perhaps 30 to 60 min.

**Batch 1: Cinder Halls, small.** The lava you asked for, with no outside art.

| Step | Size |
|---|---|
| 1. Give out look slots by level, load only its kinds | M |
| 2. Ground kinds, with lava that glows | M to L |
| 3. Ember Wisp | S to M |
| 4. Slag Crawler | M |
| 5. A Cinder Halls map with Shades across the lava | S |

About 2 to 6 hours of agent time (estimate), plus checks and your approvals. Then play it: **is lava fun when the hero walks round it by himself?** That answer decides how much of section 4 to build. Step 1 needs the allowed-kinds list from the difficulty work, so that comes first.

**Batch 2: the Roost.** Crop the sprite sheets (M), then Gloom Bat (M), pits (S after lava), Harpy (M, hard model). Your flyer level. Measure on the phone with a mix of kinds.

**Batch 3: the Barrow.** Add the KayKit skeletons, then Bone Soldier (M), Bone Archer (S to M), Bone Caller (M) and the Barrow King (L), with 8 look slots, a boss bar and an end to the fight. Best value in art: one pack, four monsters.

**Batch 4: the torch.** Gargoyle and Gloam Stalker together (M each), then the Vault. The idea here that is most our own.

**Any time, cheap:** Cellar Rat (S), Cave Troll (S), Echo Knight (M, no new art).

**Later:** the Mire, the Labyrinth, generated variants, the Thief.

## 8. Decisions for Kieron

**All six agreed as recommended, with the build order (Kieron, 27 Dec 2026).**

1. **Batch 1: Cinder Halls or the Roost?** **Agreed: Cinder Halls.** No outside art, and its ground code is what the Roost's pits need.
2. **May the hero step into lava?** **Agreed: no.** It blocks him like a wall, and jets do the damage. A burning step after a mis-tap on a phone feels unfair.
3. **Do hazards hurt monsters too?** **Agreed: yes, except the kinds that belong there.** Luring them in is half the fun.
4. **Do a monster's bursts and bombs (Wisp, Sapper) hurt other monsters?** You put monsters fighting each other off for later. **Agreed: yes, for these two only.** It is what makes them interesting.
5. **Should anything heal the hero?** Nothing does. A level of 14 or more monsters on 30 HP probably needs it. **Agreed: chests heal,** which also gives chests a point.
6. **Outside CC0 packs:** may we add the KayKit skeletons, and try the Quaternius ones? **Agreed: add the skeletons now, and judge Quaternius by one bat at game size.**

## What was not checked

- No new monster was built or played. The pictures of it in the game are **mock-ups**: one still pose of a rough model, never animated. Every number and every "forces a decision" is a judgement until you play it.
- No art pack was downloaded or opened.
- The memory, loading and time figures marked as estimates scale up what is measured.
- Nothing new was run on a phone or emulator.
