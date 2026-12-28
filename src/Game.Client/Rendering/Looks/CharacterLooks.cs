using System;
using System.Numerics;
using Game.Client.Tuning;
using Game.Core.Entities;
using Game.Client.Rendering.Sprites;

namespace Game.Client.Rendering.Looks;

/// <summary>Where a character's pictures come from: the exporter's files, or the game's own drawing (<see cref="GeneratedSheets"/>).</summary>
public enum CharacterArt { Exported, EmberWisp }

/// <summary>
/// How one kind of character is shown: the client's row for it. A new enemy is a row here, its sprite files (named by <see cref="Id"/>)
/// and, unless it is self-lit, its tune names and values.
/// </summary>
/// <param name="Kind">The kind of entity it shows.</param>
/// <param name="HpName">What its health bar says.</param>
/// <param name="RestingAnimation">Shown when it is doing nothing else.</param>
/// <param name="MovingAnimation">Shown in place of the resting one while it walks.</param>
/// <param name="BodyWidthUnits">Width of the box taps and script targets use (world units).</param>
/// <param name="BodyHeightUnits">Its height.</param>
/// <param name="ShadowRadius">Radii of the ellipsoid that casts its shadow (scene units; x and z horizontal, y up).</param>
/// <param name="Tune">The names of its look settings.</param>
/// <param name="TintTuneName">The name of its cool-tint setting; null for no tint.</param>
/// <param name="StrikeFrame">The frame of its attack (the hero's: cast) animation where the blow lands or the ball leaves. The warning
/// is then played so that this frame is reached when the wind-up ends, whatever the balance file makes it; null plays it at the sheet's own rate.</param>
/// <param name="SelfLit">It shows its own colours, drawn by the game: no light falls on it, so it has no tune settings and takes no
/// slot in the shader's look arrays.</param>
/// <param name="Art">Where its pictures come from.</param>
public sealed record CharacterLook(
    EntityKind Kind, string HpName, string RestingAnimation, string MovingAnimation, float BodyWidthUnits, float BodyHeightUnits,
    Vector3 ShadowRadius, CharacterTuneNames? Tune, string? TintTuneName = null, int? StrikeFrame = null, bool SelfLit = false,
    CharacterArt Art = CharacterArt.Exported)
{
    /// <summary>Core's look id (<see cref="EntityType.Look"/>); also the name of the exporter's JSON file and sprite sheets.</summary>
    public string Id => TypeTables.Entity(Kind).Look;

    /// <summary>Kept as a float so (int)(half * ppu) is not (int)(width * ppu) / 2.</summary>
    public float BodyHalfWidthUnits => BodyWidthUnits / 2f;
    /// <summary>The body centre's height, for the fade centre and the script targets.</summary>
    public float BodyHalfHeightUnits => BodyHeightUnits / 2f;
    /// <summary>Height of the body box on screen in internal px (it stands on the floor plane, so Cos30 foreshortens it).</summary>
    public float BodyHeightPx(float ppu) => BodyHeightUnits * ppu * Cameras.Camera.Cos30;
}

/// <summary>The table of character looks.</summary>
public static class CharacterLooks
{
    /// <summary>Slots in the light shader's look arrays; the same number as LOOKS in Lit.fx.</summary>
    public const int ShaderSlots = 5;

    // The alpha in the normal picture that tells the light shader a pixel's look slot: FirstMarkAlpha for slot 0, MarkAlphaStep less for each
    // next one (MARKFIRST and MARKSTEP in Lit.fx). All must stay below 0.75 of full alpha, which is what marks a character, and above 0.
    public const int FirstMarkAlpha = 128;
    public const int MarkAlphaStep = 26;

    /// <summary>The hero's slot on every level; <see cref="LevelLooks"/> gives out the others.</summary>
    public const int HeroSlot = 0;

    static readonly Vector3 _humanShadow = new(0.35f, 0.9f, 0.35f);
    const float HumanWidthUnits = 0.9f;
    const float HumanHeightUnits = 1.8f;

    /// <summary>The warden's body and shadow: taller and broader than a person; the radius is <see cref="Core.GameConfig.WardenWallClearance"/>.</summary>
    static readonly Vector3 _wardenShadow = new(Core.GameConfig.WardenWallClearance, 1.07f, Core.GameConfig.WardenWallClearance);
    const float WardenWidthUnits = 1.1f;
    const float WardenHeightUnits = 2.15f;
    /// <summary>The attack frame where the great blade comes down (<c>times</c> of its attack in tools/sprites/export_sprites.py).</summary>
    const int WardenStrikeFrame = 7;

    /// <summary>The cast frame where the hand is out and the ball leaves; a later one rushes the start of the cast.</summary>
    const int HeroCastFrame = 5;

    /// <summary>The coffer awake: a low, broad box; the radius is <see cref="Core.GameConfig.CofferWallClearance"/>.</summary>
    static readonly Vector3 _cofferShadow = new(Core.GameConfig.CofferWallClearance, 0.45f, Core.GameConfig.CofferWallClearance);
    const float CofferWidthUnits = 1.1f;
    const float CofferHeightUnits = 1f;

    /// <summary>A small coal; the radius is <see cref="Core.GameConfig.WispWallClearance"/>.</summary>
    static readonly Vector3 _wispShadow = new(Core.GameConfig.WispWallClearance, 0.25f, Core.GameConfig.WispWallClearance);
    /// <summary>The box a tap picks it by: wider than the coal, or a finger cannot hit it.</summary>
    const float WispWidthUnits = 0.8f;
    const float WispHeightUnits = 0.9f;

    /// <summary>The crawler: low and wide; the radius is <see cref="Core.GameConfig.CrawlerWallClearance"/>.</summary>
    static readonly Vector3 _crawlerShadow = new(Core.GameConfig.CrawlerWallClearance, 0.4f, Core.GameConfig.CrawlerWallClearance);
    const float CrawlerWidthUnits = 1.3f;
    const float CrawlerHeightUnits = 0.9f;
    /// <summary>The attack frame where its head lunges (the attack's frames in tools/sprites/slag_crawler.py).</summary>
    const int CrawlerStrikeFrame = 5;

    static readonly CharacterLook[] _looks =
    {
        new(EntityKind.Hero, "HP", Anim.IdleAnimation, Anim.WalkAnimation, HumanWidthUnits, HumanHeightUnits, _humanShadow, TuneNames.Hero, StrikeFrame: HeroCastFrame),
        new(EntityKind.Banshee, "BANSHEE", Anim.FloatAnimation, Anim.FloatAnimation, HumanWidthUnits, HumanHeightUnits, _humanShadow,
            TuneNames.Banshee, TuneNames.BansheeTint),
        new(EntityKind.HollowWarden, "HOLLOW WARDEN", Anim.IdleAnimation, Anim.WalkAnimation, WardenWidthUnits, WardenHeightUnits, _wardenShadow,
            TuneNames.Warden, StrikeFrame: WardenStrikeFrame),
        new(EntityKind.CinderShade, "CINDER SHADE", Anim.FloatAnimation, Anim.FloatAnimation, HumanWidthUnits, HumanHeightUnits, _humanShadow,
            TuneNames.Shade),
        new(EntityKind.GnashingCoffer, "GNASHING COFFER", Anim.IdleAnimation, Anim.WalkAnimation, CofferWidthUnits, CofferHeightUnits, _cofferShadow,
            TuneNames.Coffer),
        new(EntityKind.EmberWisp, "EMBER WISP", Anim.FloatAnimation, Anim.FloatAnimation, WispWidthUnits, WispHeightUnits, _wispShadow,
            Tune: null, StrikeFrame: EmberWispTexels.SwellFrames, SelfLit: true, Art: CharacterArt.EmberWisp),
        new(EntityKind.SlagCrawler, "SLAG CRAWLER", Anim.IdleAnimation, Anim.WalkAnimation, CrawlerWidthUnits, CrawlerHeightUnits, _crawlerShadow,
            TuneNames.Crawler, StrikeFrame: CrawlerStrikeFrame),
    };

    /// <summary>Every look there is, in the order the tune settings are listed. A level loads only its own (<see cref="LevelLooks"/>).</summary>
    public static ReadOnlySpan<CharacterLook> All => _looks;

    public static int MarkAlphaOf(int shaderSlot) => FirstMarkAlpha - MarkAlphaStep * shaderSlot;

    /// <summary>The look of this kind of character; throws, naming the look, for one that has none (a chest).</summary>
    public static CharacterLook Of(EntityKind kind)
    {
        foreach (var look in _looks)
            if (look.Kind == kind) return look;
        throw new ArgumentOutOfRangeException(nameof(kind), kind, $"no character look '{TypeTables.Entity(kind).Look}'");
    }
}
