using Game.Bots;
using Game.Client;
using Game.Core.Balancing;
using Xunit;

namespace BalanceCheck.Tests;

public class RunArgumentsTests
{
    // Breaks if a default changes unnoticed: every bot and difficulty, 200 games from seed 1, the goals file's map.
    [Fact]
    public void Only_the_goals_file_and_the_report_path_are_required()
    {
        var asked = RunArguments.Parse(["--targets", "t.cfg", "--out", "r.md"]);

        Assert.Equal((null, null, "t.cfg", null, "r.md"), (asked.MapPath, asked.ProposedBalancePath, asked.LevelGoalsPath, asked.LimitsPath, asked.MarkdownReportPath));
        Assert.Equal((200, 1UL), (asked.GamesPerPairing, asked.FirstSeed));
        Assert.Equal(5, asked.BotsToRun.Count);
        Assert.Equal([Difficulty.Easy, Difficulty.Medium, Difficulty.Hard], asked.DifficultiesToRun);
        Assert.True(asked.MaxConcurrentGames >= 1);
    }

    // Breaks if an option is read into the wrong place, so a single cell cannot be run.
    [Fact]
    public void Every_option_is_read()
    {
        var asked = RunArguments.Parse(["--targets=t.cfg", "--out=r.md", "--map=m.tmj", "--balance=b.cfg", "--limits=l.cfg", "--games=7",
            "--first-seed=9", "--bots=expert,sword_only", "--difficulties=hard", "--jobs=3", "--diagnostics=d.md", "--bot-settings=dodge_percent=0"]);

        Assert.Equal(("d.md", "dodge_percent=0"), (asked.OutcomeReasonsReportPath, asked.OverrideRequest));
        Assert.Equal(0, asked.ApplyOverrides(BotSettings.For(BotKind.Beginner)).DodgePercent);

        Assert.Equal(("m.tmj", "b.cfg", "l.cfg", 7, 9UL, 3), (asked.MapPath, asked.ProposedBalancePath, asked.LimitsPath, asked.GamesPerPairing, asked.FirstSeed, asked.MaxConcurrentGames));
        Assert.Equal([BotKind.Expert, BotKind.SwordOnly], asked.BotsToRun);
        Assert.Equal([Difficulty.Hard], asked.DifficultiesToRun);
    }

    // Breaks if a bad command line is run anyway, or the error does not name the option.
    [Theory]
    [InlineData("--out=r.md", "targets")]
    [InlineData("--targets=t.cfg", "out")]
    [InlineData("--targets=t --out=r --balance=b", "limits")]
    [InlineData("--targets=t --out=r --games=0", "games")]
    [InlineData("--targets=t --out=r --jobs=many", "jobs")]
    [InlineData("--targets=t --out=r --first-seed=-1", "first-seed")]
    [InlineData("--targets=t --out=r --bots=ogre", "bots")]
    [InlineData("--targets=t --out=r --bots=expert,expert", "bots")]
    [InlineData("--targets=t --out=r --difficulties=silly", "difficulties")]
    public void A_bad_command_line_is_refused_by_name(string line, string property) =>
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => RunArguments.Parse(line.Split(' '))).Property);
}
