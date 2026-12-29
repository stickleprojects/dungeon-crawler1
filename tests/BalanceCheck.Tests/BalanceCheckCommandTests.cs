using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Client;
using Game.Client.Diagnostics;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class BalanceCheckCommandTests
{
    static MockFileSystem WithGoalsAndMap(string proposedBalance = "") => new(new Dictionary<string, MockFileData>
    {
        ["/in/goals.cfg"] = new("map /in/tiny.tmj\ntarget regular easy 65 100\ntarget expert easy 0 10\nroom 1 0 0 3 1"),
        ["/in/tiny.tmj"] = new(TestMaps.FileText()),
        ["/in/limits.cfg"] = new("max_changed_settings 1\nmax_change_percent 20\nmin_wind_up_ticks 9\nrange hero.hp 20 45"),
        ["/in/proposed.cfg"] = new(proposedBalance),
    });

    static string ShippedBalanceWithHeroMaxHitPoints(int hitPoints) =>
        new Regex(@"^hero\.hp = \d+", RegexOptions.Multiline).Replace(TestBalance.Text, $"hero.hp = {hitPoints}");

    static string Report(MockFileSystem files, params string[] extra)
    {
        var command = new BalanceCheckCommand(files, new EmbeddedLevelFiles(), new BuildStamp("1", "abc123", "Debug"));
        Assert.Equal(0, command.Run(["--targets=/in/goals.cfg", "--out=/report.md", "--games=4", .. extra]));
        return files.File.ReadAllText("/report.md");
    }

    static string WithoutRunLines(string report) => string.Join('\n', report.Split('\n').Where(line => !line.StartsWith("- Commit:") && !line.StartsWith("- Took:")));

    // Breaks if the report leaves out what the run was of, a verdict, or a cell asked for.
    [Fact]
    public void The_report_records_the_run_and_scores_the_targets()
    {
        string report = Report(WithGoalsAndMap(), "--bots=regular,expert,beginner", "--difficulties=easy");

        Assert.Contains("map=tiny.tmj mapWidth=3 mapDepth=1", report);
        Assert.Contains("mapHash=", report);
        Assert.Contains("balanceHash=", report);
        Assert.Contains("seeds 1 to 4", report);
        Assert.Contains("- Commit: abc123", report);
        Assert.Contains("| regular | easy | at least 65% | 100.0 |", report);
        Assert.Contains("| expert | easy | at most 10% | 100.0 | 51.0 to 100.0 | missed |", report);
        Assert.Contains("| beginner | easy | reported only |", report);
        Assert.Contains("### beginner, easy", report);
        Assert.Contains("| doorways |", report);
    }

    // Breaks if the second report is not written when asked, or a changed bot is not named in both.
    [Fact]
    public void The_diagnostics_and_the_bot_changes_are_reported_when_asked()
    {
        var files = WithGoalsAndMap();

        string report = Report(files, "--bots=regular", "--difficulties=easy", "--diagnostics=/why.md", "--bot-settings=potion_percent=0");

        Assert.Contains("potion_percent=0", report);
        string why = files.File.ReadAllText("/why.md");
        Assert.Contains("potion_percent=0", why);
        Assert.Contains("## regular", why);
    }

    // Breaks if anything but the inputs decides the report, such as which game finishes first.
    [Fact]
    public void The_same_inputs_give_the_same_report_however_many_games_run_at_once() =>
        Assert.Equal(WithoutRunLines(Report(WithGoalsAndMap(), "--jobs=1")), WithoutRunLines(Report(WithGoalsAndMap(), "--jobs=4")));

    // Breaks if a proposal is run without saying what it changes.
    [Fact]
    public void A_proposal_within_the_limits_is_run_and_its_changes_listed()
    {
        int shipped = TestBalance.Shipped.Hero.Hp, withinLimit = shipped + 3;

        string report = Report(WithGoalsAndMap(ShippedBalanceWithHeroMaxHitPoints(withinLimit)), "--balance=/in/proposed.cfg", "--limits=/in/limits.cfg", "--bots=regular", "--difficulties=hard");

        Assert.Contains("(proposed)", report);
        Assert.Contains($"- changed hero.hp: {shipped} -> {withinLimit}", report);
    }

    // Breaks if a proposal beyond the limits is played.
    [Fact]
    public void A_proposal_beyond_the_limits_is_refused()
    {
        const int beyondTwentyPercent = 44; // inside the 20 to 45 range, over 20% above the shipped hit points
        var files = WithGoalsAndMap(ShippedBalanceWithHeroMaxHitPoints(beyondTwentyPercent));

        var error = Assert.Throws<InputFormatException>(() => Report(files, "--balance=/in/proposed.cfg", "--limits=/in/limits.cfg"));

        Assert.Equal("hero.hp", error.Property);
        Assert.False(files.File.Exists("/report.md"));
    }
}
