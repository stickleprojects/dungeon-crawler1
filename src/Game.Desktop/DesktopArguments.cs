// Options:
//   --screenshot <prefix>   play the fixed command list, save <prefix>-tNNN.png at the chosen ticks, exit
//   --debug-passes          with --screenshot: also save the colour, normal and height targets
//   --focus wx,wz           look at a map point; --ticks a,b,c  only these ticks (trial aids)
//   --jitter-trace <csv>    with --screenshot: replay at 60 Hz frames, write scroll measurements (trial aid); --no-flicker holds the torch flicker
//   --legacy-look           the old camera and flicker; --no-subpixel  whole-pixel camera steps (trial aids)
//   --cam-tau <s>           ease the camera (0 = locked); --lean <share>  pull it towards a banshee; --camlog  one CAM line per frame
//   --fps                   show frame times at the top centre
//   --torch-dir <n>         torch direction offset (trial aid)
//   --internal-height <n>   internal render height in pixels (default 176; 264 and 352 show more room)
//   --density <f>           pixels per dp for button and hit sizes (default 1; the S24 FE is about 2.6)
//   --window w,h            backbuffer size in pixels (default 1024 wide, 704 high at the default internal height)
//   --play-script "<tick>,<action>,<target>;..."   with --screenshot: drive the pointer from a list on the real Core world, from
//                           tick 0, through the same PlayInput path as a finger. Actions: tap (down now, up next tick), down, up, move.
//                           Targets: banshee, chest, floor@x,z (world units), btn:sword, btn:fire. Use --ticks to choose the shots.
//   --tune                  live tuning mode: frozen scene, parameter overlay (keys in docs/archive/DECISIONS-to-2026-12-23.md)
//   --tune-tick <n>, --tune-set <values|file>, --tune-values <file>, --tune-shot <png>, --tune-factory   what tuning starts from, and a headless shot
//   --stress L:E            stress run: L moving lights (0..8), E enemies (0..60) in the stress room (data/levels/stress-room.tmj), hero immortal and driven by a bot; prints STRESS_SUMMARY after the run (needs --fps or DC_LOG=1 to see FRAMES lines); DC_LOG=1 also prints STRESS_START and STRESS_SUMMARY for a normal live run
//   --map <file>            the Tiled map to play on (a .tmj in data/levels; default: the screenshot map for screenshots and --tune, the live map otherwise)
//   --load N / --loadadd / --stress-seconds S / --stress-warmup S   extra light passes (spare-capacity probe), drawn additively; measured seconds (60); warm-up seconds (5)
// An unknown option, a stray word, an option without its value or a value that cannot be read is an error that names it.
using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Game.Client;
using Game.Client.Diagnostics;
using Game.Client.Launch;

namespace Game.Desktop;

/// <summary>What the desktop command line asks for: the game's options, and the screenshot prefix and debug passes the run mode is made from.</summary>
public readonly record struct DesktopRun(GameOptions Options, string? ShotPrefix, bool DebugPasses);

/// <summary>What each desktop option means: reads the command line (and the DC_LOG variable) into a <see cref="DesktopRun"/>.</summary>
public static class DesktopArguments
{
    public const string Screenshot = "--screenshot", DebugPasses = "--debug-passes", Focus = "--focus", Ticks = "--ticks", JitterTrace = "--jitter-trace",
        LegacyLook = "--legacy-look", NoSubpixel = "--no-subpixel", CamTau = "--cam-tau", Lean = "--lean", CamLog = "--camlog", Fps = "--fps",
        NoFlicker = "--no-flicker", InternalHeight = "--internal-height", Stress = "--stress", Map = "--map", LoadAdditive = "--loadadd", Load = "--load",
        StressSeconds = "--stress-seconds", StressWarmup = "--stress-warmup", Density = "--density", Window = "--window", PlayScript = "--play-script",
        Tune = "--tune", TuneFactory = "--tune-factory", TuneTick = "--tune-tick", TuneSet = "--tune-set", TuneValues = "--tune-values",
        TuneShot = "--tune-shot", TorchDir = "--torch-dir";

    /// <summary>The environment variable that switches command logging on when it is <see cref="LogOn"/>.</summary>
    public const string LogVariable = "DC_LOG", LogOn = "1";

    /// <summary>Separates the two numbers of --focus x,z and --window w,h, and the ticks of --ticks.</summary>
    const char ListSeparator = ',';

    static readonly string[] _flags = [DebugPasses, LegacyLook, NoSubpixel, CamLog, Fps, NoFlicker, LoadAdditive, Tune, TuneFactory];
    static readonly string[] _values = [Screenshot, Focus, Ticks, JitterTrace, CamTau, Lean, InternalHeight, Stress, Map, Load, StressSeconds,
        StressWarmup, Density, Window, PlayScript, TuneTick, TuneSet, TuneValues, TuneShot, TorchDir];

    /// <param name="environment">Returns a variable's value, or null when it is not set.</param>
    public static DesktopRun Parse(string[] args, Func<string, string?> environment)
    {
        var line = new ArgumentLine(args, _flags, _values);
        var options = new GameOptions
        {
            Run = ReadRun(line),
            Render = ReadRender(line),
            Stress = ReadStress(line),
            Diagnostics = new DiagnosticsOptions
            {
                LogCommands = environment(LogVariable) == LogOn,
                CamLog = line.Has(CamLog),
                ShowFps = line.Has(Fps),
            },
        };
        return new DesktopRun(options, line.Value(Screenshot), line.Has(DebugPasses));
    }

    static RunOptions ReadRun(ArgumentLine line) => new()
    {
        MapFile = line.Value(Map),
        PlayScript = line.Value(PlayScript),
        ShotTicks = Read<int[]?>(line, Ticks, null, text => Array.ConvertAll(text.Split(ListSeparator), int.Parse)),
        JitterTrace = line.Value(JitterTrace),
        TuneMode = line.Has(Tune),
        TuneStartTick = Read(line, TuneTick, 0, int.Parse),
        TuneAutoShot = line.Value(TuneShot),
        TuneSet = line.Value(TuneSet),
        TuneValues = line.Value(TuneValues),
        TuneFactory = line.Has(TuneFactory),
    };

    static RenderOptions ReadRender(ArgumentLine line)
    {
        var defaults = new RenderOptions();
        return defaults with
        {
            InternalHeightPx = Read(line, InternalHeight, defaults.InternalHeightPx, text => RenderOptions.ClampInternalHeight(int.Parse(text))),
            WindowSize = Read<Point?>(line, Window, null, text => ToPoint(Pair(Window, text, int.Parse))),
            Density = Read(line, Density, defaults.Density, Invariant),
            TorchDirOffset = Read(line, TorchDir, defaults.TorchDirOffset, int.Parse),
            NoFlicker = line.Has(NoFlicker),
            LegacyLook = line.Has(LegacyLook),
            NoSubpixel = line.Has(NoSubpixel),
            CamTau = Read(line, CamTau, defaults.CamTau, Invariant),
            EnemyBias = Read(line, Lean, defaults.EnemyBias, Invariant),
            Focus = Read<(float, float)?>(line, Focus, null, text => Pair(Focus, text, Invariant)),
        };
    }

    static StressOptions ReadStress(ArgumentLine line)
    {
        var defaults = new StressOptions();
        return defaults with
        {
            Spec = Spec(line.Value(Stress)),
            Load = Read(line, Load, defaults.Load, text => StressOptions.ClampLoad(int.Parse(text))),
            LoadAdditive = line.Has(LoadAdditive),
            MeasuredSeconds = Read(line, StressSeconds, defaults.MeasuredSeconds, Seconds),
            WarmupSeconds = Read(line, StressWarmup, defaults.WarmupSeconds, Seconds),
        };
    }

    static T Read<T>(ArgumentLine line, string name, T fallback, Func<string, T> convert)
    {
        string? text = line.Value(name);
        return text == null ? fallback : InputNumber.Convert(Property(name), text, convert);
    }

    static (T First, T Second) Pair<T>(string name, string text, Func<string, T> convert)
    {
        var parts = text.Split(ListSeparator);
        if (parts.Length != 2) throw new InputFormatException(Property(name), $"'{text}' is not two numbers separated by '{ListSeparator}'");
        return (convert(parts[0]), convert(parts[1]));
    }

    static Point ToPoint((int Width, int Height) size) => new(size.Width, size.Height);

    static StressSpec? Spec(string? text)
    {
        if (text == null) return null;
        if (!StressSpec.TryParse(text, out var spec)) throw new InputFormatException(Property(Stress), $"'{text}' is not lights:enemies");
        return spec;
    }

    /// <summary>The name an error gives an option: the option without its dashes.</summary>
    static string Property(string option) => option.TrimStart('-');

    static float Invariant(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    static double Seconds(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
