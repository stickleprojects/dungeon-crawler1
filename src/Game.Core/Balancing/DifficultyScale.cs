using System;

namespace Game.Core.Balancing;

/// <summary>
/// What a difficulty does to the baseline numbers: the share of monsters that turn up, and factors on every enemy's hit points,
/// damage and speed. The hero and his weapons are the same at every difficulty. Medium's factors are 1.
/// </summary>
internal sealed record DifficultyScale(int SpawnPercent, float HpFactor, float DamageFactor, float SpeedFactor)
{
    const float Unchanged = 1f;

    public static DifficultyScale From(BalanceSettings settings, Difficulty difficulty)
    {
        int spawnPercent = settings.Whole(BalanceKeys.SpawnPercent(difficulty));
        if (difficulty == Difficulty.Medium) return new DifficultyScale(spawnPercent, Unchanged, Unchanged, Unchanged);
        var keys = BalanceKeys.Factors(difficulty);
        return new DifficultyScale(spawnPercent, settings.Number(keys.Hp), settings.Number(keys.Damage), settings.Number(keys.Speed));
    }

    /// <summary>At least 1: an enemy with no hit points would be dead from the start.</summary>
    public int HitPoints(int baseline) => Math.Max(1, Whole(baseline * HpFactor));

    public int Damage(int baseline) => Whole(baseline * DamageFactor);

    public float Speed(float baseline) => baseline * SpeedFactor;

    /// <summary>The nearest whole number, a half going up.</summary>
    static int Whole(float value) => (int)MathF.Round(value, MidpointRounding.AwayFromZero);
}
