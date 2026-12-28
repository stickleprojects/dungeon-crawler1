using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Scene;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.ShaderCases;

/// <summary>The sprite shader on its own: what each of its three passes writes for one sprite, and the fade of a wall that hides the hero.</summary>
sealed class SpriteShaderCases(ShaderCanvas canvas)
{
    static readonly Color _texel = new(200, 120, 40);
    const int HalfSize = SpriteScene.SizePx / 2;

    public static IEnumerable<object> Passes => [RenderPass.Colour.TechniqueName, RenderPass.Normal.TechniqueName, RenderPass.Height.TechniqueName];

    static RenderPass PassNamed(string technique) =>
        new[] { RenderPass.Colour, RenderPass.Normal, RenderPass.Height }.Single(pass => pass.TechniqueName == technique);

    ShaderPicture[] Draw(params SpriteScene[] scenes) => canvas.DrawSprites(scenes);

    // Breaks if a pass draws a sprite's see-through surround over what is behind it, or drops its solid pixels.
    [CaseSource(nameof(Passes))]
    public void Only_the_mostly_solid_texels_are_drawn(string technique)
    {
        const int JustBelowHalf = 100, JustAboveHalf = 160;
        var scene = new SpriteScene(PassNamed(technique)) { Texel = (x, _) => new Color(255, 255, 255, x < HalfSize ? JustBelowHalf : JustAboveHalf) };

        var picture = Draw(scene)[0];

        Assert.Equal(SpriteScene.Background, picture[0, 0]);
        Assert.NotEqual(SpriteScene.Background, picture[HalfSize, 0]);
    }

    // Breaks if the colour pass changes the sprite's colour, or lets the tint reach it.
    public void The_colour_pass_writes_the_texel_as_it_is_whatever_the_tint()
    {
        const int Whole = 255; // the tint's blue marks a faded wall (WallFadeTint); 255 and 0 mark none
        var scene = new SpriteScene(RenderPass.Colour) { Texel = (_, _) => _texel, Tint = new Color(10, 20, Whole, 40) };

        Assert.Equal(_texel, Draw(scene)[0].Centre);
    }

    // Breaks if the normal pass changes the normal, or loses the tint's alpha that marks a character for the light shader.
    [CaseData(SpritePasses.HeroNormalMarkAlpha)]
    [CaseData(SpritePasses.FirstMonsterNormalMarkAlpha)]
    [CaseData(byte.MaxValue)]
    public void The_normal_pass_writes_the_normal_with_the_mark_from_the_tint(int markAlpha)
    {
        var scene = new SpriteScene(RenderPass.Normal) { Texel = (_, _) => _texel, Tint = new Color(255, 255, 255, markAlpha) };

        Assert.Equal(new Color(_texel.R, _texel.G, _texel.B, (byte)markAlpha), Draw(scene)[0].Centre);
    }

    // Height pass: tint red scales the sprite's height, tint green lifts it (SpritePasses.HeightTint).
    static SpriteScene Height(int texel, int scale, int lift) => new(RenderPass.Height)
    {
        Texel = (_, _) => new Color(texel, texel, texel),
        Tint = new Color(scale, lift, 0),
    };

    // Breaks if the height pass no longer scales the sprite's height by the tint's red.
    public void The_height_pass_scales_the_texel_by_the_tint()
    {
        var centre = Draw(Height(texel: 200, scale: 128, lift: 0))[0].Centre;

        Assert.InRange(centre.R, 200 * 128 / 255 - 1, 200 * 128 / 255 + 1);
    }

    // Breaks if a floating sprite's lift is lost, and it is lit as if it stood on the floor.
    public void The_height_pass_adds_the_lift_from_the_tint()
    {
        var pictures = Draw(Height(texel: 100, scale: 255, lift: 60), Height(texel: 100, scale: 255, lift: 0));

        Assert.InRange(pictures[0].Centre.R - pictures[1].Centre.R, 59, 61);
    }

    static SpriteScene Faded(RenderPass pass, SpriteFade fade) => new(pass) { Fade = fade };

    static int Drawn(ShaderPicture picture) => picture.Pixels.Count(pixel => pixel != SpriteScene.Background);

    // The whole sprite is in the inner part of this hole, in its outer ring, or outside it.
    static readonly SpriteFade _inner = new(new Vector2(HalfSize), 100f);
    static readonly SpriteFade _ring = new(new Vector2(-100f, HalfSize), 150f);
    static readonly SpriteFade _outside = new(new Vector2(-100f, HalfSize), 50f);

    // Breaks if the hole in a hiding wall does not thin it, or thins it no more towards the middle.
    public void The_fade_drops_more_of_a_wall_towards_the_middle_of_the_hole()
    {
        var pictures = Draw(Faded(RenderPass.Colour, _inner), Faded(RenderPass.Colour, _ring), Faded(RenderPass.Colour, _outside));

        Assert.InRange(Drawn(pictures[0]), 1, Drawn(pictures[1]) - 1);
        Assert.InRange(Drawn(pictures[1]), 1, Drawn(pictures[2]) - 1);
    }

    // Breaks if a wall outside the hole loses pixels.
    public void A_wall_outside_the_hole_is_drawn_whole()
    {
        Assert.Equal(SpriteScene.SizePx * SpriteScene.SizePx, Drawn(Draw(Faded(RenderPass.Colour, _outside))[0]));
    }

    // Breaks if walls are thinned while the fade is off.
    public void With_the_fade_off_the_hole_is_ignored()
    {
        var picture = Draw(Faded(RenderPass.Colour, _inner) with { FadeOn = false })[0];

        Assert.Equal(SpriteScene.SizePx * SpriteScene.SizePx, Drawn(picture));
    }

    // Breaks if the passes drop different pixels: what shows through the wall is then lit with the wall's normal or height.
    public void Every_pass_drops_the_same_pixels_of_a_faded_wall()
    {
        var pictures = Draw(Faded(RenderPass.Colour, _inner), Faded(RenderPass.Normal, _inner), Faded(RenderPass.Height, _inner));

        var dropped = pictures.Select(picture => picture.Pixels.Select(pixel => pixel == SpriteScene.Background).ToArray()).ToArray();
        Assert.Equal(dropped[0], dropped[1]);
        Assert.Equal(dropped[0], dropped[2]);
    }

    static SpriteScene SeeThrough(RenderPass pass) => new(pass) { SeeThrough = true };

    static bool[] Dropped(ShaderPicture picture) => picture.Pixels.Select(pixel => pixel == SpriteScene.Background).ToArray();

    // Breaks if a wall that hides something is not thinned, or not by three pixels in four, in any pass.
    [CaseSource(nameof(Passes))]
    public void A_see_through_wall_keeps_one_pixel_in_four(string technique)
    {
        var picture = Draw(SeeThrough(PassNamed(technique)))[0];

        Assert.Equal(SpriteScene.SizePx * SpriteScene.SizePx / 4, Drawn(picture));
    }

    // Breaks if the passes drop different pixels of a see-through wall.
    public void Every_pass_drops_the_same_pixels_of_a_see_through_wall()
    {
        var pictures = Draw(SeeThrough(RenderPass.Colour), SeeThrough(RenderPass.Normal), SeeThrough(RenderPass.Height));

        Assert.Equal(Dropped(pictures[0]), Dropped(pictures[1]));
        Assert.Equal(Dropped(pictures[0]), Dropped(pictures[2]));
    }

    // Breaks if the dither follows the sprite rather than the screen: walls in a row would then drop different pixels and add up.
    public void A_see_through_wall_keeps_the_same_screen_pixels_wherever_it_stands()
    {
        var pictures = Draw(SeeThrough(RenderPass.Colour), SeeThrough(RenderPass.Colour) with { Left = 1 });

        var overlap = Enumerable.Range(0, SpriteScene.SizePx * SpriteScene.SizePx).Where(i => i % SpriteScene.SizePx > 0).ToArray();
        var first = Dropped(pictures[0]);
        var moved = Dropped(pictures[1]);
        Assert.Equal(overlap.Select(i => first[i]), overlap.Select(i => moved[i]));
    }

    // Breaks if the floor under a faded wall takes light: a light on the far side of the wall then shows through it.
    public void The_floor_under_a_faded_wall_faces_down_and_is_drawn_whole()
    {
        var pictures = Draw(new SpriteScene(RenderPass.Normal) { Texel = (_, _) => _texel, UnderWall = true }, SeeThrough(RenderPass.Colour) with { SeeThrough = false, UnderWall = true });

        Assert.InRange(pictures[0].Centre.G, 0, 1);
        Assert.InRange(pictures[0].Centre.R, 127, 128);
        Assert.Equal(SpriteScene.SizePx * SpriteScene.SizePx, Drawn(pictures[1]));
    }

    static SpriteScene Dissolving(RenderPass pass, float share) => new(pass) { Dissolve = share };

    // Breaks if a fading corpse thins by steps other than the share asked for, or never goes altogether.
    [CaseData(0f, 256)]
    [CaseData(0.25f, 192)]
    [CaseData(0.5f, 128)]
    [CaseData(0.75f, 64)]
    [CaseData(1f, 0)]
    public void A_dissolving_sprite_keeps_the_share_not_yet_gone(float share, int kept)
    {
        Assert.Equal(kept, Drawn(Draw(Dissolving(RenderPass.Colour, share))[0]));
    }

    // Breaks if the passes drop different pixels of a corpse: the floor showing through is then lit with the corpse's normal or height.
    public void Every_pass_drops_the_same_pixels_of_a_dissolving_sprite()
    {
        const float Half = 0.5f;
        var pictures = Draw(Dissolving(RenderPass.Colour, Half), Dissolving(RenderPass.Normal, Half), Dissolving(RenderPass.Height, Half));

        var dropped = pictures.Select(picture => picture.Pixels.Select(pixel => pixel == SpriteScene.Background).ToArray()).ToArray();
        Assert.Equal(dropped[0], dropped[1]);
        Assert.Equal(dropped[0], dropped[2]);
    }
}
