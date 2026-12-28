using System;
using Game.Client.Rendering.Overlay;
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
    public static readonly Color Background = new(10, 8, 14);

    /// <summary>Draws over the whole of the current target.</summary>
    public void Draw(int width, int height, float density, StartMenu menu)
    {
        var layout = new StartMenuLayout(width, height, density);
        spriteBatch.GraphicsDevice.Clear(Background);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        Centred(Title, width / 2, layout.TitleTop, layout.TitleScale, MenuButton.TitleColour);
        Centred(menu.Chosen == null ? Prompt : Loading, width / 2, layout.SubtitleTop, layout.TextScale, MenuButton.TextColour);
        foreach (var difficulty in Enum.GetValues<Difficulty>()) Button(layout, difficulty, difficulty == menu.Selected);
        spriteBatch.End();
    }

    void Button(StartMenuLayout layout, Difficulty difficulty, bool selected) =>
        MenuButton.Draw(spriteBatch, atlas, layout.Button(difficulty), difficulty.Name(), layout.TextScale, selected);

    void Centred(string text, int centreX, int top, int scale, Color colour) => MenuButton.Centred(spriteBatch, atlas, text, centreX, top, scale, colour);
}
