using System;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Core.Balancing;

/// <summary>What a behaviour's numbers are made from: the file's values, the enemy's setting names, its fixed shape and the difficulty.</summary>
internal readonly record struct EnemyReading(BalanceSettings Settings, EnemyKeys Keys, EnemyShape Shape, DifficultyScale Scale);

/// <summary>
/// What one way of fighting reads from a balance file: its own settings, in the order they are asked for, and how they complete an
/// enemy's numbers. A new <see cref="EnemyBehaviour"/> has one entry here.
/// </summary>
/// <param name="Keys">Its settings, beside those every enemy has.</param>
/// <param name="Complete">Adds its own numbers to those every enemy has; a <see cref="BalanceFormatException"/> names a bad one.</param>
internal sealed record BehaviourBalance(Func<EnemyKeys, BalanceKey[]> Keys, Func<EnemyType, EnemyReading, EnemyType> Complete)
{
    /// <summary>The setting that gives the time between its attacks.</summary>
    public Func<EnemyKeys, BalanceKey> Cooldown { get; init; } = keys => keys.AttackCooldown;

    static readonly BehaviourBalance Melee = new(
        keys => [keys.AttackCooldown, keys.LeashFactor],
        (type, read) => type with { LeashRange = type.AttackRange * LeashFactor(read) });

    static readonly BehaviourBalance WindUp = new(
        keys => [keys.AttackCooldown, keys.WindUp, keys.StrikeHalfAngle],
        (type, read) => type with { WindUpTicks = WindUpTicks(type, read), StrikeHalfAngle = HalfAngle(read) });

    static readonly BehaviourBalance KeepDistance = new(
        keys => [keys.AttackCooldown, keys.WindUp, keys.BallSpeed, keys.BallSplash, keys.KeepNear, keys.KeepFar],
        (type, read) => type with { WindUpTicks = WindUpTicks(type, read), Ball = Ball(type, read) });

    static readonly BehaviourBalance Ambush = new(
        keys => [keys.AttackCooldown, keys.WindUp, keys.HopTicks, keys.RestTicks, keys.WakeTicks],
        (type, read) => type with
        {
            WindUpTicks = WindUpTicks(type, read),
            StrikeHalfAngle = MathF.PI, // it snaps at him wherever he has got to within reach
            Hop = new HopGait(read.Settings.Whole(read.Keys.HopTicks), read.Settings.Whole(read.Keys.RestTicks), read.Shape.HopHeight,
                read.Settings.Whole(read.Keys.WakeTicks)),
        });

    // It attacks once, so it has no time between attacks: the only time it counts down is its fuse.
    static readonly BehaviourBalance Burst = new(
        keys => [keys.WindUp, keys.BurstRadius],
        (type, read) => type with { WindUpTicks = type.AttackCooldown, BurstRadius = read.Settings.Number(read.Keys.BurstRadius) })
    {
        Cooldown = keys => keys.WindUp,
    };

    static readonly BehaviourBalance HomeGround = new(
        keys => [keys.AttackCooldown, keys.WindUp, keys.HomeSpeed, keys.RetreatPercent, keys.HealInterval],
        (type, read) => type with
        {
            WindUpTicks = WindUpTicks(type, read),
            StrikeHalfAngle = MathF.PI, // it bites at him wherever he has got to within reach
            Home = new HomeGround(read.Shape.HomeTerrain, read.Scale.Speed(read.Settings.Number(read.Keys.HomeSpeed)),
                read.Settings.Whole(read.Keys.RetreatPercent), read.Settings.Whole(read.Keys.HealInterval)),
        });

    /// <summary>The definition of this behaviour; a behaviour with none does not compile, and a number that names no behaviour throws.</summary>
    public static BehaviourBalance Of(EnemyBehaviour behaviour) =>
        !Enum.IsDefined(behaviour) ? throw new ArgumentOutOfRangeException(nameof(behaviour), behaviour, "unknown enemy behaviour") : behaviour switch
        {
            EnemyBehaviour.Melee => Melee,
            EnemyBehaviour.WindUp => WindUp,
            EnemyBehaviour.KeepDistance => KeepDistance,
            EnemyBehaviour.Ambush => Ambush,
            EnemyBehaviour.Burst => Burst,
            EnemyBehaviour.HomeGround => HomeGround,
        };

    static float LeashFactor(EnemyReading read)
    {
        float factor = read.Settings.Number(read.Keys.LeashFactor);
        if (factor < 1f) throw new BalanceFormatException(read.Keys.LeashFactor.Name, "must be at least 1, or it stops striking a hero it can reach");
        return factor;
    }

    static int WindUpTicks(EnemyType type, EnemyReading read)
    {
        int windUp = read.Settings.Whole(read.Keys.WindUp);
        // The cooldown runs from the start of the wind-up, so a longer wind-up would be cut to nothing.
        if (windUp > type.AttackCooldown) throw new BalanceFormatException(read.Keys.WindUp.Name, $"{windUp} is more than {read.Keys.AttackCooldown.Name} ({type.AttackCooldown})");
        return windUp;
    }

    static float HalfAngle(EnemyReading read)
    {
        float angle = read.Settings.Number(read.Keys.StrikeHalfAngle);
        if (angle > MathF.PI) throw new BalanceFormatException(read.Keys.StrikeHalfAngle.Name, "must be at most pi (all round)");
        return angle;
    }

    static ThrownBall Ball(EnemyType type, EnemyReading read)
    {
        var (settings, keys, shape, _) = read;
        float near = settings.Number(keys.KeepNear), far = settings.Number(keys.KeepFar);
        if (near > far) throw new BalanceFormatException(keys.KeepNear.Name, $"{near} is more than {keys.KeepFar.Name} ({far})");
        // Farther than it can throw it would stop out of reach of its own throw.
        if (far > type.AttackRange) throw new BalanceFormatException(keys.KeepFar.Name, $"{far} is more than {keys.AttackRange.Name} ({type.AttackRange})");
        return new ThrownBall(shape.LaunchHeight, settings.Number(keys.BallSpeed), settings.Number(keys.BallSplash), near, far);
    }
}
