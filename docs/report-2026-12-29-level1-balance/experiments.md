# Level 1 balance: experiments (29 Dec 2026)

Data for the report; it draws no conclusions. All figures are win percentages. Every run is `tools/BalanceCheck` as of commit 12e8f58.

**The shipped bots have a fault that changes these figures.** A refused `OpenChest` (a Coffer that woke as the hero walked up) puts the Coffer in `LetBe`, and `Fighter` leaves everything in `LetBe` unattacked for 150 ticks. Verified in `LetBe.cs`, `Fighter.cs` and `Errands.cs`. Everything below marked **fix1** ran a scratch copy with chest refusals kept in a table of their own. No bot change is committed; the patch is at the end. `applied.md` and `diagnostics.md` in this folder are the unfixed bots; `diagnostics-fix1.md` is fix1.

"Old" numbers are hero hit points 30 and potion 10; "new" are 36 and 12, tried on this branch and dropped on 30 Dec; the shipped file has the old numbers.

## The bot fault: old and new numbers, with and without fix1

1000 games a cell, seeds 20001 to 21000. Easy / medium / hard.

| Bot | old, no fix | old, fix1 | new, no fix | new, fix1 |
|---|---|---|---|---|
| beginner | not run | 1.9 / 0.0 / 0.0 | 8.1 / 0.0 / 0.0 | 8.2 / 0.0 / 0.0 |
| regular | 95.9 / 35.1 / 0.0 | 99.8 / 70.7 / 0.0 | 98.7 / 69.4 / 0.0 | 100.0 / 96.0 / 0.3 |
| expert | 100.0 / 99.7 / 65.0 | 100.0 / 99.9 / 83.1 | 100.0 / 99.9 / 83.3 | 100.0 / 99.9 / 94.3 |
| sword_only | not run | 80.3 / 20.1 / 0.0 | 88.0 / 12.6 / 0.0 | 88.3 / 41.8 / 0.0 |
| fireball_only | not run | 67.9 / 9.2 / 0.0 | 74.4 / 14.4 / 0.0 | 83.1 / 22.7 / 0.0 |

## Other bot behaviour, on top of fix1 (new numbers)

1000 games a cell, seeds 20001 to 21000.

| Variant | easy | medium | hard |
|---|---|---|---|
| Regular, fix1 only | 100.0 | 96.0 | 0.3 |
| Regular, reaction 5 ticks (shipped bot: 10) | 100.0 | 99.7 | 51.6 |
| Regular, reaction 15 ticks | 99.4 | 79.7 | 0.0 |
| Regular, aimed throws released on the monster (`Attack(id)`) | 100.0 | 99.6 | 67.5 |
| Regular, taps the instant cast from sword reach to 4 units | 99.0 | 94.6 | 16.3 |
| Beginner, fix1 only | 8.2 | 0.0 | 0.0 |
| Beginner, fix1 and no hunting | 74.1 | 1.8 | 0.0 |

Releasing on the monster: fireballs that hurt nothing fall from about 15 to about 1 a game (medium). The shipped Regular sends no `InstantCast` at all (no such row in its commands); with the tap rule it sends 16 a game on medium.

## Ablations: one setting at a time (fix1, new numbers)

500 games a cell, seeds 1 to 500. A "-" cell was not run. Compare with the fix1 rows above (those are on other seeds: about 2 points of noise either way).

| Change | easy | medium | hard |
|---|---|---|---|
| Regular: aim error 0 | 100.0 | 99.8 | 66.4 |
| Regular: dodge 95% | 99.8 | 98.4 | 10.4 |
| Regular: potion at 100% health | 100.0 | 74.6 | - |
| Regular: potion at 0% | 97.0 | 25.4 | - |
| Regular: hunts all it sees | 78.0 | 4.2 | - |
| Beginner: reaction 10 ticks | 43.0 | 0.6 | - |
| Beginner: aim error 0.4 | 3.2 | 0.0 | - |
| Beginner: dodge 65% | 10.6 | 0.0 | - |
| Beginner: no weapon swap wait | 33.6 | 0.2 | - |
| Beginner: potion at 50% | 6.4 | 0.0 | - |
| Expert: no throws from spots | - | - | 77.4 |
| Expert: no cover | - | - | 55.6 |
| Expert: no crowd leading | - | - | 92.8 |
| Expert: none of those three | - | - | 96.4 |
| Expert: reaction 10 ticks | - | - | 3.2 |
| Expert: aim error 0.4 | - | - | 18.4 |
| Expert: dodge 65% | - | - | 53.8 |
| Sword only: reaction 5 ticks | 98.2 | 72.2 | - |
| Sword only: dodge 95% | 88.4 | 49.2 | - |
| Sword only: potion at 100% | 97.6 | 39.2 | - |
| Fireball only: reaction 5 ticks | 99.8 | 71.6 | - |
| Fireball only: aim error 0 | 99.6 | 86.0 | - |
| Fireball only: potion at 100% | 81.6 | 26.4 | - |
| Fireball only: releases on the monster | 99.6 | 86.0 | - |

## Spawn percent and hard factors, shipped map (fix1, new numbers)

500 games a cell, seeds 1 to 500. Shipped: easy spawns 60% with factors hp 0.8, damage 0.75, speed 0.9; medium 80%; hard 100% with 1.25, 1.25, 1.1.

| Change | Regular medium |
|---|---|
| medium spawn 80% (shipped) | 96.0 |
| medium spawn 90% | 94.4 |
| medium spawn 100% | 92.4 |

| Hard | Regular | Expert |
|---|---|---|
| factors 1.0 (hp, damage, speed) | 92.4 | 100.0 |
| factors 1.1 | 45.4 | 99.6 |
| shipped factors, spawn 80% | 8.4 | 99.2 |
| shipped 1.25 / 1.25 / 1.1 (seeds 20001 on) | 0.3 | 94.3 |

## More monsters placed (fix1)

Variants of `level-1.tmj` with 3, 6, 9 or 15 extra monsters (not shipped; 18 enemies are placed today). All extras are subject to `spawn_percent`. 500 games a cell, seeds 1 to 500. +0 rows are the shipped map; their fix1 cells are the 1000-game runs on seeds 20001 on. Medium factors are all 1.0, so "medium 100%" and "hard 1.0 Regular" are the same game and agree.

### New numbers (36, 12)

| Extra | easy (60%) | medium 80% (shipped) | medium 100% | hard 1.0 Reg | hard 1.0 Exp | hard 1.1 Reg | hard 1.1 Exp | hard shipped Reg | hard shipped Exp |
|---|---|---|---|---|---|---|---|---|---|
| +0 | 100.0 | 96.0 | 92.4 | 92.4 | 100.0 | 45.4 | 99.6 | 0.3 | 94.3 |
| +3 | 99.6 | 77.2 | 51.8 | 51.8 | 98.0 | 17.2 | 98.6 | 0.0 | 75.0 |
| +6 | 98.8 | 66.0 | 30.8 | 30.8 | 98.2 | 2.8 | 98.2 | 0.0 | 59.4 |
| +9 | 95.2 | 45.4 | 10.2 | 10.2 | 100.0 | 0.0 | 98.8 | 0.0 | 70.0 |
| +15 | 89.2 | 10.0 | 0.0 | 0.0 | 94.0 | - | - | 0.0 | 17.2 |

### Old numbers (30, 10)

| Extra | easy (60%) | medium 80% (shipped) | medium 80%, seeds 1 to 500 | medium 100% | hard shipped Reg | hard shipped Exp |
|---|---|---|---|---|---|---|
| +0 | 99.8 | 70.7 | 74.0 | 50.8 | 0.0 | 83.1 |
| +3 | 98.4 | 40.6 | - | 17.2 | 0.0 | 59.8 |
| +6 | 96.0 | 25.8 | - | 2.8 | 0.0 | 41.0 |
| +9 | 88.2 | 11.8 | - | 0.2 | 0.0 | 48.8 |
| +15 | 64.4 | 0.6 | - | 0.0 | 0.0 | 6.2 |

## Easy: spawn percent and factors, shipped map (fix1, new numbers)

Regular, 500 games, seeds 1 to 500.

| spawn % | hp | damage | speed | easy win % |
|---|---|---|---|---|
| 60 | 0.8 | 0.75 | 0.9 (shipped) | 100.0 |
| 80 | 0.8 | 0.75 | 0.9 | 99.6 |
| 60 | 0.96 | 0.9 | 1.0 | 99.4 |
| 60 | 1.0 | 1.0 | 1.0 | 97.2 |
| 80 | 0.8 | 0.9 | 1.0 | 99.4 |
| 80 | 0.96 | 0.9 | 1.0 | 99.0 |
| 80 | 1.0 | 1.0 | 1.0 | 96.2 |

Hit points and damage are rounded to whole numbers, so nearby factors can give the same monsters.

Old numbers on seeds 1 to 100, to compare with the separate bot review (99 / 82 / 0): `check-old-seeds1` gave 99.0 / 82.0 / 0.0.

## Commands

A cell is one run, from the repo root:

```
~/.local/bin/heavy tools/BalanceCheck/run.sh --games N --first-seed S --jobs 4 \
    --bots BOT --difficulties DIFF [--bot-settings key=value,...] [--balance FILE] [--map FILE] \
    --limits LOOSE --out OUT.md [--diagnostics OUT-why.md]
```

- `LOOSE` is a copy of `tools/BalanceCheck/limits.cfg` with `max_changed_settings 99`, `max_change_percent 100` and wider `range` lines, so that experiments are not refused: `sed -E 's/^max_changed_settings .*/max_changed_settings 99/; s/^max_change_percent .*/max_change_percent 100/; s/^range ((easy|medium|hard)\.spawn_percent) .*/range \1 0 100/; s/^range ((easy|hard)\.enemy_[a-z_]+) .*/range \1 0.1 3/' tools/BalanceCheck/limits.cfg > LOOSE`.
- `--balance FILE` is a copy of `data/levels/balance.cfg` with the settings named in the table changed. Old numbers are `git show 8930ed0:data/levels/balance.cfg`.
- fix1 and the two other bot variants need the patch below applied to a scratch copy, run with `BOT_WHATIF=fix1`, `fix1,follow` or `fix1,instant`.

The extra monsters, as (kind, tile x, tile z); variant +N takes the first N:

```python
import json, sys, shutil, pathlib
src = pathlib.Path(sys.argv[1]); out = pathlib.Path(sys.argv[2])
# (kind, tile x, tile z): added in this order; variant +N takes the first N
EXTRA = [("banshee",32,5), ("banshee",32,15), ("cinder_shade",20,26),
         ("banshee",21,5), ("banshee",7,17), ("banshee",7,24),
         ("cinder_shade",36,18), ("banshee",31,23), ("banshee",23,13),
         ("banshee",31,3), ("banshee",18,23), ("cinder_shade",5,18),
         ("banshee",33,13), ("banshee",9,24), ("banshee",17,7)]
m = json.loads((src/"level-1.tmj").read_text())
walls = next(l for l in m["layers"] if l["name"]=="walls")["data"]
layer = next(l for l in m["layers"] if l["type"]=="objectgroup")
taken = {(int(o["x"])//10, int(o["y"])//10) for o in layer["objects"]}
for kind,x,z in EXTRA:
    assert walls[z*m["width"]+x]==0 and (x,z) not in taken, (kind,x,z)
templates = {o["type"]: o for o in layer["objects"]}
for n in (3,6,9,15):
    v = json.loads(json.dumps(m)); objs = next(l for l in v["layers"] if l["type"]=="objectgroup")["objects"]
    for i,(kind,x,z) in enumerate(EXTRA[:n]):
        o = dict(templates[kind]); o.pop("properties", None)
        o.update(id=100+i, x=x*10+5, y=z*10+5); objs.append(o)
    v["nextobjectid"]=200
    (out/f"level-1-plus{n}.tmj").write_text(json.dumps(v, indent=1))
```

Run as `python3 -I make_maps.py data/levels OUTDIR`, with the `.tsx` and `.png` files of `data/levels` copied to `OUTDIR`.

## The scratch bot patch (not committed to the bots)

```diff
--- src/Game.Bots/Errands.cs
+++ src/Game.Bots/Errands.cs
@@ -32,7 +32,7 @@
             if (monster != null) return Walk(self, TileMap.CentreOf(monster.Pos.TileX, monster.Pos.TileZ), map);
         }
 
-        var chest = ByWalk(self, map, memory.ShutChests.Where(c => !letBe.Holds(c.Id, self.Tick)), c => c.Pos).FirstOrDefault();
+        var chest = ByWalk(self, map, memory.ShutChests.Where(c => !letBe.HoldsChest(c.Id, self.Tick)), c => c.Pos).FirstOrDefault();
         if (chest != null)
         {
             if (!ScreenView.Shows(self.Pos, chest.Pos)) return Walk(self, chest.Pos, map);
--- src/Game.Bots/Fighter.cs
+++ src/Game.Bots/Fighter.cs
@@ -15,6 +15,8 @@
     const float NearUnits = 2.5f;
     /// <summary>As near as this, a monster is fought even round a corner.</summary>
     const float ClosestUnits = 2f;
+    /// <summary>Scratch: how far a tap-cast is used with the instant cast.</summary>
+    const float TapUnits = 4f;
     /// <summary>So many together are a crowd, and one who leads crowds backs off to this distance while his staff is not ready.</summary>
     const int CrowdSize = 3;
     const float CrowdKeptOffUnits = 4f;
@@ -34,6 +36,7 @@
         if (crowd && self.Cooldown > 0 && distance < CrowdKeptOffUnits && StepBack(self, nearest.Pos, map) is Choice back) return back;
 
         var wanted = WeaponFor(self, distance, crowd && self.Cooldown == 0);
+        if (Taps(self, nearest)) wanted = WeaponKind.Fireball;
         if (wanted != self.Weapon && MaySwap(self.Tick))
         {
             _swappedAt = self.Tick;
@@ -57,6 +60,14 @@
         _ => self.HasFireStaff && (distance > NearUnits || throwIntoCrowd) ? WeaponKind.Fireball : WeaponKind.Melee,
     };
 
+    /// <summary>Scratch: between sword reach and TapUnits, an awake monster is tapped with the instant cast.</summary>
+    bool Taps(Self self, SeenMonster target)
+    {
+        float distance = target.Pos.GroundDistanceTo(self.Pos);
+        return WhatIf.Instant && settings.Weapons == BotWeapons.Both && self.HasFireStaff && self.HasInstantCast && !target.Still
+            && distance > balance.Sword.Range && distance <= TapUnits;
+    }
+
     bool MaySwap(int tick) => _swappedAt is not int at || tick - at >= settings.SwapWaitTicks;
 
     static Choice Swing(Self self, SeenMonster target) =>
@@ -68,11 +79,12 @@
         bool near = nearest.Pos.GroundDistanceTo(self.Pos) <= NearUnits;
         if (self.Cooldown > 0) return near && StepBack(self, nearest.Pos, map) is Choice back ? back : Choice.Wait;
         if (self.Order is CommandOrder.Attack or CommandOrder.InstantCast) return Choice.Wait; // the order given is not yet carried out
-        if (near && self.HasInstantCast) return new Choice(new InstantCast(nearest.Id));
+        if ((near || Taps(self, nearest)) && self.HasInstantCast) return new Choice(new InstantCast(nearest.Id));
 
         var target = crowd ? ThickOf(targets) : nearest;
         var at = aim.At(new Vec3(target.Pos.X, 0f, target.Pos.Z));
-        bool exact = settings.AimError <= 0f;
+        bool exact = WhatIf.Follow || settings.AimError <= 0f;
+        if (WhatIf.Follow) at = new Vec3(target.Pos.X, 0f, target.Pos.Z);
         float height = exact ? target.Pos.Y + balance.EnemyOf(target.Kind).AimHeight : 0f;
         if (!Lands(map, self.Pos, new Vec3(at.X, height, at.Z))) return WalkTo(self, target.Pos, map);
         return new Choice(exact ? new Attack(target.Id) : new Attack(at));
--- src/Game.Bots/LetBe.cs
+++ src/Game.Bots/LetBe.cs
@@ -10,6 +10,7 @@
     const int Ticks = 5 * GameConfig.TickRate;
 
     readonly Dictionary<int, int> _until = new();
+    readonly Dictionary<int, int> _chestUntil = new();
 
     public void Refused(Command command, int tick)
     {
@@ -20,8 +21,10 @@
             OpenChest open => open.ChestId,
             _ => null,
         };
-        if (target is int id) _until[id] = tick + Ticks;
+        if (target is int id) (WhatIf.Fix1 && command is OpenChest ? _chestUntil : _until)[id] = tick + Ticks;
     }
 
+    public bool HoldsChest(int id, int tick) => WhatIf.Fix1 ? _chestUntil.TryGetValue(id, out int held) && tick < held : Holds(id, tick);
+
     public bool Holds(int id, int tick) => _until.TryGetValue(id, out int until) && tick < until;
 }
--- src/Game.Bots/WhatIf.cs
+++ src/Game.Bots/WhatIf.cs
@@ -0,0 +1,17 @@
+using System;
+using System.Linq;
+
+namespace Game.Bots;
+
+/// <summary>Scratch experiment switches, BOT_WHATIF=fix1,follow,instant. Never committed.</summary>
+internal static class WhatIf
+{
+    static readonly string[] On = (Environment.GetEnvironmentVariable("BOT_WHATIF") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
+    public static readonly bool Fix1 = Has("fix1"), Follow = Has("follow"), Instant = Has("instant");
+    static bool Has(string name) => On.Contains(name);
+    static WhatIf()
+    {
+        foreach (var name in On)
+            if (name is not ("fix1" or "follow" or "instant")) throw new ArgumentException($"unknown switch {name}");
+    }
+}
```
