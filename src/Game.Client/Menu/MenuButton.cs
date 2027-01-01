using System.Collections.Generic;
using Game.Client.Rendering.Overlay;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Menu;

/// <summary>The button of the menu screens (the start screen and the options), and the text centred on it: one look for both.</summary>
public static class MenuButton
{
    const int BorderPerTextScale = 2; // the highlight border's thickness, in text pixels

    public static readonly Color SelectedBorder = new(255, 230, 120);
    public static readonly Color IdleBorder = new(110, 100, 110);
    public static readonly Color TitleColour = new(255, 170, 40);
    public static readonly Color TextColour = new(230, 230, 220);
    static readonly Color _panel = new(32, 26, 42);

    /// <summary>A panel with a border and a label; a highlighted one has a thicker gold border and gold text. The sprite batch has been begun.</summary>
    public static void Draw(SpriteBatch spriteBatch, UiAtlas atlas, PxRect rect, string text, int textScale, bool highlighted) =>
        Draw(spriteBatch, atlas, rect, [text], textScale, highlighted);

    /// <summary>As above with a label of several lines, centred as a block.</summary>
    public static void Draw(SpriteBatch spriteBatch, UiAtlas atlas, PxRect rect, IReadOnlyList<string> lines, int textScale, bool highlighted)
    {
        var bounds = new Rectangle(rect.X, rect.Y, rect.W, rect.H);
        atlas.Fill(spriteBatch, bounds, _panel);
        atlas.Border(spriteBatch, bounds, textScale * (highlighted ? BorderPerTextScale : 1), highlighted ? SelectedBorder : IdleBorder);
        int top = rect.CenterY - lines.Count * PixelFont.H * textScale / 2;
        for (int line = 0; line < lines.Count; line++)
            Centred(spriteBatch, atlas, lines[line], rect.CenterX, top + line * PixelFont.H * textScale, textScale, highlighted ? SelectedBorder : TextColour);
    }

    public static void Centred(SpriteBatch spriteBatch, UiAtlas atlas, string text, int centreX, int top, int scale, Color colour) =>
        atlas.Text(spriteBatch, text, centreX - PixelFont.TextWidth(text, scale) / 2, top, scale, colour);
}
