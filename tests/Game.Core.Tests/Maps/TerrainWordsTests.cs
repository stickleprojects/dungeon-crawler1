using System;
using System.Linq;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Maps;

public class TerrainWordsTests
{
    static readonly (TerrainType Terrain, string Word)[] _terrainWords =
    [
        (TerrainType.Open, "open"), (TerrainType.Fire, "fire"), (TerrainType.Chasm, "chasm"), (TerrainType.Water, "water"), (TerrainType.Mud, "mud"),
    ];

    static readonly (Element Element, string Word)[] _elementWords =
    [
        (Element.Earth, "earth"), (Element.Air, "air"), (Element.Fire, "fire"), (Element.Water, "water"), (Element.Spirit, "spirit"),
    ];

    // Breaks if a terrain's word changes (tilesets, balance files and messages use it), or a new terrain has no word.
    [Fact]
    public void Every_terrain_has_its_written_word() =>
        Assert.Equal(_terrainWords, Enum.GetValues<TerrainType>().Select(terrain => (terrain, terrain.Name())));

    // Breaks if an element's word changes (the balance file's keys and values use it), or a new element has no word.
    [Fact]
    public void Every_element_has_its_written_word() =>
        Assert.Equal(_elementWords, Enum.GetValues<Element>().Select(element => (element, element.Name())));

    // Breaks if a value that is no terrain is written out as something instead of being refused.
    [Fact]
    public void An_unknown_terrain_has_no_word()
    {
        var unknown = (TerrainType)Enum.GetValues<TerrainType>().Length;
        Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => unknown.Name()).ActualValue);
    }

    // Breaks if a value that is no element is written out as something instead of being refused.
    [Fact]
    public void An_unknown_element_has_no_word()
    {
        var unknown = (Element)Enum.GetValues<Element>().Length;
        Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => unknown.Name()).ActualValue);
    }

    // Breaks if a tileset's terrain word is read as another terrain, or no longer read.
    [Fact]
    public void Each_hindering_terrain_is_read_from_its_word() =>
        Assert.All(_terrainWords.Where(pair => pair.Terrain != TerrainType.Open), pair =>
        {
            Assert.True(TerrainTypes.TryParse(pair.Word, out var terrain));
            Assert.Equal(pair.Terrain, terrain);
        });

    // Breaks if "open" (the lack of a terrain), another case, a number or nothing starts to be taken for a terrain.
    [Theory]
    [InlineData("open")]
    [InlineData("Fire")]
    [InlineData("1")]
    [InlineData(null)]
    public void Other_text_is_no_terrain(string? word) => Assert.False(TerrainTypes.TryParse(word, out _));

    // Breaks if a balance file's element word is read as another element, or no longer read.
    [Fact]
    public void Each_element_is_read_from_its_word() =>
        Assert.All(_elementWords, pair =>
        {
            Assert.True(Elements.TryParse(pair.Word, out var element));
            Assert.Equal(pair.Element, element);
        });

    // Breaks if another case, a number or nothing starts to be taken for an element.
    [Theory]
    [InlineData("Water")]
    [InlineData("1")]
    [InlineData(null)]
    public void Other_text_is_no_element(string? word) => Assert.False(Elements.TryParse(word, out _));

    // Breaks if the refusal of a wrong terrain word lists other words or another order than it always has.
    [Fact]
    public void The_terrain_choices_read_as_before() => Assert.Equal("fire, chasm, water, mud", TerrainTypes.Choices);

    // Breaks if the refusal of a wrong element word lists other words or another order than it always has.
    [Fact]
    public void The_element_choices_read_as_before() => Assert.Equal("earth, air, fire, water, spirit", Elements.Choices);
}
