using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Game.Client.Rendering.SceneMetrics;

namespace Game.Client.Rendering;

/// <summary>
/// Draws the draw list's sprites into one target per pass (colour, normal, height) with the sprite shader, the faded walls and
/// fading corpses among them.
/// It needs a graphics device, so it has no unit tests: the screenshots and the sprite shader cases are its test.
/// </summary>
sealed class SpritePasses
{
    const float MaxTexelValue = 255f; // largest value of one 8-bit channel

    // Normal pass: the colour of a surface facing the viewer (0.5, 0.5, 1 in the 0..255 normal encoding), and the alpha that
    // marks a character in it with its look slot (CharacterLooks.MarkAlphaOf; the lit shader reads it).
    static readonly Color _flatNormalColour = new(128, 128, 255);
    internal const int HeroNormalMarkAlpha = CharacterLooks.FirstMarkAlpha - CharacterLooks.MarkAlphaStep * CharacterLooks.HeroSlot;
    internal const int FirstMonsterNormalMarkAlpha = CharacterLooks.FirstMarkAlpha - CharacterLooks.MarkAlphaStep * (CharacterLooks.HeroSlot + 1);
    /// <summary>The normal picture's alpha for a pixel that shows its own colour, unlit. Lit.fx has the same value; a character's marks are all far below it.</summary>
    internal const int SelfLitNormalMarkAlpha = 215;
    const byte FullAlpha = 255;

    // Parameters of Sprite.fx that the wall fade and a fading corpse set.
    const string FadeOnParameter = "FadeOn";
    const string DissolveParameter = "Dissolve";
    const string TexSizeParameter = "TexSize";
    const string WallTexWidthParameter = "WallTexWidth";

    readonly GraphicsDevice _graphicsDevice;
    readonly SpriteBatch _spriteBatch;
    readonly Effect _spriteEffect;

    public SpritePasses(GraphicsDevice graphicsDevice, SpriteBatch spriteBatch, Effect spriteEffect)
    {
        _graphicsDevice = graphicsDevice;
        _spriteBatch = spriteBatch;
        _spriteEffect = spriteEffect;
    }

    /// <summary>Clears <paramref name="target"/> and draws one pass of the floor and standing items into it.</summary>
    public void Draw(RenderTarget2D target, RenderPass pass, DrawListBuilder<Sheet> drawList)
    {
        _graphicsDevice.SetRenderTarget(target);
        _graphicsDevice.Clear(pass == RenderPass.Normal ? _flatNormalColour : Color.Black);
        _spriteEffect.CurrentTechnique = _spriteEffect.Techniques[pass.TechniqueName];
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
        _spriteEffect.Parameters[DissolveParameter]?.SetValue(CorpseFade.Whole);
        _spriteEffect.Parameters[WallTexWidthParameter]?.SetValue((float)SeeThroughWallWidth(drawList.StandingItems));
        BeginSprites();
        // By index: foreach over the interface would allocate an enumerator every pass.
        var floor = drawList.FloorItems;
        for (int i = 0; i < floor.Count; i++) DrawItem(floor[i], pass);
        var standing = drawList.StandingItems;
        for (int i = 0; i < standing.Count; i++)
        {
            var item = standing[i];
            if (item.IsFaded) DrawFadedItem(item, pass);
            else if (item.Dissolved > CorpseFade.Whole) DrawDissolvingItem(item, pass);
            else DrawItem(item, pass);
        }
        _spriteBatch.End();
    }

    /// <summary>The texture width the see-through walls share, 0 when there are none: they stay in one batch, so it is set once for all.</summary>
    static int SeeThroughWallWidth(IReadOnlyList<DrawItem<Sheet>> standing)
    {
        int width = 0;
        for (int i = 0; i < standing.Count; i++)
        {
            if (!standing[i].IsSeeThrough) continue;
            int next = standing[i].Frame.Source.W;
            if (width != 0 && next != width) throw new InvalidOperationException($"wall sprites of different widths cannot fade together: {width} and {next} px");
            width = next;
        }
        return width;
    }

    /// <summary>A wall faded round the hero is drawn in its own batch, because the fade parameters belong to that one sprite.</summary>
    void DrawFadedItem(DrawItem<Sheet> item, RenderPass pass)
    {
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(1f);
        _spriteEffect.Parameters["SpriteOrigin"]?.SetValue(new Vector2(item.TopLeft.X, item.TopLeft.Y));
        _spriteEffect.Parameters[TexSizeParameter]?.SetValue(new Vector2(item.Frame.Source.W, item.Frame.Source.H));
        _spriteEffect.Parameters["FadeCentre"]?.SetValue(new Vector2(item.FadeCentre.X, item.FadeCentre.Y));
        _spriteEffect.Parameters["FadeRadius"]?.SetValue(item.FadeRadius);
        BeginSprites();
        DrawItem(item, pass);
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
        BeginSprites();
    }

    /// <summary>A fading corpse is drawn in its own batch too. The dither counts in the sheet's texels, so it stays put on the body.</summary>
    void DrawDissolvingItem(DrawItem<Sheet> item, RenderPass pass)
    {
        _spriteBatch.End();
        var texture = pass.SheetTexture(item.Frame.Sheet);
        _spriteEffect.Parameters[DissolveParameter]?.SetValue(item.Dissolved);
        _spriteEffect.Parameters[TexSizeParameter]?.SetValue(new Vector2(texture.Width, texture.Height));
        BeginSprites();
        DrawItem(item, pass);
        _spriteBatch.End();
        _spriteEffect.Parameters[DissolveParameter]?.SetValue(CorpseFade.Whole);
        BeginSprites();
    }

    void BeginSprites() => _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteEffect);

    void DrawItem(DrawItem<Sheet> item, RenderPass pass)
    {
        var texture = pass.SheetTexture(item.Frame.Sheet);
        var tint = Color.White;
        // Character mark in the normal pass.
        if (pass == RenderPass.Normal && item.IsCharacter) tint = new Color(FullAlpha, FullAlpha, FullAlpha, (byte)CharacterLooks.MarkAlphaOf(item.LookSlot));
        if (pass == RenderPass.Normal && item.SelfLit) tint = new Color(FullAlpha, FullAlpha, FullAlpha, (byte)SelfLitNormalMarkAlpha);
        if (pass == RenderPass.Height) tint = HeightTint(item);
        if (item.IsSeeThrough) tint.B = WallFadeTint.Of(item.TopLeft.X, item.TopLeft.Y, item.Frame.Source.H);
        if (item.IsUnderWall) tint.B = WallFadeTint.UnderWall;
        _spriteBatch.Draw(texture, new Vector2(item.TopLeft.X, item.TopLeft.Y), new Rectangle(item.Frame.Source.X, item.Frame.Source.Y, item.Frame.Source.W, item.Frame.Source.H), tint);
    }

    /// <summary>Height pass colour: red is the sprite's height, green its lift off the floor, both as 0..MaxWallHeightUnits units over 0..255.</summary>
    static Color HeightTint(DrawItem<Sheet> item)
    {
        byte spriteHeight = EncodeSpriteHeight(item.Frame.Scale);
        byte lift = EncodeSpriteHeight(item.Lift);
        return new Color(spriteHeight, lift, (byte)0, FullAlpha);
    }

    /// <summary>Sprite height or lift to a byte, rounding half to even (MathF.Round) and clamping; the screenshots depend on this rounding.</summary>
    static byte EncodeSpriteHeight(float heightUnits) => (byte)Math.Clamp((int)MathF.Round(heightUnits / MaxWallHeightUnits * MaxTexelValue), 0, (int)MaxTexelValue);
}
