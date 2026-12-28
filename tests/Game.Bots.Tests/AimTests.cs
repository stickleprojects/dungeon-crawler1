using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Xunit;

namespace Game.Bots.Tests;

public class AimTests
{
    static readonly Vec3 Target = new(5f, 0f, 7f);

    static List<Vec3> Throws(float error, ulong seed, int count = 200)
    {
        var aim = new Aim(error, new Rng(seed));
        return Enumerable.Range(0, count).Select(_ => aim.At(Target)).ToList();
    }

    // Breaks if a miss can be farther than the setting, or the error is never applied.
    [Fact]
    public void Aim_strays_by_no_more_than_its_error_and_does_stray()
    {
        var misses = Throws(error: 1f, seed: 3).Select(at => at.GroundDistanceTo(Target)).ToList();

        Assert.All(misses, miss => Assert.True(miss <= 1f, $"strayed {miss}"));
        Assert.True(misses.Max() > 0.5f, "never strayed far");
    }

    [Fact]
    public void Exact_aim_is_on_the_target() => Assert.All(Throws(error: 0f, seed: 3), at => Assert.Equal(Target, at));

    // Breaks if the error comes from anything but the seeded generator, so a game could not be replayed.
    [Fact]
    public void The_same_seed_strays_the_same_way() => Assert.Equal(Throws(1f, seed: 9), Throws(1f, seed: 9));
}
