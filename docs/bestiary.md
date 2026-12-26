# Bestiary: monsters, room hazards and themed levels

27 Dec 2026. A design to choose from; nothing here is built except where it says so. **Every number for a new monster is a starting proposal.** Names and designs are our own or common folklore. The four built monsters have full sheets with pictures in [enemy-designs.md](enemy-designs.md).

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

**Look slots.** A slot holds one character's brightness, contrast and rim settings. If slots are given out when a level loads, today's 5 cover **the hero and 4 kinds a level, with no shader change**. A level with 5 kinds and a boss needs 7, so go to 8 slots then: a small shader change that must be checked on Android.

**Your level rule solves most of this.** "A level limits which kinds are allowed" is also the list of what to load.

**Art.** All in `assets/` is CC0 with its licence file: the KayKit knight, sword, dungeon pieces and about 60 animations, and our banshee. Anything humanoid can use those animations. For the rest I found these; none is in the repo yet:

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
- **Compare with:** hero 30 HP, speed 4.0, sword 3 to 5 every 12 ticks at 1.3 units, fireball 6 to 9 every 45 ticks at 9 units. So 4 HP is about one sword hit.
- Your agreed balance changes (shorter fireball range, quicker Warden, faster Shade) are not in these numbers yet.
- **Nothing heals the hero today.** That is why the small, fast ones do 1 or 2 damage.
- **Size:** **S** is mostly data, **M** one new behaviour, **L** several new parts. Section 7 says what those mean in time.

### At a glance

| Monster | Makes the player... | Kind |
|---|---|---|
| 1 Banshee | trade blows or back off | Built |
| 2 Hollow Warden | step out of the swing | Built |
| 3 Cinder Shade | dodge, then close in | Built |
| 4 Gnashing Coffer | doubt a chest | Built |
| 5 Gloom Bat | time the swing | New, M |
| 6 Harpy | sidestep a dive | New, M |
| 7 Ember Wisp | choose where it bursts | New, S to M |
| 8 Candle Moth | put the torch out | Variant of 5, S |
| 9 Wick Snuffer | guard the torch | New, S |
| 10 Cellar Rat | find a doorway | Variant of 1, S |
| 11 Bone Soldier | finish what is down | New, M |
| 12 Bone Archer | break the line of sight | New, S to M |
| 13 Grave Shieldbearer | get behind it | New, M |
| 14 Bone Caller | pick the target order | New, M |
| 15 Sentry Skull | stay unseen | New, S to M |
| 16 Ooze | choose the weapon | New, M |
| 17 Acid Slug | fight it where it stands | New, M |
| 18 Web Spinner | keep clear floor | New, M |
| 19 Grave Worm | keep moving, then bait | New, M |
| 20 Spore Cap | leave it or use it | New, S |
| 21 Cave Troll | commit, and use fire | New, S |
| 22 Goblin Sapper | give up a spot | Variant of 3, S |
| 23 Ash Hound | mind his back | New, M |
| 24 Slag Crawler | cut off its retreat | New, M |
| 25 Drowned Clutcher | stay off the edge | New, M |
| 26 Rime Wight | kill it from afar | New, S to M |
| 27 Gargoyle | darken the room | New, M |
| 28 Gloam Stalker | keep the light on | New, M |
| 29 Echo Knight | swap weapons | New, M |
| 30 Goblin Thief | chase or let go | Waits for loot |

### Built

#### 1. Banshee
A pale ghost with trailing cloth. *Theme: any; the first monster a player meets.*
- **Numbers:** 12 HP, speed 2.2, damage 2 to 4, reach 1.2, every 40, notices at 6.
- **Decision:** trade blows, or keep moving. It is the plain opponent the others are measured against.
- **Attack and tell:** strikes at once in reach, with no warning.
- **Beat it:** three sword hits; do not stand still.
- **Room:** open floor. **Needs:** nothing.

#### 2. Hollow Warden
Empty walking armour with a huge blade. *Theme: tombs, guarded doors.*
- **Numbers:** 36 HP, speed 1.4, damage 7 to 10, reach 1.6, every 75 (warning 18), notices at 6.
- **Decision:** step out now, or squeeze in one more hit?
- **Attack and tell:** blade raised, then a blow where it faces.
- **Beat it:** step back or round it, then strike while it recovers.
- **Room:** corridors, which it blocks. **Needs:** nothing.

#### 3. Cinder Shade
A ghost of embers that lobs fire. *Theme: Cinder Halls.*
- **Numbers:** 8 HP, speed 2.6, damage 3 to 5 (splash 0.8), throws from 7, every 75 (warning 20), notices at 7.
- **Decision:** dodge the shot, then use the gap to close in.
- **Attack and tell:** a ball grows in its hands, aimed at where the hero stands.
- **Beat it:** keep moving; corner it. Two sword hits.
- **Room:** **lava between it and the hero**: he can shoot across but not run it down. **Needs:** lava (section 4); immune to fire hazards.

#### 4. Gnashing Coffer
A chest with teeth. *Theme: vaults.*
- **Numbers:** 16 HP, hops at 3.0 on average, damage 4 to 6, reach 1.1, every 45 (warning 9), wakes at 1.5.
- **Decision:** is that chest safe?
- **Attack and tell:** asleep, the lid twitches. Awake, it gapes and snaps.
- **Beat it:** test chests with a fireball. Four sword hits.
- **Room:** among real chests. **Needs:** nothing.

### Flyers and light

Flyers cross lava, water and pits, but not walls. Today "floating" only changes the drawing height, so they need their own path rule.

#### 5. Gloom Bat
A fist-sized bat, dark with pale ears, always in a flock. *Theme: the Roost.*
- **Numbers:** 3 HP, speed 4.8, damage 1 to 2, reach 0.8, every 45, notices at 8.
- **Decision:** swing now, or wait for it to come in? It is out of reach most of the time.
- **Attack and tell:** circles at 3 units, squeaks and tucks its wings for 8 ticks, swoops, nips and flies out.
- **Beat it:** one sword hit as it arrives, or one fireball into the flock.
- **Room:** high open caves with pits. **Needs:** a **swoop** behaviour (M).
- **Art:** CC0 pack, or a simple model of our own. A small sheet.

#### 6. Harpy
A ragged bird-woman of old legend, long wings, hooked feet. *Theme: the Roost.*
- **Numbers:** 14 HP, speed 3.4 (dive 9), damage 5 to 7, every 90 (warning 18), notices at 8.
- **Decision:** which way to sidestep, and is there floor there?
- **Attack and tell:** hovers, wings high, fixed on a line; then dives 6 units along it.
- **Beat it:** step off the line. She lands and is helpless for 30 ticks.
- **Room:** ledges beside pits. **Needs:** a **charge** behaviour (M), shared with the Gate Bull.
- **Art:** new model. The hardest here: wings must be animated.

#### 7. Ember Wisp
A drifting coal with a small flame. *Theme: Cinder Halls.*
- **Numbers:** 1 HP, speed 1.8, bursts for 5 to 7 within 1.4 units, notices at 7.
- **Decision:** where do I want this to go off?
- **Attack and tell:** within 1 unit it swells and whitens for 15 ticks, then bursts. It also bursts when killed.
- **Beat it:** shoot it from afar, or run through and let it burst behind you.
- **Room:** rises out of lava. **Needs:** a **burst** on a fuse or on death (S to M). Whether it hurts other monsters is decision 4.
- **Art:** almost none: the client already draws glowing balls.

#### 8. Candle Moth *(variant)*
A dusty moth as big as a hand. *Theme: Unlit Vault.*
- **Numbers:** 2 HP, speed 4.4, damage 1, reach 0.8, every 30, notices a lit torch at 10.
- **Decision:** put the torch out, and fight the rest in the dark?
- **Attack and tell:** flutters to the hero's light. With his torch out it forgets him.
- **Beat it:** douse the torch, or one fireball.
- **Room:** dark rooms. **Needs:** the bat's swoop plus one rule about the torch (S). Not worth it alone; good beside 27 and 28.
- **Art:** the bat's model with other wings.

#### 9. Wick Snuffer
A long-fingered grey imp with no eyes. *Theme: the Roost, Unlit Vault.*
- **Numbers:** 6 HP, speed 3.6, no damage, reach 1.0, every 150, notices a lit torch at 9.
- **Decision:** deal with the harmless one first?
- **Attack and tell:** cups its hands for 12 ticks, swoops, and puts the torch out for 5 seconds.
- **Beat it:** two sword hits, or step away from the cupped hands.
- **Room:** next to Gloam Stalkers; alone it is only a nuisance. **Needs:** the bat's swoop, and a torch that cannot be relit for a while (S).
- **Art:** new small model.

### Bones and graves

#### 10. Cellar Rat *(variant)*
A dog-sized rat. *Theme: Old Cellars.*
- **Numbers:** 4 HP, speed 3.8, damage 1 to 2, reach 0.9, every 30, notices at 7. Comes in fours or more.
- **Decision:** where do I stand so that only two can reach me?
- **Attack and tell:** runs in and bites. No warning, like the banshee.
- **Beat it:** back into a doorway, or one fireball in the pack.
- **Room:** many small rooms. **Needs:** data only (S): it is the banshee's behaviour with other numbers. The cheapest one here.
- **Art:** CC0 pack.

#### 11. Bone Soldier
A skeleton with a chipped sword. *Theme: the Barrow.*
- **Numbers:** 12 HP, speed 2.4, damage 3 to 5, reach 1.2, every 50 (warning 8), notices at 6.
- **Decision:** finish the heap, or face the next one?
- **Attack and tell:** a short overhead chop. Killed by the sword it falls to bones, which rattle for 90 ticks; then it stands up with half its health.
- **Beat it:** hit the bones once, or kill it with fire.
- **Room:** crypts with open coffins. **Needs:** a **rise again** state (M).
- **Art:** KayKit skeleton (CC0) with animations we have. The cheapest new model.

#### 12. Bone Archer
A skeleton with a bow. *Theme: the Barrow.*
- **Numbers:** 8 HP, speed 2.2, damage 4 to 5, shoots from 9, every 70 (warning 20), notices at 9.
- **Decision:** where is the nearest cover?
- **Attack and tell:** draws the bow, then a fast flat arrow (12 units a second) along that line.
- **Beat it:** step behind a pillar or low wall; come at it from the side.
- **Room:** long halls with pillars. **Needs:** the Shade's behaviour with a **flat shot** (S to M). The Shade lobs at a spot; this is stopped by any wall.
- **Art:** KayKit skeleton; we have bow animations, but need a bow.

#### 13. Grave Shieldbearer
A broad skeleton behind a tower shield. *Theme: the Barrow.*
- **Numbers:** 18 HP, speed 1.8, damage 4 to 6, reach 1.3, every 60 (warning 12), notices at 6.
- **Decision:** go round, or make it lower the shield?
- **Attack and tell:** blows from the front do nothing. It drops the shield to strike.
- **Beat it:** it turns slowly, so walk round it; or land a fireball behind it.
- **Room:** open enough to circle; nasty in a corridor. **Needs:** a **guard** from the front and a turning speed (M).
- **Art:** KayKit skeleton with a shield; we have block animations.

#### 14. Bone Caller
A stooped, hooded skeleton with a staff. *Theme: the Barrow.*
- **Numbers:** 10 HP, speed 2.4, no attack of its own, every 150 (warning 40), notices at 8.
- **Decision:** cut through the crowd to reach it, or hold the crowd off?
- **Attack and tell:** raises its staff, then the nearest dead monster in sight stands up again at half health, once each.
- **Beat it:** hit it while the staff is up: that breaks the call.
- **Room:** where earlier fights left bodies. **Needs:** a **raise the dead** action (M). The dead already stay in the world; once they fade (agreed change), it needs a time limit.
- **Art:** KayKit skeleton mage, with summoning animations we have.

#### 15. Sentry Skull
A skull on a post with a cold light in its eyes. It never moves. *Theme: Barrow, Vault.*
- **Numbers:** 6 HP, no damage, sees 8 units in front, warning 30.
- **Decision:** slip past, or shoot it and lose the time?
- **Attack and tell:** its eyes brighten while it sees the hero. After 30 ticks it screams and wakes everything within 12 units.
- **Beat it:** a fireball from outside its view, or cross behind it. With the torch out it sees only 4 units.
- **Room:** at a crossing. **Needs:** an **alarm** (S to M).
- **Art:** a prop: simple, few frames.

### Crawlers

#### 16. Ooze
A wobbling, half-clear heap. *Theme: the Mire.*
- **Numbers:** 16 HP, speed 1.6, damage 2 to 4, reach 1.0, every 45 (warning 8), notices at 5.
- **Decision:** sword or fire?
- **Attack and tell:** draws itself up, then flops forward. Killed by the sword, it splits into two of 6 HP. Fire kills it whole.
- **Beat it:** fireballs; or the sword, if you have room for two.
- **Room:** narrow, damp passages. **Needs:** **split on death** (M): the first monster added during play, and it needs a cap on numbers.
- **Art:** easy to make ourselves; also in a CC0 pack. The small ones need a second, smaller export.

#### 17. Acid Slug
A long slug with a steaming green trail. *Theme: the Mire.*
- **Numbers:** 14 HP, speed 1.5, damage 3 to 4, reach 1.0, every 60 (warning 10), notices at 6.
- **Decision:** fight it here, or lead it about and ruin the room?
- **Attack and tell:** rears and spits at its feet. Its trail burns for 1 every 15 ticks, for 5 seconds.
- **Beat it:** go to it at once.
- **Room:** small rooms. **Needs:** **ground patches** (M), shared with 18 and 20.
- **Art:** easy to make ourselves.

#### 18. Web Spinner
A spider as wide as a table. *Theme: the Mire, or a cave level.*
- **Numbers:** 14 HP, speed 3.0, damage 3 to 5, reach 1.1, spits from 6, every 80 (warning 15), notices at 7.
- **Decision:** which floor can I still use?
- **Attack and tell:** lifts its body and spits a web, 1.5 units wide. Crossing it halves the hero's speed. Then it runs in.
- **Beat it:** step aside, burn the web with a fireball, meet it on clear floor.
- **Room:** corridors it can close. **Needs:** ground patches and a **slowed hero** (M).
- **Art:** CC0 pack. Eight thin legs may blur at our size.

#### 19. Grave Worm
A pale worm, seen as a moving mound. *Theme: Labyrinth.*
- **Numbers:** 20 HP, speed 3.2 underground, damage 6 to 8 within 1.0, every 110 (warning 20), notices at 8.
- **Decision:** keep moving, or stop on purpose to make it come up?
- **Attack and tell:** the mound stops and the ground shakes, then it bursts out. It stays up for 40 ticks and only then can be hurt.
- **Beat it:** stand, step off, then hit it.
- **Room:** dirt floor. **It cannot pass under flagstones, so paving is safe.** **Needs:** a **burrow** behaviour and two kinds of floor (M).
- **Art:** easy to make ourselves: a tube and a mound.

#### 20. Spore Cap
A knee-high toadstool. It never moves. *Theme: the Mire.*
- **Numbers:** 5 HP, a cloud of 1.5 units for 4 seconds, 1 damage every 15 ticks.
- **Decision:** leave it, burst it from afar, or lead something into it?
- **Attack and tell:** swells for 12 ticks when anything comes within 1.2 units, then puffs.
- **Beat it:** any hit from a distance.
- **Room:** at chokepoints. **Needs:** ground patches (S after 17). Really a hazard with hit points.
- **Art:** easy to make ourselves; few frames.

### Brutes, fire, water and cold

#### 21. Cave Troll
A big, mossy, long-armed troll. *Theme: Labyrinth.*
- **Numbers:** 40 HP, speed 1.8, damage 6 to 9, reach 1.6, every 70 (warning 16), notices at 6. Heals 2 HP a second.
- **Decision:** commit to the kill, or leave it alone?
- **Attack and tell:** lifts both fists, then slams.
- **Beat it:** fire stops the healing for 3 seconds. Alternate sword and fireball.
- **Room:** no side doors to retreat through. **Needs:** the Warden's behaviour plus **healing** (S). Without the healing it would only be a Warden.
- **Art:** new body, but it can use the animations we have.

#### 22. Goblin Sapper *(variant)*
A small goblin with a sack of clay bombs. *Theme: Labyrinth.*
- **Numbers:** 7 HP, speed 3.0, damage 5 to 7 (splash 1.5), throws from 6, every 90 (warning 12), notices at 7.
- **Decision:** which spot do I give up?
- **Attack and tell:** the bomb lies fizzing for 45 ticks before it bursts.
- **Beat it:** move off, or lure others over it if bombs hurt monsters (decision 4).
- **Room:** near cracked pillars. **Needs:** the Shade's behaviour with a delay (S).
- **Art:** new small body using the animations we have.

#### 23. Ash Hound
A lean, burnt dog with ember eyes. *Theme: Cinder Halls.*
- **Numbers:** 9 HP, speed 4.4, damage 3 to 4, reach 1.0, every 50 (warning 6), notices at 8. Comes in twos and threes.
- **Decision:** which one do I turn my back on?
- **Attack and tell:** circles at 3 units and bites only when the hero faces away or has just swung.
- **Beat it:** face it and it holds off. Use a wall to cover your back.
- **Room:** open floor with a few walls. **Needs:** a **flank** behaviour (M).
- **Art:** new four-legged model and its own animations.

#### 24. Slag Crawler
A low, wide beast of cooling rock with glowing cracks. *Theme: Cinder Halls.*
- **Numbers:** 22 HP, speed 2.0 (3.0 in lava), damage 5 to 7, reach 1.2, every 60 (warning 14), notices at 7.
- **Decision:** how do I keep it away from the lava?
- **Attack and tell:** wades out, glows brighter, bites. Under half health it goes back and heals 3 HP a second.
- **Beat it:** draw it out, get between it and the lava, finish it on stone.
- **Room:** **lava pools; it lives in them.** **Needs:** lava, and a **home ground** behaviour (M).
- **Art:** easy to make ourselves: a low shape like the Coffer, posed by script.

#### 25. Drowned Clutcher
A bloated drowned man; only eyes and hands show above the water. *Theme: the Mire.*
- **Numbers:** 14 HP, speed 1.6 (2.6 in water), damage 2 a second while holding, reach 1.4, every 90 (warning 12), notices at 4.
- **Decision:** take the short way along the edge?
- **Attack and tell:** ripples, then an arm. It holds the hero for up to 2 seconds.
- **Beat it:** any hit makes it let go. Keep 2 units from deep water.
- **Room:** walkways through deep water. **Needs:** home ground and a **held hero** (M).
- **Art:** new body with the animations we have; it is half under water.

#### 26. Rime Wight
A frozen corpse in torn mail, trailing mist. *Theme: a cold corner of the Barrow.*
- **Numbers:** 16 HP, speed 2.0, damage 3 to 5, reach 1.3, every 55 (warning 10), notices at 6.
- **Decision:** close in, or keep away and shoot?
- **Attack and tell:** no trick to the blow, but within 2.5 units the hero moves at 60% speed. A frost ring on the floor shows how far.
- **Beat it:** fireballs first. Never fight it beside anything else.
- **Room:** ice floor. **Needs:** a slowing **aura** (S to M; shares the slowed hero with 18).
- **Art:** KayKit skeleton or knight, recoloured, with a new head.

### Things that depend on your torch

These give the torch button a purpose in a fight. Core already knows whether the hero's torch is lit. It does **not** know about wall torches, so rooms for these should have few or none, or Core must learn about them.

#### 27. Gargoyle
A crouching winged figure of grey stone. *Theme: Roost, Unlit Vault.*
- **Numbers:** 20 HP, speed 3.0, damage 5 to 8, reach 1.4, every 65 (warning 14), notices at 6.
- **Decision:** douse the torch so that I can hurt it?
- **Attack and tell:** within 5 units of the hero's lit torch it is stone: it cannot move or be hurt. In the dark it comes alive with a crack.
- **Beat it:** light the torch to freeze it while you deal with the others; put it out to finish it.
- **Room:** among plain statues. **Needs:** a **light rule** (M), shared with 28.
- **Art:** new model; frozen poses are cheap.

#### 28. Gloam Stalker
A tall smear of dark with two thin eyes. *Theme: Unlit Vault.*
- **Numbers:** 12 HP, speed 4.2, damage 6 to 9, reach 1.2, every 80 (warning 10), notices at 9.
- **Decision:** the opposite of the Gargoyle: do I dare put the light out?
- **Attack and tell:** with the torch lit it paces 5 units away. In the dark it rushes in; its eyes widen first.
- **Beat it:** keep the torch lit and shoot it, or bait the rush with a wall at your back.
- **Room:** with Gargoyles or Snuffers. **Needs:** the light rule (M). Together, 27 and 28 make a puzzle neither makes alone.
- **Art:** the banshee's shape in near-black. Check that it can be seen at all.

#### 29. Echo Knight
Your own knight, in pale glass. *Theme: Unlit Vault.*
- **Numbers:** 24 HP, speed 3.6, copies your weapon at two thirds damage (warning 10), notices at 7.
- **Decision:** which weapon do I want it to have?
- **Attack and tell:** it changes weapon half a second after you do.
- **Beat it:** draw the sword to call it in, or the fireball to push it out behind cover.
- **Room:** an empty, symmetrical hall. **Needs:** a **copy** behaviour from the Warden's and the Shade's (M).
- **Art:** the hero's own sheets with other colour settings: no new art.

#### 30. Goblin Thief *(waits for loot)*
A quick goblin with a bulging sack. *Theme: Labyrinth.*
- **Numbers:** 8 HP, speed 4.6, no damage, notices a closed chest at 12.
- **Decision:** chase it and leave the fight, or let it go?
- **Attack and tell:** empties a chest in 2 seconds, then runs.
- **Beat it:** cut it off, or shoot it.
- **Needs:** loot worth stealing and an exit to flee by. The game has neither, so not yet.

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

#### The Barrow King (the Barrow)
A crowned Warden with a two-handed blade.
- **Numbers:** 120 HP, speed 1.6, damage 8 to 11, reach 2.2.
- **Fight:** a wide sweep, seen as a long draw back. At two thirds and one third health he kneels and raises four Bone Soldiers.
- **Lesson:** target order: finish the bones or press the King?
- **Build:** the easiest boss: the Warden's behaviour, model and animations, plus the Caller's action. A good first one.

#### The Cinder Mother (Cinder Halls)
A huge ember ghost, rooted in the middle of a lava lake.
- **Numbers:** 90 HP, does not move, three balls at once (4 to 6 each).
- **Fight:** she cannot be reached by sword until she tires and leans over the shore. In between, lava jets close parts of the floor.
- **Lesson:** dodge, wait, strike.
- **Build:** the Shade's shape and throw, plus lava jets.

#### The Roost Queen (the Roost)
A great old harpy.
- **Numbers:** 80 HP, speed 3.8 (dive 10), damage 7 to 9.
- **Fight:** three dives in a row on marked lines, then she lands. She calls six Gloom Bats, twice.
- **Lesson:** sidestep without walking into a pit.
- **Build:** Harpy and bat behaviours; the Harpy's model, larger.

#### The Mire Heart (the Mire)
An ooze that fills a room.
- **Numbers:** 64 HP. Splits into 2 of 24, then 4 of 8.
- **Fight:** fire hurts it without splitting it, but slowly. The sword is quick and fills the room.
- **Lesson:** the player sets the difficulty.
- **Build:** the Ooze's split, three sizes of art.

#### The Gate Bull (the Labyrinth)
The bull-headed man of old stories.
- **Numbers:** 110 HP, speed 2.4 (charge 9), damage 9 to 12.
- **Fight:** scrapes a hoof for 24 ticks, then charges until he hits something. A pillar stuns him for 60 ticks and breaks.
- **Lesson:** use the room, and it runs out: there are only five pillars.
- **Build:** the Harpy's charge on foot, and pillars that break.

#### The Vault Maw (the Unlit Vault)
A chest the size of a cart, in a room of eight chests.
- **Numbers:** 100 HP, damage 6 to 9, reach 1.6.
- **Fight:** bites, then hops off in the dark and sits down as a chest again. Three small Coffers hide too.
- **Lesson:** watch the lids. Lighting the torch shows them, and wakes them.
- **Build:** the Coffer's behaviour with "go back to sleep", which it does not have today.

## 4. Room features and hazards

**A plain truth about tap-to-move:** the hero finds his own way, so he will always walk round lava he can see. A still pool therefore works as **a wall you can see and shoot across**. The danger has to come from things that move, spurt or push.

| Feature | Hero | Monsters |
|---|---|---|
| **Lava** | Cannot enter; can shoot across | Fire kinds cross or heal; flyers cross; others go round |
| **Lava jet** | 4 to 6 damage; the tile glows for 30 ticks first | Hurts all but fire kinds |
| **Pit** | Cannot enter; can shoot across | Flyers cross |
| **Deep water** | Cannot enter | Drowned live in it; flyers cross |
| **Mud, web, ice** | Half speed on it | Slows walkers; home kinds are immune |
| **Spike plate** | 5 damage, 12 ticks after a step | The same, so lure them |
| **Gas, acid, spores** | 1 damage every 15 ticks | Mire kinds immune, others hurt |
| **Draught** | Puts out the carried torch | Lets light-shy ones in |
| **Dirt or paving** | No effect | Worms need dirt |
| **Fire barrel** | Fireball bursts it, 2 units | The same |
| **Cracked pillar** | Cover until it breaks | Stuns the Bull |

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

**What the code needs.** Today a tile is only a wall height, and the map's `floor` layer is for looks: Core ignores it. Five parts cover the whole list:

1. **Ground kinds (M).** A new map layer that Core reads, giving each tile a ground: stone, dirt, lava, water, pit, mud. The path finder asks "can this kind of creature stand here?" instead of "is it floor?". Gives lava, pits, water, dirt and flyers. **Do this first.**
2. **Timed tiles (S).** A tile that warns, strikes and rests on a fixed beat, from the tick count, so replays still match. Gives jets and spikes.
3. **Patches (M).** Things on the floor for a few seconds: web, acid, spores, a fizzing bomb.
4. **Hero conditions (S to M).** Slowed, held, torch smothered. Each must show on screen.
5. **Breakable things (M).** Barrels and pillars. The map's walls cannot change during play today, and the light shader holds its own copy.

**Drawing lava.** It should glow by itself, without using light slots: there are only 8, and one a tile is not possible. That needs a small shader change ("this pixel is lit by itself"), which would also give the Warden and Coffer the glowing eyes they lack. Check it on Android. One or two real lights a pool can light the room round it.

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

1. **Batch 1: Cinder Halls or the Roost?** I recommend Cinder Halls: no outside art, and its ground code is what the Roost's pits need.
2. **May the hero step into lava?** I recommend no: it blocks him like a wall, and jets do the damage. A burning step after a mis-tap on a phone feels unfair.
3. **Do hazards hurt monsters too?** I recommend yes, except the kinds that belong there. Luring them in is half the fun.
4. **Do a monster's bursts and bombs (Wisp, Sapper) hurt other monsters?** You put monsters fighting each other off for later. I recommend yes for these two only: it is what makes them interesting.
5. **Should anything heal the hero?** Nothing does. A level of 14 or more monsters on 30 HP probably needs it. I recommend healing from chests, which also gives chests a point.
6. **Outside CC0 packs:** may we add the KayKit skeletons, and try the Quaternius ones? I recommend yes to the first now, and to judge the second by one bat at game size.

## What was not checked

- No new monster was built, drawn or played: every number and every "forces a decision" is a judgement until you play it.
- No art pack was downloaded or opened.
- The memory, loading and time figures marked as estimates scale up what is measured.
- Nothing new was run on a phone or emulator.
