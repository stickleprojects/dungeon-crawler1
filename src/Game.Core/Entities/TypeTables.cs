using System;
using System.Linq;
using System.Collections.Generic;
using Game.Core.Maps;

namespace Game.Core.Entities;

/// <summary>The torch has a slot of its own (<see cref="Light"/>) and takes no hand. New slots go at the end: the numbers index the equipment array.</summary>
public enum EquipSlot { Weapon, Body, Head, Light }

/// <summary>
/// A kind of entity: ids, stats and a <see cref="Look"/> id. <see cref="Enemy"/> is the row of numbers for an enemy and null for
/// anything else. <see cref="Name"/> is also an enemy's map object type and play-script word. Core never draws; the client maps a look id to its sprite layers.
/// </summary>
public sealed record EntityType(EntityKind Kind, string Name, string Look, int MaxHp, EnemyType? Enemy = null);

/// <summary>How an enemy acts. A new way of fighting is a new value here and a case in <see cref="World"/>.</summary>
public enum EnemyBehaviour
{
    /// <summary>Waits until the hero is near, walks to him and strikes at close range.</summary>
    Melee,

    /// <summary>Walks to the hero, stops, warns for a while, then strikes where it faces and stands still until it can attack again.</summary>
    WindUp,

    /// <summary>Stays some way off the hero, warns for a while, then lobs a ball of fire at the spot where he stands.</summary>
    KeepDistance,

    /// <summary>Passes for a chest until the hero comes near, tries to open it or hurts it; then hops after him and bites.</summary>
    Ambush,
}

/// <summary>
/// The numbers of one enemy type. Distances are in units, times in ticks, speed in units a second. <see cref="Spacing"/> is how far
/// apart enemies of the type keep; <see cref="LeashRange"/> is how far the hero can get before it stops striking and follows;
/// <see cref="AimHeight"/> is how far above its position fireballs aim; <see cref="WallClearance"/> is the room a slide or push leaves between it
/// and a wall (its radius; smaller and its sprite sinks into walls). <see cref="AttackRange"/> is the throw range of a thrower.
/// </summary>
public sealed record EnemyType(
    EnemyBehaviour Behaviour, float Speed, float FloatHeight, float AimHeight, float AggroRange, float AttackRange, float LeashRange,
    int DamageMin, int DamageSpread, int AttackCooldown, float Spacing, float WallClearance)
{
    /// <summary>Ticks of warning before the blow or the throw (<see cref="EnemyBehaviour.WindUp"/> and <see cref="EnemyBehaviour.KeepDistance"/>).</summary>
    public int WindUpTicks { get; init; }
    /// <summary>What it throws (<see cref="EnemyBehaviour.KeepDistance"/> only).</summary>
    public ThrownBall? Ball { get; init; }
    /// <summary>How far either side of its facing the blow lands, in radians (<see cref="EnemyBehaviour.WindUp"/> only).</summary>
    public float StrikeHalfAngle { get; init; }
    /// <summary>No other enemy moves closer to it than <see cref="Spacing"/>, and it moves no closer to them.</summary>
    public bool Solid { get; init; }
    /// <summary>How it moves in hops (<see cref="EnemyBehaviour.Ambush"/> only). <see cref="Speed"/> is its speed in the air.</summary>
    public HopGait? Hop { get; init; }
    /// <summary>Being hurt wakes it, however far off the hero is.</summary>
    public bool WakesWhenHurt { get; init; }
}

/// <summary>
/// The ball of a thrower: it leaves at <see cref="LaunchHeight"/>, flies at <see cref="Speed"/> units a second along the ground and hurts
/// within <see cref="Splash"/> units of where it lands. The thrower backs away from a hero nearer than <see cref="KeepNear"/> and follows
/// one farther than <see cref="KeepFar"/>.
/// </summary>
public sealed record ThrownBall(float LaunchHeight, float Speed, float Splash, float KeepNear, float KeepFar);

/// <summary>
/// A hop of <see cref="AirTicks"/> that reaches <see cref="Height"/> units, then <see cref="RestTicks"/> on the ground.
/// It takes <see cref="WakeTicks"/> to wake before the first one.
/// </summary>
public sealed record HopGait(int AirTicks, int RestTicks, float Height, int WakeTicks);

/// <summary>A kind of item. <see cref="Look"/> is the client's layer id; the stats are Core's.</summary>
public sealed record ItemType(int Id, string Name, string Look, EquipSlot Slot, int Damage);

/// <summary>The data tables. Item id 0 means "nothing equipped".</summary>
public static class TypeTables
{
    public const int NoItem = 0;
    /// <summary>The torch the hero carries.</summary>
    public const int TorchItem = 3;

    /// <summary>A melee enemy keeps striking until the hero is this many times its attack range away, so that it does not flicker between the two.</summary>
    const float LeashFactor = 1.25f;

    static readonly EnemyType Banshee = new(
        EnemyBehaviour.Melee, GameConfig.BansheeSpeed, GameConfig.BansheeFloatHeight, GameConfig.BansheeAimHeight,
        GameConfig.BansheeAggroRange, GameConfig.BansheeAttackRange, GameConfig.BansheeAttackRange * LeashFactor,
        GameConfig.BansheeDamageMin, GameConfig.BansheeDamageSpread, GameConfig.BansheeAttackCooldown, GameConfig.BansheeSpacing, GameConfig.BansheeWallClearance)
    {
        WakesWhenHurt = true,
    };

    static readonly EnemyType HollowWarden = new(
        EnemyBehaviour.WindUp, GameConfig.WardenSpeed, 0f, GameConfig.WardenAimHeight,
        GameConfig.WardenAggroRange, GameConfig.WardenAttackRange, GameConfig.WardenAttackRange,
        GameConfig.WardenDamageMin, GameConfig.WardenDamageSpread, GameConfig.WardenAttackCooldown, GameConfig.WardenSpacing, GameConfig.WardenWallClearance)
    {
        WindUpTicks = GameConfig.WardenWindUp,
        StrikeHalfAngle = GameConfig.WardenStrikeHalfAngle,
        Solid = true,
        WakesWhenHurt = true,
    };

    static readonly EnemyType CinderShade = new(
        EnemyBehaviour.KeepDistance, GameConfig.ShadeSpeed, GameConfig.BansheeFloatHeight, GameConfig.ShadeAimHeight,
        GameConfig.ShadeAggroRange, GameConfig.ShadeThrowRange, GameConfig.ShadeThrowRange,
        GameConfig.ShadeDamageMin, GameConfig.ShadeDamageSpread, GameConfig.ShadeAttackCooldown, GameConfig.ShadeSpacing, GameConfig.ShadeWallClearance)
    {
        WindUpTicks = GameConfig.ShadeGatherTicks,
        Ball = new ThrownBall(GameConfig.ShadeLaunchHeight, GameConfig.ShadeBallSpeed, GameConfig.ShadeSplash, GameConfig.ShadeKeepNear, GameConfig.ShadeKeepFar),
        WakesWhenHurt = true,
    };

    static readonly EnemyType GnashingCoffer = new(
        EnemyBehaviour.Ambush, GameConfig.CofferHopSpeed, 0f, GameConfig.CofferAimHeight,
        GameConfig.CofferWakeRange, GameConfig.CofferBiteRange, GameConfig.CofferBiteRange,
        GameConfig.CofferDamageMin, GameConfig.CofferDamageSpread, GameConfig.CofferAttackCooldown, GameConfig.CofferSpacing, GameConfig.CofferWallClearance)
    {
        WindUpTicks = GameConfig.CofferGapeTicks,
        StrikeHalfAngle = MathF.PI, // it snaps at him wherever he has got to within reach
        Hop = new HopGait(GameConfig.CofferHopTicks, GameConfig.CofferRestTicks, GameConfig.CofferHopHeight, GameConfig.CofferWakeTicks),
        Solid = true,
        WakesWhenHurt = true,
    };

    static readonly EntityType[] Entities =
    {
        new(EntityKind.Hero, "hero", "hero", GameConfig.HeroHp),
        new(EntityKind.Banshee, MapObjectTypes.Banshee, "banshee", GameConfig.BansheeHp, Banshee),
        new(EntityKind.Chest, "chest", "chest", 1),
        new(EntityKind.HollowWarden, MapObjectTypes.HollowWarden, "hollow_warden", GameConfig.WardenHp, HollowWarden),
        new(EntityKind.CinderShade, MapObjectTypes.CinderShade, "cinder_shade", GameConfig.ShadeHp, CinderShade),
        new(EntityKind.GnashingCoffer, MapObjectTypes.GnashingCoffer, "gnashing_coffer", GameConfig.CofferHp, GnashingCoffer),
    };

    static readonly ItemType[] Items =
    {
        new(1, "sword", "sword", EquipSlot.Weapon, GameConfig.MeleeDamageMin),
        new(2, "fire_staff", "fire_staff", EquipSlot.Weapon, GameConfig.FireballDamageMin),
        new(TorchItem, "torch", "torch", EquipSlot.Light, 0),
    };

    public static EntityType Entity(EntityKind kind) => Entities[(int)kind];

    /// <summary>Every entity type, in <see cref="EntityKind"/> order.</summary>
    public static IReadOnlyList<EntityType> AllEntities => Entities;

    /// <summary>The kinds that are enemies.</summary>
    public static IEnumerable<EntityType> AllEnemies => Entities.Where(e => e.Enemy != null);

    public static bool IsEnemy(EntityKind kind) => Entity(kind).Enemy != null;

    /// <summary>The enemy type of this name (a map object type); false for anything that is not an enemy's name.</summary>
    public static bool TryEnemyNamed(string name, out EntityKind kind)
    {
        foreach (var e in Entities)
            if (e.Enemy != null && e.Name == name) { kind = e.Kind; return true; }
        kind = default;
        return false;
    }

    /// <summary>The enemy numbers of this kind; throws, naming the kind, if it is not an enemy.</summary>
    public static EnemyType EnemyOf(EntityKind kind) =>
        Entity(kind).Enemy ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "not an enemy type");

    /// <summary>The item with this id, or null for <see cref="NoItem"/> or an unknown id.</summary>
    public static ItemType? Item(int id)
    {
        foreach (var i in Items) if (i.Id == id) return i;
        return null;
    }

    public static IReadOnlyList<ItemType> AllItems => Items;
}
