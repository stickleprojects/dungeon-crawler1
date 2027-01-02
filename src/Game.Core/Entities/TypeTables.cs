using System;
using System.Linq;
using System.Collections.Generic;
using Game.Core.Items;
using Game.Core.Maps;

namespace Game.Core.Entities;

/// <summary>The torch has a slot of its own (<see cref="Light"/>) and takes no hand. New slots go at the end: the numbers index the equipment array.</summary>
public enum EquipSlot { Weapon, Body, Head, Light, Charm }

/// <summary>
/// A kind of entity: ids and a <see cref="Look"/> id. <see cref="Enemy"/> is the fixed part of an enemy and null for anything else;
/// its numbers come from the <see cref="Balancing.Balance"/>. <see cref="Name"/> is also an enemy's map object type, play-script word
/// and the owner of its balance settings. Core never draws; the client maps a look id to its sprite layers.
/// </summary>
public sealed record EntityType(EntityKind Kind, string Name, string Look, EnemyShape? Enemy = null);

/// <summary>
/// What is fixed about an enemy type: how it fights and its body, which the sprites are drawn to fit, so it is not for tuning.
/// Heights and the clearance are in units.
/// </summary>
public sealed record EnemyShape(EnemyBehaviour Behaviour, float FloatHeight, float AimHeight, float WallClearance)
{
    /// <summary>No other enemy moves closer to it than its spacing, and it moves no closer to them.</summary>
    public bool Solid { get; init; }
    /// <summary>Being hurt wakes it, however far off the hero is.</summary>
    public bool WakesWhenHurt { get; init; }
    /// <summary>The height its ball leaves at (<see cref="EnemyBehaviour.KeepDistance"/> only).</summary>
    public float LaunchHeight { get; init; }
    /// <summary>How high it hops (<see cref="EnemyBehaviour.Ambush"/> only).</summary>
    public float HopHeight { get; init; }
    /// <summary>The terrain it lives in (<see cref="EnemyBehaviour.HomeGround"/> only).</summary>
    public TerrainType HomeTerrain { get; init; }
}

/// <summary>How an enemy acts. A new way of fighting is a new value here with its class in Game.Core.Enemies, a case in EnemyTurns and its entry in <c>Balancing.BehaviourBalance</c>.</summary>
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

    /// <summary>
    /// Drifts to the hero, stops near him, swells for a while, then bursts and dies; it bursts too when it is killed. The burst hurts
    /// everything near it, the hero and other enemies alike.
    /// </summary>
    Burst,

    /// <summary>Fights as <see cref="WindUp"/> does, is faster on its home terrain, and when badly hurt goes back there to heal.</summary>
    HomeGround,
}

/// <summary>
/// The numbers of one enemy type, made by <see cref="Balancing.Balance"/>. Distances are in units, times in ticks, speed in units a second. <see cref="Spacing"/> is how far
/// apart enemies of the type keep; <see cref="LeashRange"/> is how far the hero can get before it stops striking and follows;
/// <see cref="AimHeight"/> is how far above its position fireballs aim; <see cref="WallClearance"/> is the room a slide or push leaves between it
/// and a wall (its radius; smaller and its sprite sinks into walls). <see cref="AttackRange"/> is the throw range of a thrower.
/// </summary>
public sealed record EnemyType(
    EnemyBehaviour Behaviour, float Speed, float FloatHeight, float AimHeight, float AggroRange, float AttackRange, float LeashRange,
    int DamageMin, int DamageSpread, int AttackCooldown, float Spacing, float WallClearance)
{
    /// <summary>Ticks of warning before the blow or the throw (<see cref="EnemyBehaviour.WindUp"/>, <see cref="EnemyBehaviour.KeepDistance"/> and <see cref="EnemyBehaviour.Burst"/>).</summary>
    public int WindUpTicks { get; init; }
    /// <summary>What it throws (<see cref="EnemyBehaviour.KeepDistance"/> only).</summary>
    public ThrownBall? Ball { get; init; }
    /// <summary>How far either side of its facing the blow lands, in radians (<see cref="EnemyBehaviour.WindUp"/> only).</summary>
    public float StrikeHalfAngle { get; init; }
    /// <summary>No other enemy moves closer to it than <see cref="Spacing"/>, and it moves no closer to them.</summary>
    public bool Solid { get; init; }
    /// <summary>How it moves in hops (<see cref="EnemyBehaviour.Ambush"/> only). <see cref="Speed"/> is its speed in the air.</summary>
    public HopGait? Hop { get; init; }
    /// <summary>Its life on its home terrain (<see cref="EnemyBehaviour.HomeGround"/> only).</summary>
    public HomeGround? Home { get; init; }
    /// <summary>Being hurt wakes it, however far off the hero is.</summary>
    public bool WakesWhenHurt { get; init; }
    /// <summary>How far its burst reaches, in units (<see cref="EnemyBehaviour.Burst"/> only).</summary>
    public float BurstRadius { get; init; }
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

/// <summary>
/// The home of a creature that lives in a terrain: on it, it moves at <see cref="Speed"/> units a second. Below <see cref="RetreatPercent"/>
/// of its hit points it goes back there, and gets one hit point back every <see cref="HealIntervalTicks"/> until it is whole.
/// </summary>
public sealed record HomeGround(TerrainType Terrain, float Speed, int RetreatPercent, int HealIntervalTicks);

/// <summary>A kind of item. <see cref="Look"/> is the client's layer id.</summary>
public sealed record ItemType(ItemId Id, string Name, string Look, EquipSlot Slot);

/// <summary>The data tables. An equipment slot with no item id (null) is empty.</summary>
public static class TypeTables
{
    /// <summary>The torch the hero carries.</summary>
    public static readonly ItemId TorchItem = ItemId.From(3);
    /// <summary>What lets a tap on a monster throw a fireball at once.</summary>
    public static readonly ItemId InstantCastItem = ItemId.From(4);

    /// <summary>A chest cannot be hurt, so any hit points above none will do.</summary>
    public const int ChestHp = 1;

    static readonly EnemyShape Banshee = new(EnemyBehaviour.Melee, GameConfig.BansheeFloatHeight, GameConfig.BansheeAimHeight, GameConfig.BansheeWallClearance)
    {
        WakesWhenHurt = true,
    };

    static readonly EnemyShape HollowWarden = new(EnemyBehaviour.WindUp, 0f, GameConfig.WardenAimHeight, GameConfig.WardenWallClearance)
    {
        Solid = true,
        WakesWhenHurt = true,
    };

    static readonly EnemyShape CinderShade = new(EnemyBehaviour.KeepDistance, GameConfig.BansheeFloatHeight, GameConfig.ShadeAimHeight, GameConfig.ShadeWallClearance)
    {
        LaunchHeight = GameConfig.ShadeLaunchHeight,
        WakesWhenHurt = true,
    };

    static readonly EnemyShape GnashingCoffer = new(EnemyBehaviour.Ambush, 0f, GameConfig.CofferAimHeight, GameConfig.CofferWallClearance)
    {
        HopHeight = GameConfig.CofferHopHeight,
        Solid = true,
        WakesWhenHurt = true,
    };

    static readonly EnemyShape EmberWisp = new(EnemyBehaviour.Burst, GameConfig.WispFloatHeight, GameConfig.WispAimHeight, GameConfig.WispWallClearance)
    {
        WakesWhenHurt = true,
    };

    static readonly EnemyShape SlagCrawler = new(EnemyBehaviour.HomeGround, 0f, GameConfig.CrawlerAimHeight, GameConfig.CrawlerWallClearance)
    {
        HomeTerrain = TerrainType.Fire,
        Solid = true,
        WakesWhenHurt = true,
    };

    static readonly EntityType[] Entities =
    {
        new(EntityKind.Hero, EntityNames.Hero, "hero"),
        new(EntityKind.Banshee, MapObjectTypes.Banshee, "banshee", Banshee),
        new(EntityKind.Chest, MapObjectTypes.Chest, "chest"),
        new(EntityKind.HollowWarden, MapObjectTypes.HollowWarden, "hollow_warden", HollowWarden),
        new(EntityKind.CinderShade, MapObjectTypes.CinderShade, "cinder_shade", CinderShade),
        new(EntityKind.GnashingCoffer, MapObjectTypes.GnashingCoffer, "gnashing_coffer", GnashingCoffer),
        new(EntityKind.EmberWisp, MapObjectTypes.EmberWisp, "ember_wisp", EmberWisp),
        new(EntityKind.SlagCrawler, MapObjectTypes.SlagCrawler, "slag_crawler", SlagCrawler),
    };

    static readonly ItemType[] Items =
    {
        new(ItemId.From(1), ItemNames.Sword, "sword", EquipSlot.Weapon),
        new(ItemId.From(2), ItemNames.FireStaff, "fire_staff", EquipSlot.Weapon),
        new(TorchItem, ItemNames.Torch, "torch", EquipSlot.Light),
        new(InstantCastItem, ItemNames.InstantCast, "instant_cast", EquipSlot.Charm),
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

    /// <summary>The fixed part of this enemy kind; throws, naming the kind, if it is not an enemy.</summary>
    public static EnemyShape ShapeOf(EntityKind kind) =>
        Entity(kind).Enemy ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "not an enemy type");

    /// <summary>The item with this id, or null for no id (an empty slot) or an unknown one.</summary>
    public static ItemType? Item(ItemId? id)
    {
        foreach (var i in Items) if (i.Id == id) return i;
        return null;
    }

    public static IReadOnlyList<ItemType> AllItems => Items;
}
