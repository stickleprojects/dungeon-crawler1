using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Game.Client.Diagnostics;

namespace Game.Client;

/// <summary>
/// Android launch options: reads the intent extras (adb shell am start ... --es name value) into <see cref="Options"/>, and the screen size and
/// safe-area insets the activity measures. Takes plain values, not Android types, so it is tested on the host; Activity1 only fetches the values.
/// </summary>
public static class IntentOptions
{
    public const string Height = "height", Log = "log", CamTau = "camtau", Lean = "lean", CamLog = "camlog", Fps = "fps", Stress = "stress",
        LoadAdditive = "loadadd", Load = "load", StressDuration = "stressdur", StressWarmup = "stresswarm", NoSubpixel = "nosub";

    /// <summary>The value of the <see cref="LoadAdditive"/> extra that switches the additive probe on (anything else leaves it off).</summary>
    public const string LoadAdditiveOn = "1";
    /// <summary>The shortest measured stress run an intent can ask for (seconds): zero would divide by nothing in the summary.</summary>
    public const double MinStressSeconds = 1;

    /// <summary>Applies the extras. <paramref name="extra"/> returns the extra's text, or null when the intent has none.</summary>
    public static void Apply(Func<string, string?> extra, float density)
    {
        if (int.TryParse(extra(Height), out int height)) Options.InternalHeight = Math.Clamp(height, Options.MinInternalHeight, Options.MaxInternalHeight);
        Options.Density = density;
        if (extra(Log) != null) Options.LogCommands = true;
        if (TryFloat(extra(CamTau), out float camTau)) Options.CamTau = camTau;
        if (TryFloat(extra(Lean), out float lean)) Options.EnemyBias = lean;
        if (extra(CamLog) != null) Options.CamLog = true;
        if (extra(Fps) != null) Options.ShowFps = true;
        if (StressSpec.TryParse(extra(Stress), out var spec)) Options.Stress = spec;
        Options.LoadAdditive = extra(LoadAdditive) == LoadAdditiveOn;
        if (int.TryParse(extra(Load), out int load)) Options.StressLoad = Math.Clamp(load, Options.MinStressLoad, Options.MaxStressLoad);
        if (double.TryParse(extra(StressDuration), NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds)) Options.StressSeconds = Math.Max(MinStressSeconds, seconds);
        if (double.TryParse(extra(StressWarmup), NumberStyles.Float, CultureInfo.InvariantCulture, out double warmup)) Options.StressWarmup = Math.Max(0, warmup);
        if (extra(NoSubpixel) != null) Options.NoSubpixel = true;
    }

    /// <summary>
    /// The back buffer must be the real screen (MonoGame Android otherwise fits a 1024x704 buffer to the screen height and taps land far from what is drawn).
    /// Landscape, so the long edge is the width. A zero size (the activity could not measure) leaves the default.
    /// </summary>
    public static void ApplyScreenSize(int width, int height)
    {
        if (width <= 0 || height <= 0) return;
        Options.WindowSize = new Point(Math.Max(width, height), Math.Min(width, height));
    }

    public static void ApplySafeInsets(int left, int top, int right, int bottom)
    {
        Options.SafeLeft = left;
        Options.SafeTop = top;
        Options.SafeRight = right;
        Options.SafeBottom = bottom;
    }

    static bool TryFloat(string? text, out float value) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
