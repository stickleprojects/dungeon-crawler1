using Game.Core.Balancing;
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

    /// <summary>Breaks if an AI run is left without a turn or cost limit, or takes the scripted player's longer one.</summary>
    [Fact]
    public void AnAiRunIsLimitedUnlessToldOtherwise()
    {
        var arguments = ToolArguments.Parse(["ai"]);

        Assert.Equal((ToolCommand.Ai, ToolArguments.DefaultAiMaxTurns, ToolArguments.DefaultMaxCostUsd, ToolArguments.DefaultModel),
            (arguments.Command, arguments.MaxTurns, arguments.MaxCostUsd, arguments.Model));
    }

    /// <summary>Breaks if the AI run's own options are lost.</summary>
    [Fact]
    public void AnAiRunTakesItsModelAndCostLimit()
    {
        var arguments = ToolArguments.Parse(["ai", "--model", "sonnet", "--max-cost-usd", "0.5"]);

        Assert.Equal(("sonnet", 0.5), (arguments.Model, arguments.MaxCostUsd));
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
    /// <summary>Breaks if a review is left without a cost limit, or is done by the model that plays.</summary>
    [Fact]
    public void AReviewNamesItsFolderAndUsesTheStrongerModel()
    {
        var arguments = ToolArguments.Parse(["review", "/runs/one"]);

        Assert.Equal((ToolCommand.Review, "/runs/one", ToolArguments.DefaultReviewModel, ToolArguments.DefaultReviewMaxCostUsd),
            (arguments.Command, arguments.Folder, arguments.Model, arguments.MaxCostUsd));
        Assert.NotEqual(ToolArguments.DefaultModel, arguments.Model);
    }

    [Fact]
    public void AReviewTakesItsModelAndCostLimit()
    {
        var arguments = ToolArguments.Parse(["review", "/runs/one", "--model", "opus", "--max-cost-usd", "2.5"]);

        Assert.Equal(("opus", 2.5), (arguments.Model, arguments.MaxCostUsd));
    }

    [Theory]
    [InlineData(new string[0], "command")]
    [InlineData(new[] { "play" }, "command")]
    [InlineData(new[] { "replay" }, "replay")]
    [InlineData(new[] { "playback" }, "playback")]
    [InlineData(new[] { "review" }, "review")]
    [InlineData(new[] { "review", "/run", "--max-turns", "3" }, "max-turns")]
    [InlineData(new[] { "session", "--delay-ticks", "-1" }, "delay-ticks")]
    [InlineData(new[] { "session", "--hash-interval", "0" }, "hash-interval")]
    [InlineData(new[] { "session", "--max-turns", "many" }, "max-turns")]
    [InlineData(new[] { "session", "--window", "1,1" }, "window")]
    [InlineData(new[] { "session", "--model", "haiku" }, "model")]
    [InlineData(new[] { "ai", "--max-cost-usd", "0" }, "max-cost-usd")]
    [InlineData(new[] { "ai", "--max-cost-usd", "lots" }, "max-cost-usd")]
    public void ABadCommandLineThrowsNamingTheWrongValue(string[] args, string property)
    {
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => ToolArguments.Parse(args)).Property);
    }

    /// <summary>Breaks if a run cannot be asked for on other monsters or at another difficulty.</summary>
    [Fact]
    public void TheSeedAndDifficultyAreRead()
    {
        var arguments = ToolArguments.Parse(["scripted", ToolArguments.SeedOption, "42", ToolArguments.DifficultyOption, "hard"]);

        Assert.Equal((42ul, Difficulty.Hard), (arguments.Seed, arguments.Difficulty));
    }

    [Theory]
    [InlineData(ToolArguments.SeedOption, "-3", "seed")]
    [InlineData(ToolArguments.DifficultyOption, "brutal", "difficulty")]
    public void ABadSeedOrDifficultyNamesTheOption(string option, string value, string property)
    {
        var error = Assert.Throws<InputFormatException>(() => ToolArguments.Parse(["session", option, value]));

        Assert.Equal(property, error.Property);
        Assert.Contains(value, error.Message);
    }
}
