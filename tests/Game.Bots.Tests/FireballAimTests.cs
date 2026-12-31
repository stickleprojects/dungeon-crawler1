using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Xunit;

namespace Game.Bots.Tests;

public class FireballAimTests
{
    // Breaks if a bot that never misses is made to miss.
    [Fact]
    public void Full_accuracy_never_misses()
    {
        var aim = new FireballAim(100, 1.6f, new Rng(3));

        Assert.All(Enumerable.Range(0, 500), _ => Assert.Null(aim.RollMissPoint(Arena.At(4, 10), Arena.At(10, 10), Arena.Open(21, 21))));
    }

    // Breaks if a miss lands near enough to hurt what was aimed at, or always to one side.
    [Fact]
    public void A_miss_lands_wide_of_the_splash_to_either_side_of_the_throw()
    {
        var aim = new FireballAim(0, 1.6f, new Rng(3));
        var intended = Arena.At(10, 10);
        var map = Arena.Open(21, 21);

        var misses = Enumerable.Range(0, 200).Select(_ => aim.RollMissPoint(Arena.At(4, 10), intended, map)!.Value).ToList();

        Assert.All(misses, miss => Assert.True(miss.GroundDistanceTo(intended) > 1.6f, $"landed {miss}"));
        Assert.All(misses, miss => Assert.Equal(intended.X, miss.X, 3));
        Assert.Contains(misses, miss => miss.Z > intended.Z);
        Assert.Contains(misses, miss => miss.Z < intended.Z);
    }

    // Breaks if a miss is put outside the map, where the game refuses the order and the bot would roll again for nothing.
    [Fact]
    public void A_miss_by_the_edge_of_the_map_stays_on_it()
    {
        var aim = new FireballAim(0, 1.6f, new Rng(3));
        var map = Arena.Open(21, 21);

        var misses = Enumerable.Range(0, 100).Select(_ => aim.RollMissPoint(Arena.At(4, 0), Arena.At(10, 0), map)!.Value).ToList();

        Assert.All(misses, miss => Assert.True(map.InBounds(miss.TileX, miss.TileZ), $"landed {miss}"));
    }

    // Breaks if a monster on the hero's own spot, where the throw has no direction, gives a miss on top of it.
    [Fact]
    public void A_miss_at_the_heros_own_spot_still_lands_wide()
    {
        var aim = new FireballAim(0, 1.6f, new Rng(3));

        var miss = aim.RollMissPoint(Arena.At(10, 10), Arena.At(10, 10), Arena.Open(21, 21))!.Value;

        Assert.True(miss.GroundDistanceTo(Arena.At(10, 10)) > 1.6f, $"landed {miss}");
    }

    // Breaks if the chance is ignored or read the wrong way round: 70 percent true is about 300 misses in 1000.
    [Fact]
    public void Misses_come_as_often_as_the_accuracy_says()
    {
        var aim = new FireballAim(70, 1.6f, new Rng(3));
        var map = Arena.Open(21, 21);

        int misses = Enumerable.Range(0, 1000).Count(_ => aim.RollMissPoint(Arena.At(4, 10), Arena.At(10, 10), map).HasValue);

        Assert.InRange(misses, 250, 350);
    }

    // Breaks if the roll comes from anything but the seeded generator, so a game could not be replayed.
    [Fact]
    public void The_same_seed_rolls_the_same_way()
    {
        var map = Arena.Open(21, 21);
        var first = new FireballAim(50, 1.6f, new Rng(9));
        var second = new FireballAim(50, 1.6f, new Rng(9));

        var rolls = Enumerable.Range(0, 100).Select(_ => first.RollMissPoint(Arena.At(4, 10), Arena.At(10, 10), map)).ToList();

        Assert.Equal(rolls, Enumerable.Range(0, 100).Select(_ => second.RollMissPoint(Arena.At(4, 10), Arena.At(10, 10), map)).ToList());
    }

    // Each breaks if a bad value is taken and rolled against; the error must name it.
    [Theory]
    [InlineData(-1, 1.6f, "accuracyPercent")]
    [InlineData(101, 1.6f, "accuracyPercent")]
    [InlineData(50, -1f, "splashUnits")]
    public void A_bad_value_is_refused_by_name(int accuracyPercent, float splashUnits, string name) =>
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => new FireballAim(accuracyPercent, splashUnits, new Rng(1))).ParamName);
}
