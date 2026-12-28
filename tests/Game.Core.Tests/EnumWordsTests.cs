using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests;

public class EnumWordsTests
{
    // Breaks if the word is no longer the name in lower case: balance files and tilesets write these words.
    [Theory]
    [InlineData(TerrainType.Chasm, "chasm")]
    [InlineData(TerrainType.Fire, "fire")]
    public void A_value_is_written_as_its_name_in_lower_case(TerrainType terrain, string word) => Assert.Equal(word, terrain.Word());
}
