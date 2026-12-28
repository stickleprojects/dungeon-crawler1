namespace Game.Client.Tuning;

/// <summary>The tune names of one character (a <c>CharacterLook</c>): the same eleven settings under its own prefix.</summary>
public sealed record CharacterTuneNames
{
    /// <summary>What follows a character's prefix in the name of each setting.</summary>
    public const string GainSuffix = "_gain", GammaSuffix = "_gamma", SatSuffix = "_sat", ContrastSuffix = "_contrast";
    public const string WrapScaleSuffix = "_wrap_scale", WrapOffSuffix = "_wrap_off", MinSelfSuffix = "_min_self";
    public const string RimOnSuffix = "_rim_on", RimGainSuffix = "_rim_gain", RimSelfSuffix = "_rim_self", InnerDarkSuffix = "_inner_dark";

    public CharacterTuneNames(string prefix)
    {
        Gain = prefix + GainSuffix;
        Gamma = prefix + GammaSuffix;
        Sat = prefix + SatSuffix;
        Contrast = prefix + ContrastSuffix;
        WrapScale = prefix + WrapScaleSuffix;
        WrapOff = prefix + WrapOffSuffix;
        MinSelf = prefix + MinSelfSuffix;
        RimOn = prefix + RimOnSuffix;
        RimGain = prefix + RimGainSuffix;
        RimSelf = prefix + RimSelfSuffix;
        InnerDark = prefix + InnerDarkSuffix;
    }

    public string Gain { get; }
    public string Gamma { get; }
    public string Sat { get; }
    public string Contrast { get; }
    public string WrapScale { get; }
    public string WrapOff { get; }
    public string MinSelf { get; }
    public string RimOn { get; }
    public string RimGain { get; }
    public string RimSelf { get; }
    public string InnerDark { get; }
}

/// <summary>
/// Every tune name, defined once. They are the machine-readable keys of --tune-set, --tune-values and the tune log
/// (tools/tune/tune-values.txt), so renaming one breaks saved values files.
/// </summary>
public static class TuneNames
{
    /// <summary>The prefixes a constant name is made from, as a test's attribute arguments must be.</summary>
    public const string HeroPrefix = "hero", BansheePrefix = "banshee";

    public static readonly CharacterTuneNames Hero = new(HeroPrefix);
    public static readonly CharacterTuneNames Banshee = new(BansheePrefix);
    public static readonly CharacterTuneNames Warden = new("warden");
    public static readonly CharacterTuneNames Shade = new("shade");
    public static readonly CharacterTuneNames Coffer = new("coffer");
    public static readonly CharacterTuneNames Crawler = new("crawler");

    public const string BansheeTint = BansheePrefix + "_tint";

    public const string RimHeightThreshold = "rim_hthr";
    public const string InnerHeightThreshold = "inner_hthr";
    public const string InnerNormalThreshold = "inner_nthr";
    public const string AmbientRed = "amb_r";
    public const string AmbientGreen = "amb_g";
    public const string AmbientBlue = "amb_b";
    public const string TorchMultiplier = "torch_mul";
    public const string TorchesOn = "torches_on";
    public const string Attenuation = "atten";
    public const string Levels = "levels";
    public const string Knee = "knee";
}
