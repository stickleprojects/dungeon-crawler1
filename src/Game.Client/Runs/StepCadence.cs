using System;
using Game.Core;
using Game.Client.Diagnostics;

namespace Game.Client.Runs;

/// <summary>
/// Decides when the world steps in each kind of run, and the interpolation alpha the frame is drawn at. A live run steps as many
/// ticks as the elapsed time pays for; a screenshot run steps once per drawn frame; the jitter trace shows two display frames per tick;
/// tune mode never steps by itself.
/// </summary>
public sealed class StepCadence
{
    // The jitter trace simulates a 60 Hz display on the 30 Hz Core: two display frames per tick.
    const int TraceFramesPerTick = 2;
    const float TraceAlphaStep = 1f / TraceFramesPerTick;

    readonly TimeProvider _time;
    double _tickAccumulatorSeconds;
    bool _drawn;
    double _stepMsSinceTaken;

    public StepCadence(TimeProvider time) => _time = time;

    /// <summary>How far between the last tick and the next the frame is drawn, 0 to 1 (negative or above 1 only after a restart inside a step).</summary>
    public float Alpha { get; private set; }

    /// <summary>Display frames counted by the trace; it is the CSV's frame column.</summary>
    public int TraceFrame { get; private set; }

    /// <summary>A live frame that is active: add the elapsed time and run <paramref name="step"/> once per tick it pays for. Its time is added to the total <see cref="TakeStepMs"/> returns.</summary>
    public void Live(double elapsedSeconds, Action step)
    {
        _tickAccumulatorSeconds += elapsedSeconds;
        long tickStart = _time.GetTimestamp();
        while (_tickAccumulatorSeconds >= GameConfig.TickSeconds)
        {
            step();
            _tickAccumulatorSeconds -= GameConfig.TickSeconds;
        }
        _stepMsSinceTaken += Timing.ElapsedMs(tickStart, _time.GetTimestamp(), _time.TimestampFrequency);
        Alpha = (float)(_tickAccumulatorSeconds / GameConfig.TickSeconds);
    }

    /// <summary>A live frame while the window is not in focus: no step, the alpha from what has accumulated.</summary>
    public void HoldAlpha() => Alpha = (float)(_tickAccumulatorSeconds / GameConfig.TickSeconds);

    /// <summary>A screenshot frame: one step per drawn frame, so the first frame shows tick 0.</summary>
    public void Screenshot(Action step)
    {
        if (_drawn)
        {
            step();
            _drawn = false;
        }
        Alpha = 0;
    }

    /// <summary>A jitter trace frame: two display frames per tick, the second one steps.</summary>
    public void Trace(Action step)
    {
        if (_drawn)
        {
            TraceFrame++;
            if (TraceFrame % TraceFramesPerTick == 0) step();
            _drawn = false;
        }
        Alpha = (TraceFrame % TraceFramesPerTick) * TraceAlphaStep;
    }

    /// <summary>A held frame: the driver says where between the ticks it is drawn.</summary>
    public void Held(float alpha) => Alpha = alpha;

    /// <summary>A tune frame: the world only moves when the user asks, so there is nothing to interpolate.</summary>
    public void Tune() => Alpha = 0;

    /// <summary><c>RunningGame.Draw</c> calls this: the next screenshot or trace update may step.</summary>
    public void FrameDrawn() => _drawn = true;

    /// <summary>A restart: the time owed to the old world is dropped. Inside a live step the loop then subtracts a tick, so the accumulator goes negative (a known quirk, kept).</summary>
    public void ResetAccumulator() => _tickAccumulatorSeconds = 0;

    /// <summary>The milliseconds spent stepping since this was last taken, summed over every live update in between; zeroes the total.</summary>
    public double TakeStepMs()
    {
        double stepMs = _stepMsSinceTaken;
        _stepMsSinceTaken = 0;
        return stepMs;
    }
}
