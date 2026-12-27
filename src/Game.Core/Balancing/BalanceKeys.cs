using System.Collections.Generic;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Maps;

namespace Game.Core.Balancing;

/// <summary>
/// Every setting a balance file holds, each name defined once. A name is <c>owner.stat</c>: the owner is an entity type's or an
/// item's name, an element's, <c>corpse</c>, a floor item's, or a difficulty's (<c>easy.enemy_hp_factor</c>). Which stats an enemy has follows from how it fights, so a new enemy type asks for its settings by itself.
/// </summary>
public static class BalanceKeys
{
    const string Hero = "hero", Sword = "sword", FireStaff = ItemNames.FireStaff, Corpse = "corpse", HealingPotion = ItemNames.HealingPotion;
    const string Hp = "hp", Speed = "speed", Range = "range", DamageMinStat = "damage_min", DamageMaxStat = "damage_max", Cooldown = "cooldown_ticks";

    public static readonly BalanceKey HeroHp = Whole(Hero, Hp);
    public static readonly BalanceKey HeroSpeed = Number(Hero, Speed);
    public static readonly BalanceKey HeroChestRange = Number(Hero, "chest_range");

    public static readonly BalanceKey SwordRange = Number(Sword, Range);
    public static readonly BalanceKey SwordDamageMin = FromZero(Sword, DamageMinStat);
    public static readonly BalanceKey SwordDamageMax = FromZero(Sword, DamageMaxStat);
    public static readonly BalanceKey SwordCooldown = Whole(Sword, Cooldown);

    public static readonly BalanceKey FireballRange = Number(FireStaff, Range);
    public static readonly BalanceKey FireballSpeed = Number(FireStaff, "ball_speed");
    public static readonly BalanceKey FireballSplash = Number(FireStaff, "splash");
    public static readonly BalanceKey FireballDamageMin = FromZero(FireStaff, DamageMinStat);
    public static readonly BalanceKey FireballDamageMax = FromZero(FireStaff, DamageMaxStat);
    public static readonly BalanceKey FireballCooldown = Whole(FireStaff, Cooldown);
    public static readonly BalanceKey FireballWindUp = Whole(FireStaff, "wind_up_ticks");
    public static readonly BalanceKey FireballInstantDamageMin = FromZero(FireStaff, "instant_" + DamageMinStat);
    public static readonly BalanceKey FireballInstantDamageMax = FromZero(FireStaff, "instant_" + DamageMaxStat);

    public static readonly BalanceKey HealingPotionHeal = Whole(HealingPotion, "heal");

    public static readonly BalanceKey CorpseLinger = FromZero(Corpse, "linger_ticks");
    public static readonly BalanceKey CorpseFade = Whole(Corpse, "fade_ticks");

    /// <summary>How much a terrain hinders a creature of this element.</summary>
    public static BalanceKey Hindrance(Element element, TerrainType terrain) => terrain == TerrainType.Open
        ? throw new System.ArgumentOutOfRangeException(nameof(terrain), terrain, "open floor hinders nothing")
        : Key(element.ToString().ToLowerInvariant(), terrain.ToString().ToLowerInvariant() + "_hindrance", BalanceRule.Hindrance);

    /// <summary>The element of the creature of this name (the hero or an enemy).</summary>
    public static BalanceKey ElementOf(string creatureName) => Key(creatureName, "element", BalanceRule.Element);

    /// <summary>The one setting whose value is a single word: the difficulty played when none is asked for.</summary>
    public const string DefaultDifficulty = "difficulty";

    /// <summary>The chance, in percent, that each placed monster turns up at this difficulty.</summary>
    public static BalanceKey SpawnPercent(Difficulty difficulty) => Key(difficulty.Name(), "spawn_percent", BalanceRule.Percent);

    /// <summary>The factors on the baseline's enemy numbers. Medium is the baseline, so it has none.</summary>
    public static FactorKeys Factors(Difficulty difficulty) => difficulty == Difficulty.Medium
        ? throw new System.ArgumentOutOfRangeException(nameof(difficulty), difficulty, "the baseline has no factors")
        : new FactorKeys(
            Hp: Number(difficulty.Name(), "enemy_hp_factor"),
            Damage: Number(difficulty.Name(), "enemy_damage_factor"),
            Speed: Number(difficulty.Name(), "enemy_speed_factor"));

    /// <summary>The settings of one enemy type, by its name. Only those its behaviour uses are in <see cref="EnemyKeys.All"/>.</summary>
    public static EnemyKeys Enemy(string name) => new(
        Hp: Whole(name, Hp),
        Speed: Number(name, Speed),
        AggroRange: Number(name, "aggro_range"),
        AttackRange: Number(name, "attack_range"),
        DamageMin: FromZero(name, DamageMinStat),
        DamageMax: FromZero(name, DamageMaxStat),
        AttackCooldown: Whole(name, "attack_cooldown_ticks"),
        Spacing: Number(name, "spacing"),
        LeashFactor: Number(name, "leash_factor"),
        WindUp: Whole(name, "wind_up_ticks"),
        StrikeHalfAngle: Number(name, "strike_half_angle_radians"),
        BallSpeed: Number(name, "ball_speed"),
        BallSplash: Number(name, "ball_splash"),
        KeepNear: Number(name, "keep_near"),
        KeepFar: Number(name, "keep_far"),
        HopTicks: Whole(name, "hop_ticks"),
        RestTicks: FromZero(name, "rest_ticks"),
        WakeTicks: FromZero(name, "wake_ticks"),
        BurstRadius: Number(name, "burst_radius"),
        HomeSpeed: Number(name, "home_speed"),
        RetreatPercent: Key(name, "retreat_percent", BalanceRule.Percent),
        HealInterval: Whole(name, "heal_interval_ticks"));

    /// <summary>Every setting a balance file must give. It holds these and <see cref="DefaultDifficulty"/>, and no other.</summary>
    public static IEnumerable<BalanceKey> All
    {
        get
        {
            yield return HeroHp;
            yield return HeroSpeed;
            yield return HeroChestRange;
            yield return SwordRange;
            yield return SwordDamageMin;
            yield return SwordDamageMax;
            yield return SwordCooldown;
            yield return FireballRange;
            yield return FireballSpeed;
            yield return FireballSplash;
            yield return FireballDamageMin;
            yield return FireballDamageMax;
            yield return FireballCooldown;
            yield return FireballWindUp;
            yield return FireballInstantDamageMin;
            yield return FireballInstantDamageMax;
            yield return CorpseLinger;
            yield return CorpseFade;
            yield return HealingPotionHeal;
            foreach (var difficulty in System.Enum.GetValues<Difficulty>())
            {
                yield return SpawnPercent(difficulty);
                if (difficulty == Difficulty.Medium) continue;
                var factors = Factors(difficulty);
                yield return factors.Hp;
                yield return factors.Damage;
                yield return factors.Speed;
            }
            foreach (var element in System.Enum.GetValues<Element>())
                foreach (var terrain in System.Enum.GetValues<TerrainType>())
                    if (terrain != TerrainType.Open) yield return Hindrance(element, terrain);
            yield return ElementOf(Hero);
            foreach (var type in TypeTables.AllEnemies) yield return ElementOf(type.Name);
            foreach (var type in TypeTables.AllEnemies)
                foreach (var key in Enemy(type.Name).All(TypeTables.ShapeOf(type.Kind).Behaviour)) yield return key;
        }
    }

    static BalanceKey Number(string owner, string stat) => Key(owner, stat, BalanceRule.PositiveNumber);

    static BalanceKey Whole(string owner, string stat) => Key(owner, stat, BalanceRule.PositiveWhole);

    static BalanceKey FromZero(string owner, string stat) => Key(owner, stat, BalanceRule.WholeFromZero);

    static BalanceKey Key(string owner, string stat, BalanceRule rule) => new($"{owner}.{stat}", rule);
}

/// <summary>The factors of one difficulty on every enemy's numbers.</summary>
public sealed record FactorKeys(BalanceKey Hp, BalanceKey Damage, BalanceKey Speed);

/// <summary>The settings of one enemy type. See <see cref="EnemyType"/> for what each one does.</summary>
public sealed record EnemyKeys(
    BalanceKey Hp, BalanceKey Speed, BalanceKey AggroRange, BalanceKey AttackRange, BalanceKey DamageMin, BalanceKey DamageMax,
    BalanceKey AttackCooldown, BalanceKey Spacing, BalanceKey LeashFactor, BalanceKey WindUp, BalanceKey StrikeHalfAngle,
    BalanceKey BallSpeed, BalanceKey BallSplash, BalanceKey KeepNear, BalanceKey KeepFar, BalanceKey HopTicks, BalanceKey RestTicks, BalanceKey WakeTicks,
    BalanceKey BurstRadius,
    BalanceKey HomeSpeed, BalanceKey RetreatPercent, BalanceKey HealInterval)
{
    /// <summary>The settings an enemy of this behaviour has.</summary>
    public IEnumerable<BalanceKey> All(EnemyBehaviour behaviour)
    {
        BalanceKey[] common = [Hp, Speed, AggroRange, AttackRange, DamageMin, DamageMax, Spacing];
        BalanceKey[] own = behaviour switch
        {
            EnemyBehaviour.Melee => [AttackCooldown, LeashFactor],
            EnemyBehaviour.WindUp => [AttackCooldown, WindUp, StrikeHalfAngle],
            EnemyBehaviour.KeepDistance => [AttackCooldown, WindUp, BallSpeed, BallSplash, KeepNear, KeepFar],
            EnemyBehaviour.Ambush => [AttackCooldown, WindUp, HopTicks, RestTicks, WakeTicks],
            EnemyBehaviour.Burst => [WindUp, BurstRadius], // it attacks once, so it has no time between attacks
            EnemyBehaviour.HomeGround => [AttackCooldown, WindUp, HomeSpeed, RetreatPercent, HealInterval],
            _ => throw new System.ArgumentOutOfRangeException(nameof(behaviour), behaviour, "unknown enemy behaviour"),
        };
        return [.. common, .. own];
    }
}
