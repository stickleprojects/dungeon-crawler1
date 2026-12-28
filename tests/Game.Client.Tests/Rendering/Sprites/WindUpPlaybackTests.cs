using Game.Client.Rendering.Sprites;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

public class WindUpPlaybackTests
{
    const int StrikeFrame = 6, FrameCount = 10;
    const float TicksPerFrame = 3f;

    // Breaks if the warning plays at the sheet's own rate: the blade is still up, or long down, when the blow lands.
    [Theory]
    [InlineData(9)]
    [InlineData(13)]
    [InlineData(30)]
    public void The_strike_frame_is_reached_just_as_the_wind_up_ends(int windUpTicks)
    {
        var playback = new WindUpPlayback(windUpTicks, StrikeFrame, TicksPerFrame);

        Assert.Equal(StrikeFrame - 1, playback.Frame(windUpTicks - 0.01f));
        Assert.Equal(StrikeFrame, playback.Frame(windUpTicks));
    }

    // Breaks if the follow-through is stretched or squeezed with the wind-up.
    [Fact]
    public void After_the_blow_the_frames_play_at_the_sheets_rate()
    {
        const int WindUp = 12;
        var playback = new WindUpPlayback(WindUp, StrikeFrame, TicksPerFrame);

        Assert.Equal(StrikeFrame + 2, playback.Frame(WindUp + 2 * TicksPerFrame));
        Assert.Equal(WindUp + (FrameCount - StrikeFrame) * TicksPerFrame, playback.LengthTicks(FrameCount));
    }
}
