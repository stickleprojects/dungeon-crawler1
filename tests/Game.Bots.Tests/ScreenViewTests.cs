using Game.Core;
using Xunit;

namespace Game.Bots.Tests;

/// <summary>The screen is turned 45 degrees: "across" is along (1, -1) on the map and "down" along (1, 1).</summary>
public class ScreenViewTests
{
    static readonly Vec3 Hero = new(50f, 0f, 50f);
    const float Root2 = 1.41421356f;

    /// <summary>The point this many units right of the hero and below him, as drawn.</summary>
    static Vec3 Drawn(float across, float down) => new(Hero.X + (down + across) / Root2, 0f, Hero.Z + (down - across) / Root2);

    // Breaks if the view's size, turn or focus height changes: the edges are a unit either side of the client camera's.
    [Theory]
    [InlineData(13f, 0f, true)]
    [InlineData(-13f, 0f, true)]
    [InlineData(15f, 0f, false)]
    [InlineData(-15f, 0f, false)]
    [InlineData(0f, -15f, true)]
    [InlineData(0f, -17f, false)]
    [InlineData(0f, 8f, true)]
    [InlineData(0f, 10f, false)]
    public void A_point_is_shown_when_it_is_inside_the_camera_frame(float across, float down, bool shown)
    {
        Assert.Equal(shown, ScreenView.Shows(Hero, Drawn(across, down)));
    }
}
