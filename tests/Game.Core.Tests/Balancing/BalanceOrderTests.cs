using System.IO;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Xunit;
using static Game.Core.Tests.Balancing.BalanceText;

namespace Game.Core.Tests.Balancing;

/// <summary>
/// The order a balance file's settings are asked for and checked in, which decides which of several faults is named, and the
/// fingerprint of its numbers, which results record.
/// </summary>
public class BalanceOrderTests
{
    static readonly string[] CommonStats = ["hp", "speed", "aggro_range", "attack_range", "damage_min", "damage_max", "spacing"];

    static EnemyKeys Keys(EntityKind kind) => BalanceKeys.Enemy(TypeTables.Entity(kind).Name);

    static string WrongProperty(string text) => Assert.Throws<BalanceFormatException>(() => Balance.Parse(text)).Property;

    // Breaks if a behaviour asks for another setting, drops one, or asks in another order: the first missing setting named would change.
    [Theory]
    [InlineData(EnemyBehaviour.Melee, "attack_cooldown_ticks,leash_factor")]
    [InlineData(EnemyBehaviour.WindUp, "attack_cooldown_ticks,wind_up_ticks,strike_half_angle_radians")]
    [InlineData(EnemyBehaviour.KeepDistance, "attack_cooldown_ticks,wind_up_ticks,ball_speed,ball_splash,keep_near,keep_far")]
    [InlineData(EnemyBehaviour.Ambush, "attack_cooldown_ticks,wind_up_ticks,hop_ticks,rest_ticks,wake_ticks")]
    [InlineData(EnemyBehaviour.Burst, "wind_up_ticks,burst_radius")]
    [InlineData(EnemyBehaviour.HomeGround, "attack_cooldown_ticks,wind_up_ticks,home_speed,retreat_percent,heal_interval_ticks")]
    public void Each_behaviour_has_its_settings_in_order(EnemyBehaviour behaviour, string ownStats)
    {
        const string owner = "any";
        var expected = CommonStats.Concat(ownStats.Split(',')).Select(stat => $"{owner}.{stat}");
        Assert.Equal(expected, BalanceKeys.Enemy(owner).All(behaviour).Select(key => key.Name));
    }

    // Breaks if an unknown behaviour is given no settings instead of being refused.
    [Fact]
    public void An_unknown_behaviour_has_no_settings_and_is_named()
    {
        var unknown = (EnemyBehaviour)int.MaxValue;
        var error = Assert.Throws<System.ArgumentOutOfRangeException>(() => BalanceKeys.Enemy("any").All(unknown).ToList());
        Assert.Equal(unknown, error.ActualValue);
    }

    // Breaks if the strike angle is checked before the wind-up.
    [Fact]
    public void A_late_wind_up_is_named_before_a_wide_strike()
    {
        var warden = Keys(EntityKind.HollowWarden);
        Assert.Equal(warden.WindUp.Name, WrongProperty(With((warden.WindUp, 2f), (warden.StrikeHalfAngle, 4f))));
    }

    // Breaks if a thrower's distances are checked before its wind-up.
    [Fact]
    public void A_late_wind_up_is_named_before_a_throwers_distances()
    {
        var shade = Keys(EntityKind.CinderShade);
        Assert.Equal(shade.WindUp.Name, WrongProperty(With((shade.WindUp, 2f), (shade.KeepNear, 2f))));
    }

    // Breaks if the reach of the throw is checked before the two distances against each other.
    [Fact]
    public void A_thrower_with_crossed_distances_is_named_before_one_out_of_reach()
    {
        var shade = Keys(EntityKind.CinderShade);
        Assert.Equal(shade.KeepNear.Name, WrongProperty(With((shade.KeepNear, 3f), (shade.KeepFar, 2f))));
    }

    // Breaks if what a behaviour reads is checked before the damage every enemy has.
    [Fact]
    public void Crossed_damage_is_named_before_a_behaviours_own_fault()
    {
        var banshee = Keys(EntityKind.Banshee);
        Assert.Equal(banshee.DamageMax.Name, WrongProperty(With((banshee.DamageMin, 3f), (banshee.LeashFactor, 0.5f))));
    }

    // Breaks if the fingerprint of the same file changes: new results could not be compared with old ones.
    [Fact]
    public void The_pinned_balance_keeps_its_fingerprint()
    {
        using var stream = typeof(BalanceOrderTests).Assembly.GetManifestResourceStream("levels/pinned-balance.cfg")
            ?? throw new FileNotFoundException("no embedded resource 'levels/pinned-balance.cfg'");
        using var reader = new StreamReader(stream);
        Assert.Equal(PinnedHash, Balance.Parse(reader.ReadToEnd()).Hash);
    }

    const ulong PinnedHash = 6929518386006575017UL;
}
