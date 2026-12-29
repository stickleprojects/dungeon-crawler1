using System.Drawing;
using System.IO;
using Game.Bots;
using Game.Client;
using Game.Core.Balancing;
using Xunit;

namespace BalanceCheck.Tests;

public class LevelGoalsTests
{
    // Breaks if a line of the file lands in the wrong field, or comments and blank lines are read.
    [Fact]
    public void The_map_targets_and_rooms_are_read()
    {
        var goals = LevelGoals.Parse("""
            # a comment
            map some.tmj

            target sword_only hard 0 10   # at most
            room 2 14 1 12 9
            """);

        Assert.Equal("some.tmj", goals.MapPath);
        Assert.Equal(new WinRateTarget(BotKind.SwordOnly, Difficulty.Hard, 0f, 10f), Assert.Single(goals.WinRateTargets));
        Assert.Equal(new Room(2, new Rectangle(14, 1, 12, 9)), Assert.Single(goals.Rooms));
    }

    // Breaks if a bad file is accepted, or the error does not say which value is wrong.
    [Theory]
    [InlineData("map a.tmj\nroom 1 0 0 2 2\nrooms 1", "line 3.word")]
    [InlineData("map a.tmj\nmap b.tmj", "line 2.map")]
    [InlineData("map", "line 1.map")]
    [InlineData("target regular easy 1", "line 1.target")]
    [InlineData("target ogre easy 1 2", "line 1.bot")]
    [InlineData("target regular silly 1 2", "line 1.difficulty")]
    [InlineData("target regular easy -1 2", "line 1.lowest")]
    [InlineData("target regular easy 1 101", "line 1.highest")]
    [InlineData("target regular easy 9 2", "line 1.highest")]
    [InlineData("target regular easy 1 2\ntarget regular easy 1 2", "line 2.target")]
    [InlineData("room 1 -1 0 2 2", "line 1.x")]
    [InlineData("room 1 0 0 0 2", "line 1.width")]
    [InlineData("room 1 0 0 2 two", "line 1.depth")]
    [InlineData("room 1 0 0 2 2\nroom 1 5 5 2 2", "line 2.number")]
    [InlineData("room 1 0 0 3 3\nroom 2 2 2 2 2", "line 2.room")]
    [InlineData("map a.tmj", "room")]
    [InlineData("room 1 0 0 2 2", "map")]
    public void A_bad_file_is_refused_by_name(string text, string property) =>
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => LevelGoals.Parse(text)).Property);

    // Breaks if level 1's own file no longer parses, or loses a target of the plan's table.
    [Fact]
    public void The_shipped_goals_of_level_1_parse()
    {
        using var stream = typeof(LevelGoalsTests).Assembly.GetManifestResourceStream("tool/level-1-targets.cfg")!;
        var goals = LevelGoals.Parse(new StreamReader(stream).ReadToEnd());

        Assert.Contains(new WinRateTarget(BotKind.Regular, Difficulty.Medium, 60f, 70f), goals.WinRateTargets);
    }
}
