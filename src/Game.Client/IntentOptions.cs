using System;
using Microsoft.Xna.Framework;
using Game.Client.Diagnostics.Stress;
using Game.Client.Launch;
using Game.Core.Balancing;

namespace Game.Client;

/// <summary>
/// Android launch options: reads the intent extras (adb shell am start ... --es name value) and the screen size the activity measures into
/// <see cref="GameOptions"/>. Takes plain values, not Android types, so it is tested on the host; Activity1 only fetches the values.
/// A value that cannot be read throws <see cref="InputFormatException"/> naming the extra.
/// </summary>
public static class IntentOptions
{
    public const string Height = "height", Log = "log", CamTau = "camtau", Lean = "lean", CamLog = "camlog", Fps = "fps", Stress = "stress",
        LoadAdditive = "loadadd", Load = "load", StressDuration = "stressdur", StressWarmup = "stresswarm", NoSubpixel = "nosub", StrictMaps = "strictmaps", Map = "map",
        Seed = "seed", DifficultyChoice = "difficulty", HeroStartState = "hero";

    /// <summary>The values of the <see cref="LoadAdditive"/> extra that switch the additive probe on and off.</summary>
    public const string LoadAdditiveOn = "1", LoadAdditiveOff = "0";
    /// <summary>The shortest measured stress run an intent can ask for (seconds): zero would divide by nothing in the summary.</summary>
    public const double MinStressSeconds = 1;

    /// <summary>The options the extras ask for. <paramref name="extra"/> returns the extra's text, or null when the intent has none.</summary>
    /// <param name="density">Pixels per dp.</param>
    /// <param name="screenWidth">The real screen in pixels, either way round; 0 when it could not be measured.</param>
    /// <param name="screenHeight">The other side of the screen.</param>
    public static GameOptions Read(Func<string, string?> extra, float density, int screenWidth, int screenHeight)
    {
        var render = new RenderOptions();
        var stress = new StressOptions();
        return new GameOptions
        {
            Run = new RunOptions
            {
                StrictMaps = extra(StrictMaps) != null,
                MapFile = extra(Map),
                Seed = Number<ulong?>(extra, Seed, null, text => ulong.Parse(text)),
                Difficulty = ReadDifficulty(extra(DifficultyChoice)),
                HeroStartStateJson = extra(HeroStartState),
            },
            Render = render with
            {
                InternalHeightPx = Number(extra, Height, render.InternalHeightPx, text => RenderOptions.ClampInternalHeight(int.Parse(text))),
                WindowSize = Landscape(screenWidth, screenHeight),
                Density = density,
                CamTau = Number(extra, CamTau, render.CamTau, text => InputNumber.Float(CamTau, text)),
                EnemyBias = Number(extra, Lean, render.EnemyBias, text => InputNumber.Float(Lean, text)),
                NoSubpixel = extra(NoSubpixel) != null,
            },
            Stress = stress with
            {
                Spec = Spec(extra(Stress)),
                Load = Number(extra, Load, stress.Load, text => StressOptions.ClampLoad(int.Parse(text))),
                LoadAdditive = Additive(extra(LoadAdditive)),
                MeasuredSeconds = Number(extra, StressDuration, stress.MeasuredSeconds, text => Math.Max(MinStressSeconds, InputNumber.Double(StressDuration, text))),
                WarmupSeconds = Number(extra, StressWarmup, stress.WarmupSeconds, text => Math.Max(0, InputNumber.Double(StressWarmup, text))),
            },
            Diagnostics = new DiagnosticsOptions
            {
                LogCommands = extra(Log) != null,
                CamLog = extra(CamLog) != null,
                ShowFps = extra(Fps) != null,
            },
        };
    }

    /// <summary>
    /// The back buffer must be the real screen (MonoGame Android otherwise fits a 1024x704 buffer to the screen height and taps land far from what is drawn).
    /// Landscape, so the long edge is the width. Null (the default size) when the activity could not measure.
    /// </summary>
    static Point? Landscape(int width, int height)
    {
        if (width <= 0 || height <= 0) return null;
        return new Point(Math.Max(width, height), Math.Min(width, height));
    }

    static T Number<T>(Func<string, string?> extra, string name, T fallback, Func<string, T> convert)
    {
        string? text = extra(name);
        if (text == null) return fallback;
        return InputNumber.Convert(name, text, convert);
    }

    static Difficulty? ReadDifficulty(string? text)
    {
        if (text == null) return null;
        return Difficulties.TryParse(text, out var difficulty) ? difficulty
            : throw new InputFormatException(DifficultyChoice, $"'{text}' is not {Difficulties.Choices}");
    }

    static StressSpec? Spec(string? text) => text == null ? null : StressSpec.Parse(Stress, text);

    static bool Additive(string? text) => text switch
    {
        null or LoadAdditiveOff => false,
        LoadAdditiveOn => true,
        _ => throw new InputFormatException(LoadAdditive, $"'{text}' is not {LoadAdditiveOn} or {LoadAdditiveOff}"),
    };
}
