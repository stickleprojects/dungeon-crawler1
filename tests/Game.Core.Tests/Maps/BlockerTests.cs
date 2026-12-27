using System;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;
using static Game.Core.Tests.Balancing.BalanceText;

namespace Game.Core.Tests.Maps;

/// <summary>Which traits cross which blockers, and the map as each kind of creature finds it.</summary>
public class BlockerTests
{
    static readonly string Banshee = TypeTables.Entity(EntityKind.Banshee).Name;

    // Breaks if the shipped file gives a kind a way across that was not agreed, or takes one away.
    [Theory]
    [InlineData(EntityKind.Banshee, Blocker.Water)]
    [InlineData(EntityKind.CinderShade, Blocker.Fire)]
    [InlineData(EntityKind.HollowWarden, Blocker.None)]
    [InlineData(EntityKind.GnashingCoffer, Blocker.None)]
    [InlineData(EntityKind.Hero, Blocker.None)]
    public void Each_kind_crosses_what_was_agreed(EntityKind kind, Blocker crossed) => Assert.Equal(crossed, TestBalance.Shipped.CrossedBy(kind));

    static string Word(Element element) => element.ToString().ToLowerInvariant();

    // Breaks if the shipped table gives an element a way across that was not agreed. Each element is tried on the banshee.
    [Theory]
    [InlineData(Element.Earth, Blocker.None)]
    [InlineData(Element.Air, Blocker.Water | Blocker.Fire | Blocker.Chasm)]
    [InlineData(Element.Fire, Blocker.Fire)]
    [InlineData(Element.Water, Blocker.Water)]
    [InlineData(Element.Spirit, Blocker.Water)]
    public void Each_element_crosses_what_was_agreed(Element element, Blocker crossed)
    {
        var key = BalanceKeys.ElementOf(Banshee);
        string text = string.Join("\n", TestBalance.Text.Split('\n').Select(line => line.StartsWith(key.Name + " ", StringComparison.Ordinal) ? Line(key.Name, Word(element)) : line));
        Assert.Equal(crossed, Balance.Parse(text).CrossedBy(EntityKind.Banshee));
    }

    // Breaks if the table is in code: the file's words must decide, for the hero too.
    [Fact]
    public void A_kind_crosses_what_the_files_table_says_of_its_element()
    {
        var balance = Balance.Parse(WithText(
            (BalanceKeys.ElementOf(TypeTables.Entity(EntityKind.Hero).Name), Word(Element.Fire)), (BalanceKeys.Crosses(Element.Fire), "chasm, water")));
        Assert.Equal(Blocker.Chasm | Blocker.Water, balance.CrossedBy(EntityKind.Hero));
        Assert.Equal(Blocker.None, balance.CrossedBy(EntityKind.HollowWarden));
    }

    // Breaks if a misspelt blocker or element is read as none or as the first element.
    [Fact]
    public void An_unknown_blocker_or_element_word_is_named()
    {
        static string Wrong(BalanceKey key) => Assert.Throws<BalanceFormatException>(() => Balance.Parse(WithText((key, "mud")))).Property;
        var crosses = BalanceKeys.Crosses(Element.Fire);
        var element = BalanceKeys.ElementOf(Banshee);
        Assert.Equal(crosses.Name, Wrong(crosses));
        Assert.Equal(element.Name, Wrong(element));
    }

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
