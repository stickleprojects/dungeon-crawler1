using Game.Client.Diagnostics;
using Game.Client.Tuning;
using Game.Core;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Diagnostics;

public class StepCadenceTests
{
    const double AlphaTolerance = 1e-4;
    const int MaxTicksPerFrame = 5;
    const int MaxStepMs = 50;
    const int TraceFramesPerTickInTheCsv = 2; // the trace shows a 60 Hz display on the 30 Hz Core; the CSV reader relies on it

    readonly AnyInput _any;
    readonly FakeClock _clock;
    readonly StepCadence _cadence;
    int _steps;

    public StepCadenceTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _clock = new FakeClock(_any.AnyUtcTime());
        _cadence = new StepCadence(_clock);
    }

    void CountStep() => _steps++;

    static double SecondsFor(int ticks, double fraction) => (ticks + fraction) * GameConfig.TickSeconds;

    [Fact]
    public void ALiveFrameStepsOncePerTickTheElapsedTimePaysForAndKeepsTheRest()
    {
        int ticks = _any.AnyCount(MaxTicksPerFrame);
        double fraction = _any.AnyFraction();
        _cadence.Live(SecondsFor(ticks, fraction), CountStep);
        Assert.Equal(ticks, _steps);
        Assert.Equal(fraction, _cadence.Alpha, AlphaTolerance);
    }

    [Fact]
    public void TheRemainderOfOneLiveFrameCountsTowardsTheNext()
    {
        double fraction = 0.5 + _any.AnyFraction() / 2; // more than half a tick, so two of them pay for a tick
        _cadence.Live(SecondsFor(0, fraction), CountStep);
        Assert.Equal(0, _steps);
        _cadence.Live(SecondsFor(0, fraction), CountStep);
        Assert.Equal(1, _steps);
        Assert.Equal(2 * fraction - 1, _cadence.Alpha, AlphaTolerance);
    }

    [Fact]
    public void HoldAlphaGivesTheAlphaOfWhatHasAccumulatedWithoutStepping()
    {
        double fraction = _any.AnyFraction();
        _cadence.Live(SecondsFor(0, fraction), CountStep);
        _cadence.Tune(); // alpha 0, so the next line shows HoldAlpha puts it back
        _cadence.HoldAlpha();
        Assert.Equal(fraction, _cadence.Alpha, AlphaTolerance);
        Assert.Equal(0, _steps);
    }

    [Fact]
    public void StepMsAddsUpEveryLiveUpdateUntilItIsTaken()
    {
        int firstMs = _any.AnyMilliseconds(MaxStepMs);
        int secondMs = _any.AnyMilliseconds(MaxStepMs);
        _cadence.Live(SecondsFor(1, 0), () => _clock.AdvanceMs(firstMs));
        _cadence.Live(SecondsFor(1, 0), () => _clock.AdvanceMs(secondMs));
        Assert.Equal(firstMs + secondMs, _cadence.TakeStepMs(), 1e-3);
    }

    [Fact]
    public void TakingStepMsZeroesTheTotal()
    {
        _cadence.Live(SecondsFor(1, 0), () => _clock.AdvanceMs(_any.AnyMilliseconds(MaxStepMs)));
        _cadence.TakeStepMs();
        Assert.Equal(0, _cadence.TakeStepMs());
    }

    [Fact]
    public void StepMsIsMeasuredWithTheClocksOwnFrequency()
    {
        int stepMs = _any.AnyMilliseconds(MaxStepMs);
        _cadence.Live(SecondsFor(1, 0), () => _clock.AdvanceMs(stepMs));
        Assert.Equal(stepMs, _cadence.TakeStepMs(), 1e-3);
    }

    [Fact]
    public void TimePassingBeforeTheLiveUpdateIsNotCountedAsStepTime()
    {
        int ms = _any.AnyMilliseconds(MaxStepMs);
        _clock.AdvanceMs(ms); // time passes before the update; it must not be counted
        _cadence.Live(SecondsFor(0, _any.AnyFraction()), CountStep);
        Assert.Equal(0, _cadence.TakeStepMs());
    }

    [Fact]
    public void ARestartInsideALiveStepLeavesTheAccumulatorBelowZero()
    {
        // Known quirk (ROADMAP): the restart zeroes the accumulator, then the loop subtracts the tick it was running. A later fix is a deliberate change.
        int ticks = _any.AnyCount(MaxTicksPerFrame) + 1;
        _cadence.Live(SecondsFor(ticks, 0), () =>
        {
            _steps++;
            _cadence.ResetAccumulator();
        });
        Assert.Equal(1, _steps); // the loop ended after the first step: the accumulator was below one tick
        _cadence.HoldAlpha();
        Assert.Equal(-1.0, _cadence.Alpha, AlphaTolerance);
    }

    [Fact]
    public void AScreenshotRunStepsOncePerDrawnFrameAndNotBeforeTheFirst()
    {
        _cadence.Screenshot(CountStep);
        Assert.Equal(0, _steps); // the first frame shows tick 0
        _cadence.FrameDrawn();
        _cadence.Screenshot(CountStep);
        Assert.Equal(1, _steps);
        _cadence.Screenshot(CountStep);
        Assert.Equal(1, _steps); // no frame was drawn in between
        Assert.Equal(0f, _cadence.Alpha);
    }

    [Fact]
    public void TheTraceStepsOnEverySecondDisplayFrameAndAlternatesItsAlpha()
    {
        var alphas = new System.Collections.Generic.List<float>();
        int frames = TraceFramesPerTickInTheCsv * _any.AnyCount(MaxTicksPerFrame);
        for (int frame = 1; frame <= frames; frame++)
        {
            _cadence.FrameDrawn();
            _cadence.Trace(CountStep);
            alphas.Add(_cadence.Alpha);
            Assert.Equal(frame, _cadence.TraceFrame);
            Assert.Equal(frame / TraceFramesPerTickInTheCsv, _steps);
        }
        Assert.Equal(0.5f, alphas[0]);
        Assert.Equal(0f, alphas[1]);
    }

    [Fact]
    public void TheTraceDoesNothingUntilAFrameHasBeenDrawn()
    {
        _cadence.Trace(CountStep);
        Assert.Equal(0, _cadence.TraceFrame);
        Assert.Equal(0, _steps);
    }

    [Fact]
    public void TuneFramesHaveNoInterpolation()
    {
        _cadence.Live(SecondsFor(0, _any.AnyFraction()), CountStep);
        _cadence.Tune();
        Assert.Equal(0f, _cadence.Alpha);
    }

    [Fact]
    public void ResettingTheAccumulatorDropsTheTimeOwed()
    {
        _cadence.Live(SecondsFor(0, _any.AnyFraction()), CountStep);
        _cadence.ResetAccumulator();
        _cadence.HoldAlpha();
        Assert.Equal(0f, _cadence.Alpha);
    }
}
