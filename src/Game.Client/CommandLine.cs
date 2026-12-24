using System;
using System.Globalization;
using Game.Client.Diagnostics;
using Game.Client.Tuning;
using Microsoft.Xna.Framework;

namespace Game.Client;

/// <summary>What the desktop command line asks LookGame to be created with; everything else it sets on <see cref="Options"/>.</summary>
public readonly record struct DesktopRun(string? ShotPrefix, bool DebugPasses);

/// <summary>
/// The desktop command line: reads each option into <see cref="Options"/> (and the two constructor arguments into a <see cref="DesktopRun"/>).
/// Moved here unchanged from Game.Desktop/Program.cs so it can be tested; it is the known hand-rolled parser (ROADMAP: replace with a NuGet package),
/// so it is not extended. A bad number throws the framework's FormatException, an unknown option is ignored, as before.
/// The options are listed in the comment at the top of Game.Desktop/Program.cs.
/// </summary>
public static class CommandLine
{
    public const string Screenshot = "--screenshot", DebugPasses = "--debug-passes", Focus = "--focus", Ticks = "--ticks", JitterTrace = "--jitter-trace",
        LegacyLook = "--legacy-look", NoSubpixel = "--no-subpixel", CamTau = "--cam-tau", Lean = "--lean", CamLog = "--camlog", Fps = "--fps",
        NoFlicker = "--no-flicker", InternalHeight = "--internal-height", Stress = "--stress", Map = "--map", LoadAdditive = "--loadadd", Load = "--load",
        StressSeconds = "--stress-seconds", StressWarmup = "--stress-warmup", Density = "--density", Window = "--window", PlayScript = "--play-script",
        Tune = "--tune", TuneFactory = "--tune-factory", TuneTick = "--tune-tick", TuneSet = "--tune-set", TuneValues = "--tune-values",
        TuneShot = "--tune-shot", TorchDir = "--torch-dir";

    /// <summary>Separates the two numbers of --focus x,z and --window w,h.</summary>
    const char PairSeparator = ',';

    public static DesktopRun Parse(string[] args)
    {
        string? shot = null;
        bool passes = false;
        for (int i = 0; i < args.Length; i++)
        {
            string name = args[i];
            bool hasValue = i + 1 < args.Length;
            string value = hasValue ? args[i + 1] : "";
            if (name == Screenshot && hasValue) shot = value;
            if (name == DebugPasses) passes = true;
            if (name == Focus && hasValue) { var f = value.Split(PairSeparator); Options.FocusOverride = new Vector2(float.Parse(f[0]), float.Parse(f[1])); }
            if (name == Ticks && hasValue) Options.ShotTickOverride = Array.ConvertAll(value.Split(PairSeparator), int.Parse);
            if (name == JitterTrace && hasValue) Options.JitterTrace = value;
            if (name == LegacyLook) Options.LegacyLook = true;
            if (name == NoSubpixel) Options.NoSubpixel = true;
            if (name == CamTau && hasValue) Options.CamTau = Invariant(value);
            if (name == Lean && hasValue) Options.EnemyBias = Invariant(value);
            if (name == CamLog) Options.CamLog = true;
            if (name == Fps) Options.ShowFps = true;
            if (name == NoFlicker) Options.NoFlicker = true;
            if (name == InternalHeight && hasValue) Options.InternalHeight = Math.Clamp(int.Parse(value), Options.MinInternalHeight, Options.MaxInternalHeight);
            if (name == Stress && hasValue && StressSpec.TryParse(value, out var spec)) Options.Stress = spec;
            if (name == Map && hasValue) Options.MapFile = value;
            if (name == LoadAdditive) Options.LoadAdditive = true;
            if (name == Load && hasValue) Options.StressLoad = Math.Clamp(int.Parse(value), Options.MinStressLoad, Options.MaxStressLoad);
            if (name == StressSeconds && hasValue) Options.StressSeconds = double.Parse(value, CultureInfo.InvariantCulture);
            if (name == StressWarmup && hasValue) Options.StressWarmup = double.Parse(value, CultureInfo.InvariantCulture);
            if (name == Density && hasValue) Options.Density = Invariant(value);
            if (name == Window && hasValue) { var size = value.Split(PairSeparator); Options.WindowSize = new Point(int.Parse(size[0]), int.Parse(size[1])); }
            if (name == PlayScript && hasValue) Options.PlayScript = value;
            if (name == Tune) Options.TuneMode = true;
            if (name == TuneFactory) SetTuneFactory();
            if (name == TuneTick && hasValue) Options.TuneStartTick = int.Parse(value);
            if (name == TuneSet && hasValue) Options.TuneSet = value;
            if (name == TuneValues && hasValue) Options.TuneValues = value;
            if (name == TuneShot && hasValue) Options.TuneAutoShot = value;
            if (name == TorchDir && hasValue) Options.TorchDirOffset = int.Parse(value);
        }
        return new DesktopRun(shot, passes);
    }

    static float Invariant(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    static void SetTuneFactory() => Tuning.Tune.Factory = true;
}
