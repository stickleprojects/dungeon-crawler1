using System;
using Game.Client.Rendering;
using Game.Core.Balancing;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Menu;

/// <summary>Draws the start screen: the title, a line saying what to do (or that the level is loading) and the three difficulty buttons.</summary>
public sealed class StartScreenPainter(SpriteBatch spriteBatch, UiAtlas atlas)
{
    const string Title = "DUNGEON CRAWLER";
    const string Prompt = "CHOOSE A DIFFICULTY";
    const string Loading = "LOADING...";
    const int BorderPerTextScale = 2; // the highlight border's thickness, in text pixels

    public static readonly Color Background = new(10, 8, 14);
    public static readonly Color SelectedBorder = new(255, 230, 120);
    public static readonly Color IdleBorder = new(110, 100, 110);
    static readonly Color _panel = new(32, 26, 42);
    static readonly Color _titleColour = new(255, 170, 40);
    static readonly Color _textColour = new(230, 230, 220);

    /// <summary>Draws over the whole of the current target.</summary>
    public void Draw(int width, int height, float density, StartMenu menu)
    {
        var layout = new StartMenuLayout(width, height, density);
        spriteBatch.GraphicsDevice.Clear(Background);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        Centred(Title, width / 2, layout.TitleTop, layout.TitleScale, _titleColour);
        Centred(menu.Chosen == null ? Prompt : Loading, width / 2, layout.SubtitleTop, layout.TextScale, _textColour);
        foreach (var difficulty in Enum.GetValues<Difficulty>()) Button(layout, difficulty, difficulty == menu.Selected);
        spriteBatch.End();
    }

    void Button(StartMenuLayout layout, Difficulty difficulty, bool selected)
    {
        var rect = layout.Button(difficulty);
        var bounds = new Rectangle(rect.X, rect.Y, rect.W, rect.H);
        atlas.Fill(spriteBatch, bounds, _panel);
        atlas.Border(spriteBatch, bounds, layout.TextScale * (selected ? BorderPerTextScale : 1), selected ? SelectedBorder : IdleBorder);
        Centred(difficulty.Name(), rect.CenterX, rect.CenterY - PixelFont.H * layout.TextScale / 2, layout.TextScale, selected ? SelectedBorder : _textColour);
    }

    void Centred(string text, int centreX, int top, int scale, Color colour) =>
        atlas.Text(spriteBatch, text, centreX - PixelFont.TextWidth(text, scale) / 2, top, scale, colour);
}
