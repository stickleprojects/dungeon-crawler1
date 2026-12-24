using Game.Client.Launch;
using Game.Client.Tuning;

namespace Game.Client.Runs;

/// <summary>Decides from the launch options which kind of run it is, so that <see cref="GameShell"/> does not.</summary>
public static class RunModeFactory
{
    /// <summary>Tune mode wins, then the jitter trace, then screenshots; with none of them the run is live.</summary>
    /// <param name="screenshotSettings">Null when the run takes no screenshots.</param>
    public static RunMode FromOptions(RunOptions run, DiagnosticsOptions diagnostics, ScreenshotSettings? screenshotSettings)
    {
        if (run.TuneMode) return new TuneRun(run.TuneStartTick, run.TuneAutoShot);
        bool scripted = run.PlayScript != null;
        if (run.JitterTrace != null)
        {
            if (screenshotSettings == null) throw new InputFormatException(RunOptions.JitterTraceOption, "the trace needs --screenshot");
            return new TraceRun(run.JitterTrace, scripted);
        }
        if (screenshotSettings != null) return new ScreenshotRun(screenshotSettings, scripted);
        return new LiveRun(diagnostics.LogCommands);
    }
}
