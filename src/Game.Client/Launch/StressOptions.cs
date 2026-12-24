using System;
using Game.Client.Diagnostics;

namespace Game.Client.Launch;

/// <summary>What a launcher asks of a measured run: the stress room's size, the extra light passes and how long it is measured.</summary>
public sealed record StressOptions
{
    /// <summary>The range of extra light passes (--load, intent extra "load").</summary>
    public const int MinLoad = 1, MaxLoad = 64;

    /// <summary>Stress mode (intent extra stress=L:E, desktop --stress L:E). Null = the normal game.</summary>
    public StressSpec? Spec { get; init; }
    /// <summary>How many times the light pass is drawn (extra load=N, --load N); 1 = normal. Extra passes show how much spare GPU time there is.</summary>
    public int Load { get; init; } = MinLoad;
    /// <summary>Stress probe: draw the extra lit passes additively so no pass is fully overdrawn (a driver could drop an opaque pass that is overwritten and never read). The picture saturates; use for timing only.</summary>
    public bool LoadAdditive { get; init; }
    /// <summary>Seconds measured, after the warm-up, before the summary line.</summary>
    public double MeasuredSeconds { get; init; } = 60;
    /// <summary>Seconds before the first measured frame.</summary>
    public double WarmupSeconds { get; init; } = 5;

    public static int ClampLoad(int load) => Math.Clamp(load, MinLoad, MaxLoad);
}
