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
//   --map <file>            the Tiled map to play on (a .tmj in data/levels; default: the screenshot map for screenshots and --tune, the levels listed in levels.cfg otherwise)
//   --load N / --loadadd / --stress-seconds S / --stress-warmup S   extra light passes (spare-capacity probe), drawn additively; measured seconds (60); warm-up seconds (5)
//   --balance <file>        play with this balance file instead of the shipped one (levels/balance.cfg beside the game; data/levels/balance.cfg in the repo)
//   --difficulty easy|medium|hard   the difficulty to play at (default: a live game asks on the start screen, with the balance file's highlighted; medium for every other kind of run)
//   --seed <n>              the world seed, to play a run again (default: a new one for a live game, a fixed one for every other kind of run); skips the start screen
//   --hero <json>           the state the hero starts every level with: the hero= of a RUN_START line, quoted for the shell ('{"version":1,"hp":3}'). What it leaves out is a new hero's, not the map's; without it a map gives him its weapons. A stress run ignores it
//   --strict-maps           stop the launch if a map has any validation finding (default: print MAP_WARNING lines and play)
// An unknown option, a stray word, an option without its value or a value that cannot be read is an error that names it.
using System;
using Microsoft.Xna.Framework;
using Game.Client;
using Game.Client.Diagnostics.Stress;
using Game.Client.Launch;
using Game.Core.Balancing;

namespace Game.Desktop;

/// <summary>What the desktop command line asks for: the game's options, and the screenshot prefix and debug passes the run mode is made from.</summary>
public readonly record struct DesktopRun(GameOptions Options, string? ShotPrefix, bool DebugPasses);

/// <summary>What each desktop option means: reads the command line (and the DC_LOG variable) into a <see cref="DesktopRun"/>.</summary>
public static class DesktopArguments
{
    public const string Screenshot = "--screenshot", DebugPasses = "--debug-passes", Focus = "--focus", Ticks = "--ticks", JitterTrace = "--" + RunOptions.JitterTraceOption,
        LegacyLook = "--legacy-look", NoSubpixel = "--no-subpixel", CamTau = "--cam-tau", Lean = "--lean", CamLog = "--camlog", Fps = "--fps",
        NoFlicker = "--no-flicker", InternalHeight = "--internal-height", Stress = "--stress", Map = "--map", BalancePath = "--balance", LoadAdditive = "--loadadd", Load = "--load",
        StressSeconds = "--stress-seconds", StressWarmup = "--stress-warmup", Density = "--density", Window = "--window", PlayScript = "--play-script",
        Tune = "--tune", TuneFactory = "--tune-factory", TuneTick = "--tune-tick", TuneSet = "--tune-set", TuneValues = "--tune-values",
        TuneShot = "--tune-shot", TorchDir = "--torch-dir", StrictMaps = "--strict-maps",
        DifficultyOption = "--difficulty", Seed = "--seed", HeroStartState = "--hero";

    /// <summary>The environment variable that switches command logging on when it is <see cref="LogOn"/>.</summary>
    public const string LogVariable = "DC_LOG", LogOn = "1";

    /// <summary>Separates the two numbers of --focus x,z and --window w,h, and the ticks of --ticks.</summary>
    const char ListSeparator = ',';

    static readonly string[] _flags = [DebugPasses, LegacyLook, NoSubpixel, CamLog, Fps, NoFlicker, LoadAdditive, Tune, TuneFactory, StrictMaps];
    static readonly string[] _values = [DifficultyOption, Seed, HeroStartState, BalancePath, Screenshot, Focus, Ticks, JitterTrace, CamTau, Lean, InternalHeight, Stress, Map, Load, StressSeconds,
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
        BalanceFile = line.Value(BalancePath),
        Difficulty = ReadDifficulty(line.Value(DifficultyOption)),
        Seed = Read<ulong?>(line, Seed, null, text => ulong.Parse(text)),
        HeroStartStateJson = line.Value(HeroStartState),
        StrictMaps = line.Has(StrictMaps),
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

    static Difficulty? ReadDifficulty(string? text)
    {
        if (text == null) return null;
        return Difficulties.TryParse(text, out var difficulty) ? difficulty
            : throw new InputFormatException(Property(DifficultyOption), $"'{text}' is not {Difficulties.Choices}");
    }

    static RenderOptions ReadRender(ArgumentLine line)
    {
        var defaults = new RenderOptions();
        return defaults with
        {
            InternalHeightPx = Read(line, InternalHeight, defaults.InternalHeightPx, text => RenderOptions.ClampInternalHeight(int.Parse(text))),
            WindowSize = Read<Point?>(line, Window, null, WindowPoint),
            Density = Read(line, Density, defaults.Density, text => Positive(Density, text, Float(Density, text))),
            TorchDirOffset = Read(line, TorchDir, defaults.TorchDirOffset, int.Parse),
            NoFlicker = line.Has(NoFlicker),
            LegacyLook = line.Has(LegacyLook),
            NoSubpixel = line.Has(NoSubpixel),
            CamTau = Read(line, CamTau, defaults.CamTau, text => Float(CamTau, text)),
            EnemyBias = Read(line, Lean, defaults.EnemyBias, text => Float(Lean, text)),
            Focus = Read<(float, float)?>(line, Focus, null, text => Pair(Focus, text, part => Float(Focus, part))),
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
            MeasuredSeconds = Read(line, StressSeconds, defaults.MeasuredSeconds, text => Positive(StressSeconds, text, Seconds(StressSeconds, text))),
            WarmupSeconds = Read(line, StressWarmup, defaults.WarmupSeconds, text => NotNegative(StressWarmup, text, Seconds(StressWarmup, text))),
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

    static Point? WindowPoint(string text)
    {
        var (width, height) = Pair(Window, text, int.Parse);
        return new Point(Positive(Window, text, width), Positive(Window, text, height));
    }

    static StressSpec? Spec(string? text) => text == null ? null : StressSpec.Parse(Property(Stress), text);

    /// <summary>The name an error gives an option: the option without its dashes.</summary>
    static string Property(string option) => option.TrimStart('-');

    static float Float(string option, string text) => InputNumber.Float(Property(option), text);

    static double Seconds(string option, string text) => InputNumber.Double(Property(option), text);

    static T Positive<T>(string option, string text, T value) where T : struct, System.Numerics.INumber<T> =>
        value > T.Zero ? value : throw new InputFormatException(Property(option), $"'{text}' must be more than zero");

    static double NotNegative(string option, string text, double value) =>
        value >= 0 ? value : throw new InputFormatException(Property(option), $"'{text}' must not be negative");
}
