using Game.Client;
using Xunit;

namespace Playtest.Tests;

public class ToolArgumentsTests
{
    /// <summary>Breaks if the defaults (the plan's 8 ticks of delay among them) change unnoticed.</summary>
    [Fact]
    public void ASessionWithNoOptionsHasTheDefaults()
    {
        Assert.Equal(new ToolArguments(ToolCommand.Session, null, 8, 30, null, 200, null), ToolArguments.Parse(["session"]));
    }

    /// <summary>Breaks if an option is read into the wrong setting.</summary>
    [Fact]
    public void OptionsAreRead()
    {
        var arguments = ToolArguments.Parse(["scripted", "--map", "two-rooms.tmj", "--delay-ticks", "0", "--hash-interval", "5", "--out", "/o", "--max-turns", "3"]);

        Assert.Equal(new ToolArguments(ToolCommand.Scripted, "two-rooms.tmj", 0, 5, "/o", 3, null), arguments);
    }

    /// <summary>Breaks if the run folder of a replay is lost.</summary>
    [Fact]
    public void AReplayNamesItsFolder()
    {
        Assert.Equal("/runs/one", ToolArguments.Parse(["replay", "/runs/one"]).Folder);
    }

    /// <summary>Breaks if a playback is not told from a replay, or loses its folder.</summary>
    [Fact]
    public void APlaybackNamesItsFolder()
    {
        var arguments = ToolArguments.Parse(["playback", "/runs/one"]);

        Assert.Equal((ToolCommand.Playback, "/runs/one"), (arguments.Command, arguments.Folder));
    }

    /// <summary>Breaks if a bad command line runs, or the error names something else.</summary>
    [Theory]
    [InlineData(new string[0], "command")]
    [InlineData(new[] { "play" }, "command")]
    [InlineData(new[] { "replay" }, "replay")]
    [InlineData(new[] { "playback" }, "playback")]
    [InlineData(new[] { "session", "--delay-ticks", "-1" }, "delay-ticks")]
    [InlineData(new[] { "session", "--hash-interval", "0" }, "hash-interval")]
    [InlineData(new[] { "session", "--max-turns", "many" }, "max-turns")]
    [InlineData(new[] { "session", "--window", "1,1" }, "window")]
    public void ABadCommandLineThrowsNamingTheWrongValue(string[] args, string property)
    {
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => ToolArguments.Parse(args)).Property);
    }
}
