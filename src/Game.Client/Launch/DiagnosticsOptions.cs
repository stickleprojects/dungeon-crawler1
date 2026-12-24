namespace Game.Client.Launch;

/// <summary>What a launcher asks to be reported while the game runs.</summary>
public sealed record DiagnosticsOptions
{
    /// <summary>Print commands and touch events, and in normal live play STRESS_START and STRESS_SUMMARY (desktop DC_LOG=1; Android: intent extra --es log 1, read with adb logcat -s mono-stdout).</summary>
    public bool LogCommands { get; init; }
    /// <summary>One CAM line per displayed frame with the camera origin and the hero in physical px (--camlog, intent extra camlog).</summary>
    public bool CamLog { get; init; }
    /// <summary>Show average and worst frame time of the last second at the top centre (--fps, intent extra "fps").</summary>
    public bool ShowFps { get; init; }
}
