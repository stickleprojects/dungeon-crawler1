using System;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Tests.Balancing.BalanceText;

namespace Game.Core.Tests.Maps;

/// <summary>How much terrain hinders each creature, and the map as each of them finds it.</summary>
public class HindranceTests
{
    static readonly string Banshee = TypeTables.Entity(EntityKind.Banshee).Name;

    static string Word(Element element) => element.ToString().ToLowerInvariant();

    // The shipped balance with the banshee made of another element.
    static Balance ShippedWithBanshee(Element element)
    {
        var key = BalanceKeys.ElementOf(Banshee);
        return Balance.Parse(string.Join("\n", TestBalance.Text.Split('\n').Select(line => line.StartsWith(key.Name + " ", StringComparison.Ordinal) ? Line(key.Name, Word(element)) : line)));
    }

    // Breaks if the shipped table gives an element another hindrance than was agreed (mud's are first choices).
    [Theory]
    [InlineData(Element.Earth, 1, 1, 1, 0.5f)]
    [InlineData(Element.Air, 0, 0, 0, 0)]
    [InlineData(Element.Fire, 0, 1, 1, 0.5f)]
    [InlineData(Element.Water, 1, 1, 0, 0)]
    [InlineData(Element.Spirit, 1, 1, 0, 0)]
    public void Each_element_is_hindered_as_agreed(Element element, float fire, float chasm, float water, float mud) =>
        Assert.Equal(new Hindrances(fire, chasm, water, mud), ShippedWithBanshee(element).HindrancesOf(EntityKind.Banshee));

    // Breaks if the shipped file makes a kind of another element than was agreed.
    [Theory]
    [InlineData(EntityKind.Hero, Element.Earth)]
    [InlineData(EntityKind.Banshee, Element.Spirit)]
    [InlineData(EntityKind.CinderShade, Element.Fire)]
    [InlineData(EntityKind.HollowWarden, Element.Earth)]
    [InlineData(EntityKind.GnashingCoffer, Element.Earth)]
    [InlineData(EntityKind.EmberWisp, Element.Fire)]
    [InlineData(EntityKind.SlagCrawler, Element.Fire)]
    public void Each_kind_is_of_the_agreed_element(EntityKind kind, Element element) =>
        Assert.Equal(ShippedWithBanshee(element).HindrancesOf(EntityKind.Banshee), TestBalance.Shipped.HindrancesOf(kind));

    // Breaks if the table or the hero's element is in code: the file's words and numbers must decide.
    [Fact]
    public void A_kind_is_hindered_as_the_file_says_of_its_element()
    {
        var balance = Balance.Parse(WithText(
            (BalanceKeys.ElementOf(TypeTables.Entity(EntityKind.Hero).Name), Word(Element.Fire)),
            (BalanceKeys.Hindrance(Element.Fire, TerrainType.Chasm), "0.25"), (BalanceKeys.Hindrance(Element.Fire, TerrainType.Water), "1")));
        Assert.Equal(new Hindrances(Chasm: 0.25f, Water: 1f), balance.HindrancesOf(EntityKind.Hero));
        Assert.Equal(default, balance.HindrancesOf(EntityKind.HollowWarden));
    }

    // Breaks if a hindrance outside 0 to 1, or one that is no number, is taken: a negative one would speed a body up.
    [Theory]
    [InlineData("-0.1")]
    [InlineData("1.5")]
    [InlineData("slow")]
    [InlineData(null)]
    public void A_bad_or_missing_hindrance_is_named(string? value)
    {
        var key = BalanceKeys.Hindrance(Element.Earth, TerrainType.Mud);
        Assert.Equal(key.Name, Assert.Throws<BalanceFormatException>(() => Balance.Parse(WithText((key, value)))).Property);
    }

    // Breaks if a misspelt element is read as the first one.
    [Fact]
    public void An_unknown_element_word_is_named()
    {
        var key = BalanceKeys.ElementOf(Banshee);
        Assert.Equal(key.Name, Assert.Throws<BalanceFormatException>(() => Balance.Parse(WithText((key, "wood")))).Property);
    }

    // Tiles 0 to 4 of the row: open, fire, chasm, water, mud.
    static readonly TileMap Row = TileMap.FromRows(".~:wu");

    // Breaks if a tile that bars stays floor, or one that does not is turned into a wall.
    [Fact]
    public void Only_a_hindrance_of_one_takes_the_floor_away()
    {
        var seen = Row.For(new Hindrances(Fire: 1f, Water: 0.99f, Mud: 0.5f));
        Assert.Equal(new[] { true, false, true, true, true }, Enumerable.Range(0, Row.Width).Select(x => seen.IsFloor(x, 0)));
        Assert.Equal(new[] { 0.99f, 0.5f }, new[] { seen.HindranceAt(3, 0), seen.HindranceAt(4, 0) });
    }

    // Breaks if terrain stops sight or shots.
    [Fact]
    public void A_barring_tile_does_not_break_the_line_across_it() => Assert.True(Row.LineClear(0.5f, 0.5f, 4.5f, 0.5f));

    // Breaks if the terrain array can be the wrong size and be read out of step.
    [Fact]
    public void A_terrain_array_of_the_wrong_size_is_rejected() =>
        Assert.Throws<ArgumentException>(() => new TileMap(2, 1, new float[2], new TerrainType[1]));
}
