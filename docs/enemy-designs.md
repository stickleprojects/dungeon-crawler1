# Three new enemies: designs to choose from

25 Dec 2026. Design only: nothing here is in the game, and **every number for a new enemy is a starting proposal** for Kieron to change. Names and designs are our own. The models are ones already in this repo: KayKit Knight, sword and dungeon chest (CC0, licence files in `assets/`) and our banshee.

| | In one line | New for the player | Code effort |
|---|---|---|---|
| **Hollow Warden** (suggested first) | Empty walking armour with a huge blade | Step out of the swing | Smallest: walks, swings, dies |
| **Cinder Shade** | Ghost of embers that throws fire from a distance | Dodge the shot, then close in | Middle: enemy fireballs, keeping its distance |
| **Gnashing Coffer** | A chest that bites | Is that chest safe? | Largest: it is a chest, then an enemy |

The Warden comes first because it needs only what every new enemy needs (see "What must become data first"), plus a wind-up before the blow, which the other two use as well.

![Line-up](enemy-designs/line-up.png)

How to read the pictures: the large figures are lit nearly white, to judge shape and colour. The strips use the exporter's real pixel size, the game's own floor tiles and a copy of the main lighting steps with today's tuned values. They have no cast shadows, so they are close to the game but are not screenshots.

## Numbers side by side

30 ticks are one second. Distances are in units (1 = one floor tile). Ticks between attacks include the warning. The hero and banshee columns are today's values from `src/Game.Core/GameConfig.cs`.

| | Hero | Banshee | Hollow Warden | Gnashing Coffer | Cinder Shade |
|---|---|---|---|---|---|
| Hit points | 30 | 12 | **36** | **16** | **8** |
| Speed, units a second | 4.0 | 2.2 | **1.4** | **3.0** (in hops) | **2.6** |
| Damage | sword 3 to 5, fireball 6 to 9 | 2 to 4 | **7 to 10** | **4 to 6** | **3 to 5**, splash 0.8 |
| Attack range | sword 1.3, fireball 9 | 1.2 | **1.6** | **1.1** | **7**, stays 4 to 6 away |
| Ticks between attacks | sword 12, fireball 45 | 40 | **75** | **45** | **75** |
| Warning before the blow, ticks | none | none | **18** | **9** | **20**, then the ball's flight |
| Notices the hero at | - | 6 | **6** | **1.5** | **7** |
| Overlap | - | soft (planned) | **never** | **never** | **soft, like the banshee** |
| Average damage a second to a hero who stands still | - | 2.3 | **3.4** | **3.3** | **1.6** |
| Sword hits to kill, on average | - | 3 | **9** | **4** | **2** |
| Fireballs to kill, on average | - | 2 | **5** | **2 or 3** | **1 or 2** |

The banshee already kills a hero who stands still in about 13 seconds, and `ROADMAP.md` lists that as a balance question. These numbers assume the banshee stays as it is.

## Hollow Warden

![Hollow Warden](enemy-designs/hollow-warden.png)

**Look.** The Knight without head and cape: a black hollow with two pale green lights under a smaller helmet, on a body 2.15 units tall (the hero is 1.8). The armour is tarnished green-grey against the hero's dark blue, and nothing on it is red. The blade is the hero's sword made about 1.8 times as long: the whole figure is bigger, and the blade 1.35 times bigger again.

**Behaviour**
1. *Idle:* stands with the blade ready until the hero is within 6 units, or until it is hurt.
2. *Approach:* walks straight for the hero. It is slow enough to walk away from.
3. *Wind-up:* within 1.6 units it stops, fixes its facing and lifts the blade for 18 ticks.
4. *Strike:* hits the hero only if he is still within 1.6 units and in front of it.
5. *Recover:* stands still for the rest of the 75 ticks, then approaches again.
6. *Dead:* the lights go out and it falls.

Being hit shows the hurt pose but does not interrupt a wind-up. Otherwise the sword, at one hit every 12 ticks, would stop it from ever striking.

**How the player reads and beats it.** Big, slow, blade up means move. Step back during the wind-up, then go in while it recovers. Fireballs work too, but killing it takes five of them, 6 seconds from first to last. In that time it walks 8 units, so the player has to give ground. Several Wardens block a corridor, because they never overlap.

**Art still missing**
- The exported sheets: idle, walk, attack, hurt and die, in 8 directions. All five come from animations we have.
- The blade needs a wider frame than the hero's 60 by 50 pixels: the poses here fill about 68 by 47, and a whole swing will need more.
- The sword must be attached at the right angle, which the exporter does not do today (see "The hero's sword and his cast").
- A glow for the eyes. The game has no glowing pixels on characters today; without that, the eyes are plain light pixels that dim in the dark.

**Code it needs beyond the shared work:** a wind-up and a recover state with their own times, a strike that checks range and facing when it lands, and hard separation (being built on `feat/enemy-separation`).

## Gnashing Coffer

![Gnashing Coffer](enemy-designs/gnashing-coffer.png)

**Look.** Shut, it is exactly the dungeon chest. Awake, it has spikes for teeth and two yellow eyes in the gap, and it swells: chests are drawn at the room's scale and characters 1.27 times bigger, so it goes from 0.85 to about 1.1 units wide.

**Behaviour**
1. *Disguised:* a chest in every way: same picture, same tap area, no health bar. Now and then the lid lifts a little and drops (the "tell").
2. *Wake:* when the hero comes within 1.5 units, tries to open it, or hurts it. The lid flies up for 15 ticks, and it cannot bite yet.
3. *Hop:* chases in short hops, 0.4 units high, with a short rest between them.
4. *Bite:* within 1.1 units it gapes for 9 ticks, then snaps shut on the hero.
5. *Dead:* the lid falls open and it stays as an empty, open chest.

It does not go back to sleep. The hero opens chests from 1.3 units, so with a wake distance of 1.5 he always wakes it before he can open it. Below 1.3, it would wake only when he opens it, which is a nastier surprise.

**How the player reads and beats it.** Watch a chest before walking up to it: a real one never moves its lid. A fireball at the floor beside a chest tests it safely. Once awake, it is quick but weak: four sword hits.

At the game's size the tell changes only a few pixels, as the strip shows, so it depends on the movement. If players miss it, let the eyes show in the gap for a moment.

**Art still missing**
- All of its animations. The chest has no skeleton, so the poses here are set by the script: lid angle, height and tilt. The game version needs these as frame sequences, made the same way.
- The teeth are simple spikes. They almost vanish at the game's size, where the eyes and the open lid do the work.
- The exporter handles a chest as a still prop. It needs an animated prop kind.

**Code it needs beyond the shared work:** one entity that counts as a chest until it wakes and as an enemy after. Today a chest and an enemy are different kinds everywhere (tap areas, orders, fireball splash, drawing), and a chest cannot be hurt. It also needs hopping movement, and its own map object type so that a designer can place it.

## Cinder Shade

![Cinder Shade](enemy-designs/cinder-shade.png)

**Look.** The banshee's shape with new colours: charcoal at the head, glowing embers at the hem, pale eyes. A ball of fire grows in its hands before each throw. Dead, it is burnt out to dark red.

**Behaviour**
1. *Idle:* floats until the hero is within 7 units, or until it is hurt.
2. *Keep distance:* backs away when he is nearer than 4 units and comes closer when he is farther than 6 or behind a wall.
3. *Gather:* with a clear shot it stops, and the ball grows for 20 ticks.
4. *Throw:* lobs the ball at the spot where the hero stands at that moment. The ball flies at 6 units a second (the hero's flies at 9) and splashes 0.8 units.
5. *Dead:* falls and burns out.

**How the player reads and beats it.** The growing ball is the warning, and it aims at a spot rather than following. From 5 units there are about 1.5 seconds between the first glow and the landing, so a hero who keeps moving is not hit. It is slower than he is and backs into walls and corners: chase it and two or three sword hits finish it. Walls stop its shots as they stop his.

**Art still missing**
- Nothing new to model. The colours are made in the design script and must move into the exporter as a recolour step.
- **It needs its own colour settings in the game.** The banshee is drawn with all colour removed (`banshee_sat` is 0, `src/Game.Client/Tuning/Tune.cs:49`), so with today's code this recolour would come out white.
- The dying pose is the banshee's fall. Crumbling to ash would suit it better.

**Code it needs beyond the shared work:** fireballs with an owner. Today every fireball belongs to the hero and hurts only banshees (`src/Game.Core/World.cs:268`). It also needs movement that keeps a distance. Each ball in flight takes one of the 8 light slots, so several Shades compete with the torches.

## What must become data first

Checked by searching the code at `032c0b2`; Core paths and lines brought up to date after the namespace move (25 Dec 2026). Paths are under `src/` unless they start with `data/` or `tools/`.

| What is fixed to the banshee | Where | Becomes |
|---|---|---|
| The list of kinds, and "not hero, not chest" meaning banshee | `Game.Core/Entities/Entity.cs:6`, `:48` | An "is an enemy" answer from the type table |
| Speed, ranges, damage, cooldown, float and aim height | `Game.Core/GameConfig.cs:23-34` | Columns of an enemy row; only hit points are in `Entities/TypeTables.cs:26` today |
| World setup takes a list of banshees | `Game.Core/World.cs:12`, `:45-51` | A list of enemies, each with kind and position |
| Who can be attacked, splashed and killed | `Game.Core/World.cs:121`, `:268`, `:397` | "Is an enemy" |
| Behaviour: one method, one set of states | `Game.Core/World.cs:290`, `:358-385` | A behaviour per type: melee, keep distance, ambush |
| Path refresh while chasing | `Game.Core/World.cs:427` | "Is an enemy" |
| Aim height of a fireball at an enemy | `Game.Core/World.cs:235`, `Game.Client/Rendering/OverlayPainter.cs:108` | A value on the type |
| The attack event's name | `Game.Core/WorldEvent.cs:6`, `Game.Core/World.cs:379`, `Game.Client/Rendering/Anim.cs:57` | "Enemy attack", plus one for the wind-up |
| Map object type and map loading | `Game.Core/Maps/MapObjectTypes.cs:8-11`, `Game.Core/Maps/LoadedMap.cs:23`, `Game.Core/Maps/MapRules.cs:29`, `tools/tiled/tileset.json:15`, `data/levels/dungeon-objects.tsx:5` | One object type per enemy, looked up in the type table |
| "Nearest enemy" for test drivers | `Game.Core/Driver.cs:43` | "Is an enemy" |
| Sprite sheets: one set for the hero, one for the banshee | `Game.Client/Rendering/Sheets.cs:49`, `:82`, `:103`, `Anim.cs:79` | Sheets by `look` id, which the type table already has |
| Every non-hero rests in "float" | `Game.Client/Rendering/Anim.cs:109` | Resting and walking animation per look |
| Colour settings: two slots, hero and banshee | `Game.Client/Rendering/LitShaderParameters.cs:15-17`, `:106`, `FramePainter.cs:57-58`, `:389`, `DrawListBuilder.cs:146`, `data/content/Lit.fx:48-50`, `:102-103`, `Game.Client/Tuning/TuneNames.cs:35-47` | One slot per look. The slot is chosen by an alpha value in the normal picture, so this is a shader change: check it on Android |
| Body size for taps and for script targets | `Game.Client/Rendering/SceneMetrics.cs:18-19`, `Game.Client/Input/PlayController.cs:178-182`, `:352` | Width and height on the look |
| Shadow size: everything but a chest is the hero's size | `Game.Client/Rendering/ShadowCasters.cs:25`, `:31` | A value on the look |
| Health bar: first living banshee, labelled "BANSHEE" | `Game.Client/Rendering/Hud.cs:53`, `:151-168` | The enemy being fought, by name |
| Camera lean and the old camera's focus | `Game.Client/Cameras/CameraFollow.cs:41`, `:53` | "Is an enemy" |
| Stress run, fixed scene, run records, play scripts | `Game.Client/Diagnostics/Stress.cs:96`, `:128`, `:143`, `MeasuredRunInfo.cs:21`, `Game.Client/Commands/FixedScene.cs:20`, `:23`, `Game.Client/Input/PlayScriptParser.cs:72` | "Is an enemy"; scripts name each type |

Suggested order, one PR each: (1) Core data and "is an enemy", with no change in play; (2) client sheets, sizes and health bar by look; (3) shader colour slots; (4) the Hollow Warden.

## The hero's sword and his cast

Two faults in the hero's present sprites came up while making these pictures. Neither is fixed here.

**The sword is a quarter turn off.** `attach` in `tools/sprites/export_sprites.py` gives the sword no turn of its own, but Blender's importer has already tipped the blade from the model's y axis to z. In the model's rest pose the hand points forward and the blade points up. So the blade is at the wrong angle in every hero animation. In the two-handed chop tested for the Warden, the tip never came down at all until this was corrected; the hero's own one-handed stroke was not measured. The Warden pictures use the corrected angle. The fix is a few lines, plus a new export of all the hero's sheets and new screenshot baselines.

**The cast looks like a sword swing, because it nearly is one.** The game plays `Throw`, a 1.4 second overarm throw with the sword still in the throwing hand. The fireball leaves on the first tick, but the arm comes forward about 0.7 seconds later.

![Hero cast options](enemy-designs/hero-cast-options.png)

| Action (same CC0 pack, `reference/KayKit_Character_Animations_1.1`) | Length | Hand at its farthest | Verdict |
|---|---|---|---|
| `Throw` (today) | 1.4 s | after 0.8 s | Big swing, long after the ball has gone |
| `Ranged_Magic_Shoot` | 0.9 s | after 0.3 s | **Suggested:** a short push, soon after the ball leaves |
| `Ranged_Magic_Raise` | 2.1 s | 0.4 to 1.5 s | Clear, but longer than the 1.5 s between fireballs |
| `Ranged_Magic_Spellcasting` | 0.7 s | throughout | A loop with the arm already out; it would snap in and out |

Suggested: `Ranged_Magic_Shoot` with the sword hidden. The gesture is small at the game's size, but nothing in it reads as a sword stroke. The sword would vanish and come back with each cast; hiding it for as long as the fireball is selected would avoid that, at the cost of a second set of hero sheets.

## Questions for Kieron

1. Is the Warden first, and are these three the right ones?
2. Warden: is the blade the right size? A shorter one also saves texture space.
3. Coffer: wake when he comes near (1.5 units, suggested), or only when he opens it?
4. Coffer: does it leave a reward when it dies? Suggested: yes, or chests only become less worth opening.
5. Shade: do its fireballs hurt other enemies? Suggested: no, to begin with.
6. Should being hurt wake an enemy? Today a banshee shot from beyond 6 units stays idle. These designs assume yes for the new ones.
7. Hero: fix the sword's angle and change the cast to `Ranged_Magic_Shoot` with the sword hidden, in one new export?

## Making the pictures again

```
blender -b --python tools/sprites/enemy_designs.py -- --out build/enemy-designs
python3 tools/sprites/enemy_design_sheets.py --cells build/enemy-designs --out docs/enemy-designs
```

The first script renders the poses with the exporter's camera, passes, grade and outline (Blender 5.3; about two minutes). The second lights them and lays out the sheets (Pillow and numpy; uses the DejaVu Sans font). Colours, sizes and poses are named values at the top of each enemy's class in the first script; the proposed colour settings are in the second.
