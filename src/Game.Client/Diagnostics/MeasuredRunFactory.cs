using System;
using System.IO;
using Game.Client.Maps;

namespace Game.Client.Diagnostics;

/// <summary>Reads which run <see cref="Options"/> wants measured, and makes its recorder.</summary>
public static class MeasuredRunFactory
{
    /// <summary>The run STRESS_SUMMARY is printed for: a stress run, or a normal run with logging on; null for any other run.</summary>
    /// <param name="level">The level of a normal run.</param>
    /// <param name="stress">The stress room of a stress run, else null.</param>
    /// <param name="backBuffer">Read when the summary is written.</param>
    public static MeasuredRunRecorder? FromOptions(TimeProvider time, TextWriter log, Level level, StressWorld? stress, int internalHeightPx, WorldSession session,
        DrawProfile profile, Func<(int Width, int Height)> backBuffer)
    {
        if (stress == null && !Options.LogCommands) return null;
        var build = BuildStamp.Of(typeof(MeasuredRunFactory).Assembly);
        var info = stress == null
            ? MeasuredRunInfo.ForNormalRun(level, Options.StressWarmup, Options.StressSeconds, internalHeightPx, build)
            : new MeasuredRunInfo(Options.Stress!.Value, Options.StressWarmup, Options.StressSeconds, Options.StressLoad, internalHeightPx,
                stress.Level.Keys(), build, IsStress: true);
        return new MeasuredRunRecorder(time, log, session, info, profile, backBuffer);
    }
}
