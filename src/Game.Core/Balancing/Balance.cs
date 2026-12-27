using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Core.Balancing;

/// <summary>The hero's numbers. Speed is in units a second, ranges in units.</summary>
public sealed record HeroBalance(int Hp, float Speed, float ChestRange);

/// <summary>The sword's numbers. A blow does <see cref="DamageMin"/> plus a random amount below <see cref="DamageSpread"/>.</summary>
public sealed record SwordBalance(float Range, int DamageMin, int DamageSpread, int CooldownTicks);

/// <summary>
/// The fireball's numbers: ranges and splash in units, speed in units a second along the ground. The instant cast's damage is the only
/// thing it has of its own.
/// </summary>
public sealed record FireballBalance(
    float Range, float Speed, float Splash, int DamageMin, int DamageSpread, int CooldownTicks, int WindUpTicks, int InstantDamageMin, int InstantDamageSpread);

/// <summary>The hit points a healing potion gives back, up to the hero's full health.</summary>
public sealed record HealingPotionBalance(int Heal);

/// <summary>How long a dead enemy is seen: whole for <see cref="LingerTicks"/>, then fading for <see cref="FadeTicks"/>. Looks only.</summary>
public sealed record CorpseBalance(int LingerTicks, int FadeTicks);

/// <summary>
/// The numbers a game is played with, made from a balance file. What a thing looks like and is shaped like stays in code
/// (<see cref="TypeTables"/>); how strong, fast and far it is comes from here. Immutable.
/// </summary>
public sealed class Balance
{
    readonly IReadOnlyDictionary<EntityKind, (EnemyType Type, int Hp)> _enemies;
    readonly IReadOnlyDictionary<EntityKind, Hindrances> _hindrances;

    Balance(BalanceSettings settings, Difficulty difficulty)
    {
        Difficulty = difficulty;
        var scale = DifficultyScale.From(settings, difficulty);
        SpawnPercent = scale.SpawnPercent;
        Hero = new HeroBalance(settings.Whole(BalanceKeys.HeroHp), settings.Number(BalanceKeys.HeroSpeed), settings.Number(BalanceKeys.HeroChestRange));
        var (swordMin, swordSpread) = Damage(settings, BalanceKeys.SwordDamageMin, BalanceKeys.SwordDamageMax);
        Sword = new SwordBalance(settings.Number(BalanceKeys.SwordRange), swordMin, swordSpread, settings.Whole(BalanceKeys.SwordCooldown));
        var (ballMin, ballSpread) = Damage(settings, BalanceKeys.FireballDamageMin, BalanceKeys.FireballDamageMax);
        var (instantMin, instantSpread) = Damage(settings, BalanceKeys.FireballInstantDamageMin, BalanceKeys.FireballInstantDamageMax);
        Fireball = new FireballBalance(settings.Number(BalanceKeys.FireballRange), settings.Number(BalanceKeys.FireballSpeed),
            settings.Number(BalanceKeys.FireballSplash), ballMin, ballSpread, settings.Whole(BalanceKeys.FireballCooldown), FireballWindUp(settings), instantMin, instantSpread);
        HealingPotion = new HealingPotionBalance(settings.Whole(BalanceKeys.HealingPotionHeal));
        Corpse = new CorpseBalance(settings.Whole(BalanceKeys.CorpseLinger), settings.Whole(BalanceKeys.CorpseFade));
        _enemies = TypeTables.AllEnemies.ToDictionary(type => type.Kind, type => Enemy(settings, type, scale));
        _hindrances = TypeTables.AllEnemies.Append(TypeTables.Entity(EntityKind.Hero)).ToDictionary(type => type.Kind, type => Hindered(settings, type));
        Hash = settings.Hash();
    }

    public HeroBalance Hero { get; }
    public SwordBalance Sword { get; }
    public FireballBalance Fireball { get; }
    public CorpseBalance Corpse { get; }
    public HealingPotionBalance HealingPotion { get; }

    /// <summary>The difficulty these numbers are for.</summary>
    public Difficulty Difficulty { get; }

    /// <summary>The chance, in percent, that each placed monster turns up (see <see cref="SpawnRoll"/>).</summary>
    public int SpawnPercent { get; }

    /// <summary>A fingerprint of every number in the file: runs with the same hash and <see cref="Difficulty"/> were played with the same numbers.</summary>
    public ulong Hash { get; }

    /// <summary>Reads the text of a balance file; a <see cref="BalanceFormatException"/> names what is wrong.</summary>
    /// <param name="difficulty">The difficulty to play at; null = the one the file asks for.</param>
    public static Balance Parse(string text, Difficulty? difficulty = null)
    {
        var settings = BalanceSettings.Parse(text);
        return new Balance(settings, difficulty ?? settings.DefaultDifficulty);
    }

    /// <summary>The enemy numbers of this kind; throws, naming the kind, if it is not an enemy.</summary>
    public EnemyType EnemyOf(EntityKind kind) =>
        _enemies.TryGetValue(kind, out var enemy) ? enemy.Type : throw new ArgumentOutOfRangeException(nameof(kind), kind, "not an enemy type");

    /// <summary>How much each terrain hinders this kind, by its element; throws, naming the kind, if it is no creature.</summary>
    public Hindrances HindrancesOf(EntityKind kind) => _hindrances.TryGetValue(kind, out var hindrances) ? hindrances
        : throw new ArgumentOutOfRangeException(nameof(kind), kind, "not a creature");

    static Hindrances Hindered(BalanceSettings settings, EntityType creature)
    {
        var element = (Element)settings.Whole(BalanceKeys.ElementOf(creature.Name));
        float Of(TerrainType terrain) => settings.Number(BalanceKeys.Hindrance(element, terrain));
        return new Hindrances(Fire: Of(TerrainType.Fire), Chasm: Of(TerrainType.Chasm), Water: Of(TerrainType.Water), Mud: Of(TerrainType.Mud));
    }

    public int MaxHpOf(EntityKind kind) => kind switch
    {
        EntityKind.Hero => Hero.Hp,
        EntityKind.Chest => TypeTables.ChestHp,
        _ => _enemies.TryGetValue(kind, out var enemy) ? enemy.Hp : throw new ArgumentOutOfRangeException(nameof(kind), kind, "has no hit points"),
    };

    static int FireballWindUp(BalanceSettings settings)
    {
        int windUp = settings.Whole(BalanceKeys.FireballWindUp), cooldown = settings.Whole(BalanceKeys.FireballCooldown);
        return windUp <= cooldown ? windUp
            : throw new BalanceFormatException(BalanceKeys.FireballWindUp.Name, $"{windUp} is more than {BalanceKeys.FireballCooldown.Name} ({cooldown})");
    }

    /// <summary>A file gives the least and the most; Core rolls the least plus a number below the spread.</summary>
    static (int Min, int Spread) Damage(BalanceSettings settings, BalanceKey minKey, BalanceKey maxKey)
    {
        int min = settings.Whole(minKey), max = settings.Whole(maxKey);
        if (max < min) throw new BalanceFormatException(maxKey.Name, $"{max} is less than {minKey.Name} ({min})");
        return (min, max - min + 1);
    }

    static (EnemyType Type, int Hp) Enemy(BalanceSettings settings, EntityType entity, DifficultyScale scale)
    {
        var shape = TypeTables.ShapeOf(entity.Kind);
        var keys = BalanceKeys.Enemy(entity.Name);
        var (baselineMin, baselineSpread) = Damage(settings, keys.DamageMin, keys.DamageMax);
        int damageMin = scale.Damage(baselineMin);
        int damageSpread = scale.Damage(baselineMin + baselineSpread - 1) - damageMin + 1;
        float attackRange = settings.Number(keys.AttackRange);
        // A burster attacks once, so the only time it counts down is its fuse.
        int cooldown = settings.Whole(shape.Behaviour == EnemyBehaviour.Burst ? keys.WindUp : keys.AttackCooldown);
        var type = new EnemyType(
            shape.Behaviour, scale.Speed(settings.Number(keys.Speed)), shape.FloatHeight, shape.AimHeight, settings.Number(keys.AggroRange), attackRange, attackRange,
            damageMin, damageSpread, cooldown, settings.Number(keys.Spacing), shape.WallClearance)
        {
            Solid = shape.Solid,
            WakesWhenHurt = shape.WakesWhenHurt,
        };
        type = shape.Behaviour switch
        {
            EnemyBehaviour.Melee => type with { LeashRange = attackRange * LeashFactor(settings, keys) },
            EnemyBehaviour.WindUp => type with { WindUpTicks = WindUp(settings, keys, cooldown), StrikeHalfAngle = HalfAngle(settings, keys) },
            EnemyBehaviour.KeepDistance => type with { WindUpTicks = WindUp(settings, keys, cooldown), Ball = Ball(settings, keys, shape, attackRange) },
            EnemyBehaviour.Ambush => type with
            {
                WindUpTicks = WindUp(settings, keys, cooldown),
                StrikeHalfAngle = MathF.PI, // it snaps at him wherever he has got to within reach
                Hop = new HopGait(settings.Whole(keys.HopTicks), settings.Whole(keys.RestTicks), shape.HopHeight, settings.Whole(keys.WakeTicks)),
            },
            EnemyBehaviour.Burst => type with { WindUpTicks = cooldown, BurstRadius = settings.Number(keys.BurstRadius) },
            EnemyBehaviour.HomeGround => type with
            {
                WindUpTicks = WindUp(settings, keys, cooldown),
                StrikeHalfAngle = MathF.PI, // it bites at him wherever he has got to within reach
                Home = new HomeGround(shape.HomeTerrain, scale.Speed(settings.Number(keys.HomeSpeed)),
                    settings.Whole(keys.RetreatPercent), settings.Whole(keys.HealInterval)),
            },
            _ => throw new InvalidOperationException($"enemy {entity.Kind} has unknown behaviour {shape.Behaviour}"),
        };
        return (type, scale.HitPoints(settings.Whole(keys.Hp)));
    }

    static float LeashFactor(BalanceSettings settings, EnemyKeys keys)
    {
        float factor = settings.Number(keys.LeashFactor);
        if (factor < 1f) throw new BalanceFormatException(keys.LeashFactor.Name, "must be at least 1, or it stops striking a hero it can reach");
        return factor;
    }

    static int WindUp(BalanceSettings settings, EnemyKeys keys, int cooldown)
    {
        int windUp = settings.Whole(keys.WindUp);
        // The cooldown runs from the start of the wind-up, so a longer wind-up would be cut to nothing.
        if (windUp > cooldown) throw new BalanceFormatException(keys.WindUp.Name, $"{windUp} is more than {keys.AttackCooldown.Name} ({cooldown})");
        return windUp;
    }

    static float HalfAngle(BalanceSettings settings, EnemyKeys keys)
    {
        float angle = settings.Number(keys.StrikeHalfAngle);
        if (angle > MathF.PI) throw new BalanceFormatException(keys.StrikeHalfAngle.Name, "must be at most pi (all round)");
        return angle;
    }

    static ThrownBall Ball(BalanceSettings settings, EnemyKeys keys, EnemyShape shape, float throwRange)
    {
        float near = settings.Number(keys.KeepNear), far = settings.Number(keys.KeepFar);
        if (near > far) throw new BalanceFormatException(keys.KeepNear.Name, $"{near} is more than {keys.KeepFar.Name} ({far})");
        // Farther than it can throw it would stop out of reach of its own throw.
        if (far > throwRange) throw new BalanceFormatException(keys.KeepFar.Name, $"{far} is more than {keys.AttackRange.Name} ({throwRange})");
        return new ThrownBall(shape.LaunchHeight, settings.Number(keys.BallSpeed), settings.Number(keys.BallSplash), near, far);
    }
}
