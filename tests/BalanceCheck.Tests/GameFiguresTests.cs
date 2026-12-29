using System.Linq;
using Xunit;

namespace BalanceCheck.Tests;

public class GameFiguresTests
{
    // Breaks if a second count of the same thing replaces the first, or two measures share a figure.
    [Fact]
    public void Increases_add_up_by_section_and_measure()
    {
        var figures = new GameFigures();
        figures.Increase("a", "one");
        figures.Increase("a", "one", 2.5);
        figures.Increase("a", "two");

        Assert.Equal(3.5, figures.SortedFigures[("a", "one")]);
        Assert.Equal(1, figures.SortedFigures[("a", "two")]);
    }

    // Breaks if a lower value wipes out a higher one.
    [Fact]
    public void A_peak_keeps_the_highest_value()
    {
        var figures = new GameFigures();
        figures.RaiseIfHigher("a", "peak", 4);
        figures.RaiseIfHigher("a", "peak", 2);

        Assert.Equal(4, figures.SortedFigures[("a", "peak")]);
    }

    // Breaks if what was handed out changes under the reader's feet.
    [Fact]
    public void The_figures_handed_out_do_not_change_afterwards()
    {
        var figures = new GameFigures();
        figures.Increase("a", "one");
        var before = figures.SortedFigures;
        figures.Increase("a", "one");

        Assert.Equal(1, before.Values.Single());
    }
}
