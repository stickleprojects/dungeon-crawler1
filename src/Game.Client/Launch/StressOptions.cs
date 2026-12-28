using System;
using Game.Client.Diagnostics.Stress;

namespace Game.Client.Launch;

/// <summary>What a launcher asks of a measured run: the stress room's size, the extra light passes and how long it is measured.</summary>
public sealed record StressOptions
{
    /// <summary>The range of extra light passes (--load, intent extra "load").</summary>
    public const int MinLoad = 1, MaxLoad = 64;
    /// <summary>A minute of frames is long enough for the worst-frame figures; the phone scripts rely on it when they name no duration.</summary>
    public const double DefaultMeasuredSeconds = 60;
    /// <summary>Long enough for start-up loading and the first garbage collections to be left out.</summary>
    public const double DefaultWarmupSeconds = 5;

    /// <summary>Stress mode (intent extra stress=L:E, desktop --stress L:E). Null = the normal game.</summary>
    public StressSpec? Spec { get; init; }
    /// <summary>How many times the light pass is drawn (extra load=N, --load N); 1 = normal. Extra passes show how much spare GPU time there is.</summary>
    public int Load { get; init; } = MinLoad;
    /// <summary>Stress probe: draw the extra lit passes additively so no pass is fully overdrawn (a driver could drop an opaque pass that is overwritten and never read). The picture saturates; use for timing only.</summary>
    public bool LoadAdditive { get; init; }
    /// <summary>Seconds measured, after the warm-up, before the summary line.</summary>
    public double MeasuredSeconds { get; init; } = DefaultMeasuredSeconds;
    /// <summary>Seconds before the first measured frame.</summary>
    public double WarmupSeconds { get; init; } = DefaultWarmupSeconds;

    public static int ClampLoad(int load) => Math.Clamp(load, MinLoad, MaxLoad);
}
