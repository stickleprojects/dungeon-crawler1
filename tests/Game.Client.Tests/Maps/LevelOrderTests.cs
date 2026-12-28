using System;
using Game.Client.Maps;
using Xunit;

namespace Game.Client.Tests.Maps;

public sealed class LevelOrderTests
{
    static LevelOrder Three() => LevelOrder.Parse("# a heading\r\n\r\n  c.tmj  \r\na.tmj # why\r\n#left-out.tmj\r\nb.tmj\r\n");

    // Breaks if the order is sorted, or a comment, blank line or line ending becomes part of an entry.
    [Fact]
    public void The_maps_are_in_the_order_of_their_lines_without_comments_and_blanks() =>
        Assert.Equal(["c.tmj", "a.tmj", "b.tmj"], Three().MapFileNames);

    // Breaks if errors would point at the wrong line: comment and blank lines are lines too.
    [Fact]
    public void A_map_is_on_the_line_of_the_file_that_lists_it() => Assert.Equal(6, Three().LineNumberOf("b.tmj"));

    // Breaks if winning a level leads anywhere but to the next line.
    [Fact]
    public void The_next_map_is_the_one_listed_after_it()
    {
        Assert.True(Three().FindNext("c.tmj", out string next));
        Assert.Equal("a.tmj", next);
    }

    // Breaks if the last level is taken to lead on.
    [Fact]
    public void There_is_no_next_map_after_the_last() => Assert.False(Three().FindNext("b.tmj", out _));

    // Breaks if a map that is not listed is taken for the first or the last.
    [Fact]
    public void Asking_about_a_map_that_is_not_listed_throws_naming_it()
    {
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => Three().FindNext("left-out.tmj", out _));
        Assert.Equal("left-out.tmj", thrown.ActualValue);
    }

    // Breaks if a list with nothing to play is accepted.
    [Theory]
    [InlineData("")]
    [InlineData("# nothing\n\n#level.tmj\n")]
    public void A_list_of_no_maps_is_refused(string text)
    {
        var thrown = Assert.Throws<LevelListFormatException>(() => LevelOrder.Parse(text));
        Assert.Equal((null, null), (thrown.LineNumber, thrown.MapFileName));
    }

    // Breaks if an entry can reach outside the level folder, which Android's assets cannot.
    [Theory]
    [InlineData("maps/b.tmj")]
    [InlineData("maps\\b.tmj")]
    public void An_entry_that_is_a_path_is_refused_with_its_line(string entry)
    {
        var thrown = Assert.Throws<LevelListFormatException>(() => LevelOrder.Parse($"a.tmj\n{entry}\n"));
        Assert.Equal((2, entry), (thrown.LineNumber, thrown.MapFileName));
    }

    // Breaks if a slip that lists a map twice is played, and "the next level" is then ambiguous.
    [Fact]
    public void A_map_listed_twice_is_refused_at_its_second_line()
    {
        var thrown = Assert.Throws<LevelListFormatException>(() => LevelOrder.Parse("a.tmj\nb.tmj\na.tmj\n"));
        Assert.Equal((3, "a.tmj"), (thrown.LineNumber, thrown.MapFileName));
    }
}
