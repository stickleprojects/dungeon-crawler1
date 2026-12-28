using Xunit;
using Xunit.Abstractions;
using Game.Client.Diagnostics.Frames;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Diagnostics.Frames;

public class PartTimerTests
{
    const int MaxMs = 40;

    readonly AnyInput _any;
    readonly FakeClock _clock;
    readonly PartTimer _timer;

    public PartTimerTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _clock = new FakeClock(_any.AnyUtcTime());
        _timer = new PartTimer(_clock);
    }

    double AnyMs() => _any.AnyMilliseconds(MaxMs);

    void TimedFrame(DrawPart part, double ms)
    {
        _timer.StartFrame();
        _timer.Mark();
        _clock.AdvanceMs(ms);
        _timer.Lap(part);
        _timer.EndFrame();
    }

    [Fact]
    public void A_lap_gives_the_time_since_the_mark_to_its_part_only()
    {
        double ms = AnyMs();
        _timer.StartFrame();
        _clock.AdvanceMs(AnyMs()); // before the mark: belongs to no part
        _timer.Mark();
        _clock.AdvanceMs(ms);
        _timer.Lap(DrawPart.LightPass);
        _timer.EndFrame();
        Assert.Equal(ms, _timer.LastMs(DrawPart.LightPass), 6);
        Assert.Equal(0, _timer.LastMs(DrawPart.Glows));
    }

    [Fact]
    public void Each_lap_starts_where_the_one_before_ended()
    {
        double second = AnyMs();
        _timer.StartFrame();
        _timer.Mark();
        _clock.AdvanceMs(AnyMs());
        _timer.Lap(DrawPart.Present);
        _clock.AdvanceMs(second);
        _timer.Lap(DrawPart.Hud);
        _timer.EndFrame();
        Assert.Equal(second, _timer.LastMs(DrawPart.Hud), 6);
    }

    [Fact]
    public void A_finished_frame_stays_readable_while_the_next_is_timed()
    {
        double ms = AnyMs();
        TimedFrame(DrawPart.ColourPass, ms);
        _timer.StartFrame();
        _timer.Mark();
        _clock.AdvanceMs(ms + 1);
        _timer.Lap(DrawPart.ColourPass);
        Assert.Equal(ms, _timer.LastMs(DrawPart.ColourPass), 6);
    }

    [Fact]
    public void A_part_that_did_not_run_in_a_frame_does_not_keep_an_older_time()
    {
        TimedFrame(DrawPart.Hud, AnyMs());
        TimedFrame(DrawPart.Hud, AnyMs());
        _timer.StartFrame();
        _timer.EndFrame();
        Assert.Equal(0, _timer.LastMs(DrawPart.Hud));
    }
}
