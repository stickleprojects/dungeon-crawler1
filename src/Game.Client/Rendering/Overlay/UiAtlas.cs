using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering.Overlay;

/// <summary>
/// One small texture holding the font, the icons and a white block, so that the HUD and the overlays draw one sprite per glyph, icon
/// colour or rectangle without changing texture. It draws into a sprite batch the caller has begun with point sampling.
/// </summary>
public sealed class UiAtlas : IDisposable
{
    /// <summary>The white block is larger than the one pixel read from its middle, so a stretched sample cannot reach a dark pixel.</summary>
    const int WhiteBlockPx = 3;

    readonly Texture2D _texture;
    readonly Rectangle _white;
    readonly Dictionary<char, Rectangle> _glyphs = new();
    readonly Dictionary<(UiIcon, IconLayer), Rectangle> _icons = new();

    public UiAtlas(GraphicsDevice graphicsDevice)
    {
        var characters = PixelFont.Glyphs.Keys.ToArray();
        var icons = (from icon in Enum.GetValues<UiIcon>() from layer in Enum.GetValues<IconLayer>() select (icon, layer)).ToArray();
        var masks = new List<PixelMask> { PixelMask.Solid(WhiteBlockPx, WhiteBlockPx) };
        masks.AddRange(characters.Select(character => PixelFont.Glyphs[character]));
        masks.AddRange(icons.Select(key => UiIcons.Mask(key.icon, key.layer)));
        var strip = new MaskStrip(masks);

        int next = 0;
        var white = strip.Region(next++);
        _white = new Rectangle(white.X + WhiteBlockPx / 2, white.Y + WhiteBlockPx / 2, 1, 1);
        foreach (char character in characters) _glyphs.Add(character, ToRectangle(strip.Region(next++)));
        foreach (var key in icons) _icons.Add(key, ToRectangle(strip.Region(next++)));

        _texture = new Texture2D(graphicsDevice, strip.Width, strip.Height);
        _texture.SetData(Array.ConvertAll(strip.Pixels(), lit => lit ? Color.White : Color.Transparent));
    }

    static Rectangle ToRectangle(PxRect region) => new(region.X, region.Y, region.W, region.H);

    /// <summary>A filled rectangle.</summary>
    public void Fill(SpriteBatch spriteBatch, Rectangle destination, Color colour) => spriteBatch.Draw(_texture, destination, _white, colour);

    /// <summary>A border of this thickness just inside the rectangle.</summary>
    public void Border(SpriteBatch spriteBatch, Rectangle bounds, int thickness, Color colour)
    {
        Fill(spriteBatch, new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), colour);
        Fill(spriteBatch, new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), colour);
        Fill(spriteBatch, new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), colour);
        Fill(spriteBatch, new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), colour);
    }

    /// <summary>Text with its top left at (x, y), each font pixel <paramref name="scale"/> pixels square. Lower case is shown as upper case; a character with no glyph leaves a gap.</summary>
    public void Text(SpriteBatch spriteBatch, string text, int x, int y, int scale, Color colour)
    {
        int cursorX = x;
        foreach (char character in text)
        {
            if (_glyphs.TryGetValue(char.ToUpperInvariant(character), out var source))
            {
                spriteBatch.Draw(_texture, new Rectangle(cursorX, y, source.Width * scale, source.Height * scale), source, colour);
            }
            cursorX += PixelFont.W * scale;
        }
    }

    /// <summary>One colour of an icon, stretched over the destination.</summary>
    public void Icon(SpriteBatch spriteBatch, UiIcon icon, IconLayer layer, Rectangle destination, Color colour) =>
        spriteBatch.Draw(_texture, destination, _icons[(icon, layer)], colour);

    public bool IsDisposed => _texture.IsDisposed;

    public void Dispose() => _texture.Dispose();
}
