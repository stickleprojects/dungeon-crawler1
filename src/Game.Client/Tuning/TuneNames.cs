namespace Game.Client.Tuning;

/// <summary>The tune names of one character (a <c>CharacterLook</c>): the same eleven settings under its own prefix.</summary>
public sealed record CharacterTuneNames(
    string Gain,
    string Gamma,
    string Sat,
    string Contrast,
    string WrapScale,
    string WrapOff,
    string MinSelf,
    string RimOn,
    string RimGain,
    string RimSelf,
    string InnerDark);

/// <summary>
/// Every tune name, defined once. They are the machine-readable keys of --tune-set, --tune-values and the tune log
/// (tools/tune/tune-values.txt), so renaming one breaks saved values files.
/// </summary>
public static class TuneNames
{
    public const string HeroGain = "hero_gain";
    public const string HeroGamma = "hero_gamma";
    public const string HeroSat = "hero_sat";
    public const string HeroContrast = "hero_contrast";
    public const string HeroWrapScale = "hero_wrap_scale";
    public const string HeroWrapOff = "hero_wrap_off";
    public const string HeroMinSelf = "hero_min_self";
    public const string HeroRimOn = "hero_rim_on";
    public const string HeroRimGain = "hero_rim_gain";
    public const string HeroRimSelf = "hero_rim_self";
    public const string HeroInnerDark = "hero_inner_dark";

    public const string BansheeGain = "banshee_gain";
    public const string BansheeGamma = "banshee_gamma";
    public const string BansheeSat = "banshee_sat";
    public const string BansheeContrast = "banshee_contrast";
    public const string BansheeWrapScale = "banshee_wrap_scale";
    public const string BansheeWrapOff = "banshee_wrap_off";
    public const string BansheeMinSelf = "banshee_min_self";
    public const string BansheeRimOn = "banshee_rim_on";
    public const string BansheeRimGain = "banshee_rim_gain";
    public const string BansheeRimSelf = "banshee_rim_self";
    public const string BansheeInnerDark = "banshee_inner_dark";

    public const string BansheeTint = "banshee_tint";

    public const string WardenGain = "warden_gain";
    public const string WardenGamma = "warden_gamma";
    public const string WardenSat = "warden_sat";
    public const string WardenContrast = "warden_contrast";
    public const string WardenWrapScale = "warden_wrap_scale";
    public const string WardenWrapOff = "warden_wrap_off";
    public const string WardenMinSelf = "warden_min_self";
    public const string WardenRimOn = "warden_rim_on";
    public const string WardenRimGain = "warden_rim_gain";
    public const string WardenRimSelf = "warden_rim_self";
    public const string WardenInnerDark = "warden_inner_dark";

    public const string ShadeGain = "shade_gain";
    public const string ShadeGamma = "shade_gamma";
    public const string ShadeSat = "shade_sat";
    public const string ShadeContrast = "shade_contrast";
    public const string ShadeWrapScale = "shade_wrap_scale";
    public const string ShadeWrapOff = "shade_wrap_off";
    public const string ShadeMinSelf = "shade_min_self";
    public const string ShadeRimOn = "shade_rim_on";
    public const string ShadeRimGain = "shade_rim_gain";
    public const string ShadeRimSelf = "shade_rim_self";
    public const string ShadeInnerDark = "shade_inner_dark";

    public const string CofferGain = "coffer_gain";
    public const string CofferGamma = "coffer_gamma";
    public const string CofferSat = "coffer_sat";
    public const string CofferContrast = "coffer_contrast";
    public const string CofferWrapScale = "coffer_wrap_scale";
    public const string CofferWrapOff = "coffer_wrap_off";
    public const string CofferMinSelf = "coffer_min_self";
    public const string CofferRimOn = "coffer_rim_on";
    public const string CofferRimGain = "coffer_rim_gain";
    public const string CofferRimSelf = "coffer_rim_self";
    public const string CofferInnerDark = "coffer_inner_dark";

    public const string CrawlerGain = "crawler_gain";
    public const string CrawlerGamma = "crawler_gamma";
    public const string CrawlerSat = "crawler_sat";
    public const string CrawlerContrast = "crawler_contrast";
    public const string CrawlerWrapScale = "crawler_wrap_scale";
    public const string CrawlerWrapOff = "crawler_wrap_off";
    public const string CrawlerMinSelf = "crawler_min_self";
    public const string CrawlerRimOn = "crawler_rim_on";
    public const string CrawlerRimGain = "crawler_rim_gain";
    public const string CrawlerRimSelf = "crawler_rim_self";
    public const string CrawlerInnerDark = "crawler_inner_dark";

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

    public static readonly CharacterTuneNames Hero = new(
        Gain: HeroGain, Gamma: HeroGamma, Sat: HeroSat, Contrast: HeroContrast, WrapScale: HeroWrapScale, WrapOff: HeroWrapOff,
        MinSelf: HeroMinSelf, RimOn: HeroRimOn, RimGain: HeroRimGain, RimSelf: HeroRimSelf, InnerDark: HeroInnerDark);

    public static readonly CharacterTuneNames Banshee = new(
        Gain: BansheeGain, Gamma: BansheeGamma, Sat: BansheeSat, Contrast: BansheeContrast, WrapScale: BansheeWrapScale, WrapOff: BansheeWrapOff,
        MinSelf: BansheeMinSelf, RimOn: BansheeRimOn, RimGain: BansheeRimGain, RimSelf: BansheeRimSelf, InnerDark: BansheeInnerDark);

    public static readonly CharacterTuneNames Warden = new(
        Gain: WardenGain, Gamma: WardenGamma, Sat: WardenSat, Contrast: WardenContrast, WrapScale: WardenWrapScale, WrapOff: WardenWrapOff,
        MinSelf: WardenMinSelf, RimOn: WardenRimOn, RimGain: WardenRimGain, RimSelf: WardenRimSelf, InnerDark: WardenInnerDark);

    public static readonly CharacterTuneNames Shade = new(
        Gain: ShadeGain, Gamma: ShadeGamma, Sat: ShadeSat, Contrast: ShadeContrast, WrapScale: ShadeWrapScale, WrapOff: ShadeWrapOff,
        MinSelf: ShadeMinSelf, RimOn: ShadeRimOn, RimGain: ShadeRimGain, RimSelf: ShadeRimSelf, InnerDark: ShadeInnerDark);

    public static readonly CharacterTuneNames Coffer = new(
        Gain: CofferGain, Gamma: CofferGamma, Sat: CofferSat, Contrast: CofferContrast, WrapScale: CofferWrapScale, WrapOff: CofferWrapOff,
        MinSelf: CofferMinSelf, RimOn: CofferRimOn, RimGain: CofferRimGain, RimSelf: CofferRimSelf, InnerDark: CofferInnerDark);

    public static readonly CharacterTuneNames Crawler = new(
        Gain: CrawlerGain, Gamma: CrawlerGamma, Sat: CrawlerSat, Contrast: CrawlerContrast, WrapScale: CrawlerWrapScale, WrapOff: CrawlerWrapOff,
        MinSelf: CrawlerMinSelf, RimOn: CrawlerRimOn, RimGain: CrawlerRimGain, RimSelf: CrawlerRimSelf, InnerDark: CrawlerInnerDark);
}
