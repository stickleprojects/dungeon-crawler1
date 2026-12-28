using Game.Client;
using Game.Client.Input;
using Game.Client.Runs;
using Playtest.Session;
using Xunit;

namespace Playtest.Tests.Session;

public class PlayerInputParserTests
{
    const int Width = 100, Height = 80;

    static PlayerInput Parse(string line) => PlayerInputParser.Parse(line, Width, Height);

    /// <summary>Breaks if a pointer line loses its action or its place.</summary>
    [Theory]
    [InlineData("tap", ScriptAction.Tap)]
    [InlineData("down", ScriptAction.Down)]
    [InlineData("move", ScriptAction.Move)]
    [InlineData("up", ScriptAction.Up)]
    [InlineData("cancel", ScriptAction.Cancel)]
    public void APointerLineIsItsActionAtItsPixel(string word, ScriptAction action)
    {
        Assert.Equal(new PlayerInput.Pointer(action, 3, 4), Parse($$"""{"type":"{{word}}","x":3,"y":4}"""));
    }

    /// <summary>Breaks if a key, wait or quit line is read as something else.</summary>
    [Fact]
    public void KeyWaitAndQuitLinesAreRead()
    {
        Assert.Equal(new PlayerInput.Key(HeldKey.Torch), Parse("""{"type":"key","key":"torch"}"""));
        Assert.Equal(new PlayerInput.Key(HeldKey.Restart), Parse("""{"type":"key","key":"restart"}"""));
        Assert.Equal(new PlayerInput.Wait(30), Parse("""{"type":"wait","ticks":30}"""));
        Assert.Equal(new PlayerInput.Quit(), Parse("""{"type":"quit"}"""));
    }

    /// <summary>Breaks if bad input is accepted, or the error names something other than the wrong value.</summary>
    [Theory]
    [InlineData("tap 3 4", PlayerInputParser.Line)]
    [InlineData("[1]", PlayerInputParser.Line)]
    [InlineData("""{"x":3}""", "type")]
    [InlineData("""{"type":7}""", "type")]
    [InlineData("""{"type":"jump"}""", "type")]
    [InlineData("""{"type":"tap","y":4}""", "x")]
    [InlineData("""{"type":"tap","x":"3","y":4}""", "x")]
    [InlineData("""{"type":"tap","x":3.5,"y":4}""", "x")]
    [InlineData("""{"type":"tap","x":-1,"y":4}""", "x")]
    [InlineData("""{"type":"tap","x":100,"y":4}""", "x")]
    [InlineData("""{"type":"tap","x":3,"y":80}""", "y")]
    [InlineData("""{"type":"tap","x":3,"y":4,"z":1}""", "z")]
    [InlineData("""{"type":"tap","x":3,"x":4,"y":4}""", "x")]
    [InlineData("""{"type":"key","key":"jump"}""", "key")]
    [InlineData("""{"type":"wait","ticks":0}""", "ticks")]
    [InlineData("""{"type":"wait","ticks":1801}""", "ticks")]
    [InlineData("""{"type":"quit","ticks":1}""", "ticks")]
    public void ABadLineThrowsNamingTheWrongValue(string line, string property)
    {
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => Parse(line)).Property);
    }
}
