using System;
using System.Linq;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Maps;

public class FloorTerrainWordTests
{
    static readonly (TerrainType Terrain, string Word)[] _expectedTerrainWords =
    [
        (TerrainType.Open, "open"), (TerrainType.Fire, "fire"), (TerrainType.Chasm, "chasm"), (TerrainType.Water, "water"), (TerrainType.Mud, "mud"),
    ];

    // Breaks if a terrain's word changes (tilesets, balance files and messages use it), or a new terrain has no word.
    [Fact]
    public void Every_terrain_has_its_written_word() =>
        Assert.Equal(_expectedTerrainWords, Enum.GetValues<TerrainType>().Select(terrain => (terrain, terrain.Name())));

    // Breaks if a value that is no terrain is written out as something instead of being refused.
    [Fact]
    public void An_unknown_terrain_has_no_word()
    {
        var unknown = (TerrainType)Enum.GetValues<TerrainType>().Length;
        Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => unknown.Name()).ActualValue);
    }

    // Breaks if a tileset's terrain word is read as another terrain, or no longer read.
    [Fact]
    public void Each_hindering_terrain_is_read_from_its_word() =>
        Assert.All(_expectedTerrainWords.Where(pair => pair.Terrain != TerrainType.Open), pair =>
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

    // Breaks if the refusal of a wrong terrain word lists other words or another order than it always has.
    [Fact]
    public void The_terrain_choices_read_as_before() => Assert.Equal("fire, chasm, water, mud", TerrainTypes.Choices);
}
