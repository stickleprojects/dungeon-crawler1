using System;
using System.IO;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Diagnostics.Stress;

namespace Game.Client.Diagnostics.Frames;

/// <summary>Decides from the launch options which run is measured, and makes its recorder.</summary>
public static class MeasuredRunFactory
{
    /// <summary>The run STRESS_SUMMARY is printed for: a stress run, or a normal run with logging on; null for any other run.</summary>
    /// <param name="level">The level of a normal run.</param>
    /// <param name="stress">The stress run, else null.</param>
    /// <param name="backBuffer">Read when the summary is written.</param>
    public static MeasuredRunRecorder? FromOptions(StressOptions options, DiagnosticsOptions diagnostics, TimeProvider time, TextWriter log, Level level, StressRun? stress, int internalHeightPx, WorldSession session,
        DrawProfile profile, Func<(int Width, int Height)> backBuffer)
    {
        if (stress == null && !diagnostics.LogCommands) return null;
        var build = BuildStamp.Of(typeof(MeasuredRunFactory).Assembly);
        var info = stress == null
            ? MeasuredRunInfo.ForNormalRun(level, session.World, options.WarmupSeconds, options.MeasuredSeconds, internalHeightPx, build)
            : new MeasuredRunInfo(stress.Spec, options.WarmupSeconds, options.MeasuredSeconds, options.Load, internalHeightPx,
                stress.Room.Level.Keys(), session.World.Balance.Hash, session.World.Balance.Difficulty, session.World.Seed, build, IsStress: true);
        return new MeasuredRunRecorder(time, log, session, info, profile, backBuffer);
    }
}
