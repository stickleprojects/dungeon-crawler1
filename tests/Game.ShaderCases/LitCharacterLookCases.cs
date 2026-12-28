using System;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Scene;
using Game.Client.Tuning;
using Microsoft.Xna.Framework;
using Xunit;
using static Game.ShaderCases.ShaderPicture;

namespace Game.ShaderCases;

/// <summary>
/// The character look in the light shader (wrap lighting, grading, rim and inner lines): two pictures that differ in one tune value.
/// No colour is pinned, only brighter, darker or the same, so tuning the look does not break these.
/// </summary>
sealed class LitCharacterLookCases(ShaderCanvas canvas)
{
    const int Hero = SpritePasses.HeroNormalMarkAlpha, Banshee = SpritePasses.FirstMonsterNormalMarkAlpha, Scenery = byte.MaxValue;
    const int Middle = LitScene.SizePx / 2;
    const int LeftOfMiddle = Middle - 1; // the last pixel of the left half, so it has a neighbour in the right half
    const int FarFromMiddle = Middle / 2;

    // Attribute arguments must be constants, so these are put together from the constant parts.
    const string HeroGain = TuneNames.HeroPrefix + CharacterTuneNames.GainSuffix;
    const string HeroGamma = TuneNames.HeroPrefix + CharacterTuneNames.GammaSuffix;
    const string HeroMinSelf = TuneNames.HeroPrefix + CharacterTuneNames.MinSelfSuffix;
    const string HeroRimGain = TuneNames.HeroPrefix + CharacterTuneNames.RimGainSuffix;
    const string HeroRimSelf = TuneNames.HeroPrefix + CharacterTuneNames.RimSelfSuffix;
    const string BansheeGain = TuneNames.BansheePrefix + CharacterTuneNames.GainSuffix;
    static readonly Color _midGrey = new(128, 128, 128);
    // Over the middle pixel, so it grazes a surface that faces sideways.
    static readonly Vector3 _overhead = LitScene.MiddleOfTheFloor + Vector3.Up;
    static readonly Vector3 _sideways = Vector3.UnitX;

    /// <summary>Every pixel of one kind, mid grey under plain ambient light.</summary>
    static LitScene Surface(int markAlpha, params TuneSetting[] look) => new()
    {
        Colour = (_, _) => _midGrey,
        Normal = (_, _) => LitScene.NormalTexel(LitScene.Up, markAlpha),
        Look = [new(TuneNames.AmbientRed, 0.5f), new(TuneNames.AmbientGreen, 0.5f), new(TuneNames.AmbientBlue, 0.5f), new(TuneNames.Levels, LitScene.FineSteps), .. look],
    };

    ShaderPicture[] Draw(params LitScene[] scenes) => canvas.DrawLit(scenes);

    static LitScene Grazed(int markAlpha, float wrapOffset) => Surface(markAlpha, new TuneSetting(TuneNames.Hero.WrapOff, wrapOffset)) with
    {
        Normal = (_, _) => LitScene.NormalTexel(_sideways, markAlpha),
        Lights = LitScene.LightsOf((_overhead, Vector3.One)),
    };

    // Breaks if characters lose the wrap lighting that lets a light reach past their side.
    public void A_light_grazing_a_character_lights_it_by_the_wrap_offset()
    {
        var pictures = Draw(Grazed(Hero, wrapOffset: 0.5f), Grazed(Hero, wrapOffset: 0f));

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
    }

    // Breaks if wrap lighting reaches scenery.
    public void The_wrap_offset_does_not_light_scenery()
    {
        var pictures = Draw(Grazed(Scenery, wrapOffset: 0.5f), Grazed(Scenery, wrapOffset: 0f));

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    // Breaks if the named tune value no longer reaches the character's pixels, or works the other way round.
    [CaseData(HeroGain, 1f, 1.5f)]
    [CaseData(HeroMinSelf, 0f, 1f)]
    [CaseData(HeroGamma, 2f, 1f)]
    public void Changing_a_hero_setting_brightens_the_hero(string name, float darker, float brighter)
    {
        var pictures = Draw(Surface(Hero, new TuneSetting(name, brighter)), Surface(Hero, new TuneSetting(name, darker)));

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
    }

    // Breaks if the wrap scale stops multiplying the angle of the light.
    public void A_larger_wrap_scale_lights_a_facing_character_more()
    {
        LitScene Lit(float scale) => Surface(Hero, new TuneSetting(TuneNames.Hero.WrapScale, scale), new TuneSetting(TuneNames.Hero.WrapOff, 0f))
            with
        { Lights = LitScene.LightsOf((_overhead, Vector3.One)) };

        var pictures = Draw(Lit(1f), Lit(0.2f));

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
    }

    // Breaks if contrast no longer spreads colours away from the middle: light colours up, dark colours down.
    [CaseData(200, 1)]
    [CaseData(60, -1)]
    public void Contrast_pushes_a_colour_away_from_the_middle(int grey, int expectedSign)
    {
        LitScene With(float contrast) => Surface(Hero, new TuneSetting(TuneNames.Hero.Contrast, contrast))
            with
        { Colour = (_, _) => new Color(grey, grey, grey) };

        var pictures = Draw(With(1.8f), With(1f));

        Assert.Equal(expectedSign, Math.Sign(Brightness(pictures[0].Centre) - Brightness(pictures[1].Centre)));
    }

    // Breaks if a character's saturation setting no longer drains its colour.
    public void No_hero_saturation_draws_the_hero_grey()
    {
        var coloured = Surface(Hero, new TuneSetting(TuneNames.Hero.Sat, 0f)) with { Colour = (_, _) => new Color(200, 80, 40) };

        var centre = Draw(coloured)[0].Centre;

        Assert.InRange(centre.R - centre.B, -1, 1);
    }

    // Breaks if the hero's and the banshee's settings are swapped or shared.
    [CaseData(HeroGain, Hero, Banshee)]
    [CaseData(BansheeGain, Banshee, Hero)]
    [CaseData(HeroGain, Hero, Scenery)]
    public void A_character_setting_changes_only_its_own_pixels(string name, int changed, int unchanged)
    {
        var brighter = new TuneSetting(name, 1.5f);

        var pictures = Draw(Surface(changed, brighter), Surface(changed), Surface(unchanged, brighter), Surface(unchanged));

        Assert.NotEqual(pictures[1].Centre, pictures[0].Centre);
        Assert.Equal(pictures[3].Centre, pictures[2].Centre);
    }

    // Breaks if the shader reads a slot other than the one the mark in the normal picture names, including the slots no character uses yet.
    [CaseData(0)]
    [CaseData(1)]
    [CaseData(2)]
    [CaseData(3)]
    [CaseData(4)]
    public void A_mark_reads_the_settings_of_its_own_slot(int slot)
    {
        LitScene With(float gain) => Surface(CharacterLooks.MarkAlphaOf(slot), new TuneSetting(HeroGain, gain)) with { HeroLookSlot = slot };

        var pictures = Draw(With(1.5f), With(1f));

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
    }

    // Breaks if the banshee's cool tint is lost: less red and more blue.
    public void The_banshee_tint_turns_the_banshee_cooler()
    {
        var pictures = Draw(Surface(Banshee, new TuneSetting(TuneNames.BansheeTint, 1f)), Surface(Banshee, new TuneSetting(TuneNames.BansheeTint, 0f)));

        Assert.True(pictures[0].Centre.R < pictures[1].Centre.R);
        Assert.True(pictures[0].Centre.B > pictures[1].Centre.B);
    }

    /// <summary>A hero on the left half and scenery on the right, so the middle column is the hero's outline.</summary>
    static LitScene Outline(params TuneSetting[] look) => Surface(Hero, look) with
    {
        Normal = (x, _) => LitScene.NormalTexel(LitScene.Up, x < Middle ? Hero : Scenery),
    };

    /// <summary>A hero all over, high on the left half and on the floor on the right: an outline against a much lower neighbour.</summary>
    static LitScene Ledge(params TuneSetting[] look) => Surface(Hero, look) with { HeightUnits = (x, _) => x < Middle ? 1f : 0f };

    // Breaks if the rim is not found, or is not limited to the outline.
    [CaseData(HeroRimGain, 1f, 2f, false)]
    [CaseData(HeroRimSelf, 0f, 0.5f, false)]
    [CaseData(HeroRimGain, 1f, 2f, true)]
    public void A_rim_setting_brightens_the_outline_and_not_the_inside(string name, float off, float on, bool againstLowerNeighbour)
    {
        Func<TuneSetting[], LitScene> shape = againstLowerNeighbour ? Ledge : Outline;

        var pictures = Draw(shape([new(name, on)]), shape([new(name, off)]));

        Assert.True(Brightness(pictures[0][LeftOfMiddle, Middle]) > Brightness(pictures[1][LeftOfMiddle, Middle]));
        Assert.Equal(pictures[1][FarFromMiddle, Middle], pictures[0][FarFromMiddle, Middle]);
    }

    // Breaks if the rim cannot be turned off.
    public void With_the_rim_off_the_rim_gain_changes_nothing()
    {
        var off = new TuneSetting(TuneNames.Hero.RimOn, 0f);

        var pictures = Draw(Outline(off, new(HeroRimGain, 2f)), Outline(off, new(HeroRimGain, 1f)));

        Assert.Equal(pictures[1].Pixels, pictures[0].Pixels);
    }

    // Breaks if no line is drawn where a character's own surface turns or steps, or the line spreads beyond that edge.
    [CaseData(true)]
    [CaseData(false)]
    public void The_inner_line_darkens_an_edge_within_a_character_and_not_the_rest(bool turns)
    {
        const float SmallStepUnits = 0.3f; // above the inner threshold, below the rim threshold
        LitScene Edged(float darken)
        {
            var scene = Surface(Hero, new TuneSetting(TuneNames.Hero.InnerDark, darken));
            return turns
                ? scene with { Normal = (x, _) => LitScene.NormalTexel(x < Middle ? LitScene.Up : _sideways, Hero) }
                : scene with { HeightUnits = (x, _) => x < Middle ? 0f : SmallStepUnits };
        }

        var pictures = Draw(Edged(0.8f), Edged(0f));

        Assert.True(Brightness(pictures[0][LeftOfMiddle, Middle]) < Brightness(pictures[1][LeftOfMiddle, Middle]));
        Assert.Equal(pictures[1][FarFromMiddle, Middle], pictures[0][FarFromMiddle, Middle]);
    }
}
