namespace Game.Client;

/// <summary>Reads which kind of run <see cref="Options"/> asks for, so that <see cref="LookGame"/> does not.</summary>
public static class RunModeFactory
{
    /// <summary>Tune mode wins, then the jitter trace, then screenshots; with none of them the run is live.</summary>
    /// <param name="screenshots">Null when the run takes no screenshots.</param>
    public static RunMode FromOptions(ScreenshotSettings? screenshots)
    {
        if (Options.TuneMode) return new TuneRun(Options.TuneStartTick, Options.TuneAutoShot);
        bool scripted = Options.PlayScript != null;
        if (Options.JitterTrace != null)
        {
            if (screenshots == null) throw new InputFormatException(Options.JitterTraceOption, "the trace needs --screenshot");
            return new TraceRun(Options.JitterTrace, scripted);
        }
        if (screenshots != null) return new ScreenshotRun(screenshots, scripted);
        return new LiveRun(Options.LogCommands);
    }
}
