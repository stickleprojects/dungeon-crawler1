using System.Collections.Generic;
using Game.Client.Maps;
using Game.Core.Balancing;

namespace Game.Client.Launch;

/// <summary>What a launcher asks to be played: the map, the kind of run and what that kind of run starts from.</summary>
public sealed record RunOptions
{
    /// <summary>The name of the option as typed (--jitter-trace), the Property of errors about it.</summary>
    public const string JitterTraceOption = "jitter-trace";

    /// <summary>The Tiled map file (a name in the levels the launcher ships, or on the desktop a path). Null: screenshots and tuning use <see cref="Rooms.ScreenshotMap"/>, live play the levels of the level list (<see cref="LevelOrder"/>), a stress run its own room.</summary>
    public string? MapFile { get; init; }
    /// <summary>A balance file to play with instead of the shipped one; null = the shipped one.</summary>
    public string? BalanceFile { get; init; }
    /// <summary>The difficulty to play at (--difficulty); null = what <see cref="RunChoice"/> picks for the kind of run.</summary>
    public Difficulty? Difficulty { get; init; }
    /// <summary>The seed to play with (--seed, intent extra "seed"), to play a run again; null = what <see cref="RunChoice"/> picks.</summary>
    public ulong? Seed { get; init; }
    /// <summary>The state the hero is to start with, as <see cref="Core.Heroes.HeroStateJson"/> writes it (--hero, intent extra "hero"), which a RUN_START line's hero= holds; null = none named.</summary>
    public string? HeroStartStateJson { get; init; }
    /// <summary>Reject a map with any finding instead of warning (--strict-maps, intent extra "strictmaps").</summary>
    public bool StrictMaps { get; init; }
    /// <summary>--play-script "tick,action,target;...": drives the pointer from a list in screenshot mode (see Game.Desktop's DesktopArguments).</summary>
    public string? PlayScript { get; init; }
    /// <summary>Trial aid (--ticks): the ticks screenshots are taken at. Null = the fixed scene's.</summary>
    public IReadOnlyList<int>? ShotTicks { get; init; }
    /// <summary>Trial aid (--jitter-trace &lt;csv&gt;, screenshot mode): replay the demo at 60 Hz display frames (two per tick) from tick 100 to 340 and write per-frame camera and scroll measurements.</summary>
    public string? JitterTrace { get; init; }
    /// <summary>Live tuning mode (--tune): frozen scene, parameter overlay, keyboard control.</summary>
    public bool TuneMode { get; init; }
    public int TuneStartTick { get; init; }
    /// <summary>Trial aid for checking tune mode headless: save the final image here on the third frame and exit.</summary>
    public string? TuneAutoShot { get; init; }
    /// <summary>Trial aid: start values, e.g. "hero_rim_gain=2,banshee_inner_dark=0.5".</summary>
    public string? TuneSet { get; init; }
    /// <summary>--tune-values &lt;path&gt;: start from the last key=value line of that file (as written by the P key).</summary>
    public string? TuneValues { get; init; }
    /// <summary>--tune-factory: start from the old neutral values instead of the tuned look.</summary>
    public bool TuneFactory { get; init; }
}
