using Game.Client.Maps;
using Game.Client.Menu;
using Xunit;

namespace Game.Client.Tests.Menu;

public sealed class LevelChoiceTests
{
    // Breaks if a button reads otherwise than its map's name.
    [Theory]
    [InlineData("level-1.tmj", "LEVEL 1")]
    [InlineData("cinder-halls.tmj", "CINDER HALLS")]
    [InlineData("lava_room.tmj", "LAVA ROOM")]
    public void The_button_text_is_the_file_name_in_words(string mapFileName, string expected)
    {
        var choice = new LevelChoice(mapFileName, 1);
        Assert.Equal((mapFileName, expected), (choice.MapFileName, choice.ButtonText));
    }

    // Breaks if a name the font cannot write reaches the screen with letters missing, or the error does not say which line.
    [Theory]
    [InlineData("caf\u00e9.tmj")]
    [InlineData("level#1.tmj")]
    [InlineData(".tmj")]
    public void A_name_the_font_cannot_write_is_refused_naming_it_and_its_line(string mapFileName)
    {
        const int lineNumber = 4;
        var error = Assert.Throws<LevelListFormatException>(() => new LevelChoice(mapFileName, lineNumber));
        Assert.Equal((mapFileName, lineNumber), (error.MapFileName, error.LineNumber));
    }
}
