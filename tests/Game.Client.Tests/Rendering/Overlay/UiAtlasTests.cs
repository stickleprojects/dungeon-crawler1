using System;
using Game.Client.Rendering.Overlay;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

/// <summary>Draws with the atlas on the private Xvfb and reads the pixels back.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class UiAtlasTests
{
    const int CanvasSize = 64;
    const int Left = 3, Top = 5, Scale = 3;
    static readonly Color _background = Color.Black;
    static readonly Color _ink = new(200, 100, 50);

    public UiAtlasTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display);

    /// <summary>One frame of a game that only draws with a new atlas into a target and keeps its pixels.</summary>
    sealed class Canvas : Microsoft.Xna.Framework.Game
    {
        readonly Action<UiAtlas, SpriteBatch> _draw;
        public Color[] Pixels { get; } = new Color[CanvasSize * CanvasSize];

        public Canvas(Action<UiAtlas, SpriteBatch> draw)
        {
            _draw = draw;
            _ = new GraphicsDeviceManager(this);
        }

        protected override void Draw(GameTime gameTime)
        {
            using var target = new RenderTarget2D(GraphicsDevice, CanvasSize, CanvasSize);
            using var atlas = new UiAtlas(GraphicsDevice);
            using var spriteBatch = new SpriteBatch(GraphicsDevice);
            GraphicsDevice.SetRenderTarget(target);
            GraphicsDevice.Clear(_background);
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            _draw(atlas, spriteBatch);
            spriteBatch.End();
            GraphicsDevice.SetRenderTarget(null);
            target.GetData(Pixels);
        }
    }

    static Color[] Render(Action<UiAtlas, SpriteBatch> draw)
    {
        using var canvas = new Canvas(draw);
        canvas.RunOneFrame();
        return canvas.Pixels;
    }

    static void AssertPixels(Color[] pixels, Func<int, int, bool> inked)
    {
        for (int y = 0; y < CanvasSize; y++)
        {
            for (int x = 0; x < CanvasSize; x++) Assert.True(pixels[y * CanvasSize + x] == (inked(x, y) ? _ink : _background), $"pixel {x},{y}");
        }
    }

    /// <summary>Whether the canvas pixel falls on a lit pixel of the picture drawn at Left, Top with each of its pixels Scale square.</summary>
    static bool Lit(PixelMask mask, int x, int y, int left = Left)
    {
        if (x < left || y < Top) return false;
        int column = (x - left) / Scale, row = (y - Top) / Scale;
        return column < mask.Width && row < mask.Height && mask[column, row];
    }

    [Fact]
    public void Text_lights_the_glyph_pixels_scaled_up()
    {
        var pixels = Render((atlas, batch) => atlas.Text(batch, "R7", Left, Top, Scale, _ink));
        AssertPixels(pixels, (x, y) => Lit(PixelFont.Glyphs['R'], x, y) || Lit(PixelFont.Glyphs['7'], x, y, Left + PixelFont.W * Scale));
    }

    [Fact]
    public void Lower_case_is_drawn_as_upper_case()
    {
        var pixels = Render((atlas, batch) => atlas.Text(batch, "q", Left, Top, Scale, _ink));
        AssertPixels(pixels, (x, y) => Lit(PixelFont.Glyphs['Q'], x, y));
    }

    [Fact]
    public void A_character_without_a_glyph_leaves_a_gap()
    {
        var pixels = Render((atlas, batch) => atlas.Text(batch, "~A", Left, Top, Scale, _ink));
        AssertPixels(pixels, (x, y) => Lit(PixelFont.Glyphs['A'], x, y, Left + PixelFont.W * Scale));
    }

    [Theory]
    [InlineData(UiIcon.Sword, IconLayer.Main)]
    [InlineData(UiIcon.Sword, IconLayer.Second)]
    [InlineData(UiIcon.Fireball, IconLayer.Main)]
    [InlineData(UiIcon.Fireball, IconLayer.Second)]
    [InlineData(UiIcon.Torch, IconLayer.Main)]
    [InlineData(UiIcon.Torch, IconLayer.Second)]
    public void An_icon_layer_lights_its_own_pixels(UiIcon icon, IconLayer layer)
    {
        var area = new Rectangle(Left, Top, UiIcons.Cells * Scale, UiIcons.Cells * Scale);
        var pixels = Render((atlas, batch) => atlas.Icon(batch, icon, layer, area, _ink));
        AssertPixels(pixels, (x, y) => Lit(UiIcons.Mask(icon, layer), x, y));
    }

    [Fact]
    public void Fill_covers_exactly_the_rectangle()
    {
        var area = new Rectangle(Left, Top, CanvasSize / 2, CanvasSize / 4);
        var pixels = Render((atlas, batch) => atlas.Fill(batch, area, _ink));
        AssertPixels(pixels, (x, y) => area.Contains(x, y));
    }
}
