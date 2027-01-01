using System;
using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public sealed class HudBannerTests
{
    // Breaks if the win screen says something other than where the tap leads. The words are the owner's.
    [Theory]
    [InlineData(WinScreenTapDestination.ReplayLevel, "LEVEL CLEARED - TAP TO RESTART")]
    [InlineData(WinScreenTapDestination.NextLevel, "LEVEL CLEARED - TAP TO GO ON")]
    [InlineData(WinScreenTapDestination.StartScreen, "YOU WON - TAP FOR MAIN MENU")]
    public void The_win_banner_says_where_the_tap_leads(WinScreenTapDestination destination, string text) =>
        Assert.Equal(text, Hud.BannerTextFor(destination));

    // Breaks if a destination added later is shown with another's words.
    [Fact]
    public void A_destination_with_no_words_is_refused_by_its_value()
    {
        const WinScreenTapDestination unknown = (WinScreenTapDestination)99;
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => Hud.BannerTextFor(unknown));
        Assert.Equal((object)unknown, thrown.ActualValue);
    }
}
