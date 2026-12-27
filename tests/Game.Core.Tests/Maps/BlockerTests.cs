using System;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Maps;

/// <summary>Which traits cross which blockers, and the map as each kind of creature finds it.</summary>
public class BlockerTests
{
    // Breaks if the table lets a trait cross something else, or two traits do not add up.
    [Theory]
    [InlineData(CreatureTraits.None, Blocker.None)]
    [InlineData(CreatureTraits.Flame, Blocker.Fire)]
    [InlineData(CreatureTraits.Flying, Blocker.Chasm)]
    [InlineData(CreatureTraits.Spirit, Blocker.Water)]
    [InlineData(CreatureTraits.Flame | CreatureTraits.Flying, Blocker.Fire | Blocker.Chasm)]
    public void Traits_cross_their_blockers(CreatureTraits traits, Blocker crossed) => Assert.Equal(crossed, Crossing.CrossedBy(traits));

    // Breaks if a kind gains or loses a way across.
    [Theory]
    [InlineData(EntityKind.Banshee, Blocker.Water)]
    [InlineData(EntityKind.CinderShade, Blocker.Fire)]
    [InlineData(EntityKind.HollowWarden, Blocker.None)]
    [InlineData(EntityKind.GnashingCoffer, Blocker.None)]
    public void Each_enemy_kind_crosses_what_was_agreed(EntityKind kind, Blocker crossed) =>
        Assert.Equal(crossed, Crossing.CrossedBy(TypeTables.ShapeOf(kind).Traits));

    // Tiles 0 to 3 of the row: open, fire, chasm, water.
    static readonly TileMap Row = TileMap.FromRows(".~:w");

    // Breaks if a creature can walk on a blocker it does not cross, or cannot walk on one it does.
    [Theory]
    [InlineData(Blocker.None, false, false, false)]
    [InlineData(Blocker.Fire, true, false, false)]
    [InlineData(Blocker.Chasm, false, true, false)]
    [InlineData(Blocker.Water, false, false, true)]
    [InlineData(Blocker.Fire | Blocker.Chasm, true, true, false)]
    public void Only_crossed_blockers_are_floor(Blocker crossed, bool fire, bool chasm, bool water)
    {
        var seen = Row.For(crossed);
        Assert.True(seen.IsFloor(0, 0));
        Assert.Equal(fire, seen.IsFloor(1, 0));
        Assert.Equal(chasm, seen.IsFloor(2, 0));
        Assert.Equal(water, seen.IsFloor(3, 0));
    }

    // Breaks if a blocker stops sight or shots.
    [Fact]
    public void A_blocker_does_not_break_the_line_across_it() => Assert.True(Row.LineClear(0.5f, 0.5f, 3.5f, 0.5f));

    // Breaks if the blockers array can be the wrong size and be read out of step.
    [Fact]
    public void A_blocker_array_of_the_wrong_size_is_rejected() =>
        Assert.Throws<ArgumentException>(() => new TileMap(2, 1, new float[2], new Blocker[1]));
}
