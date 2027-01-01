using System.Linq;
using Game.Client.Rendering.Overlay;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Menu;

/// <summary>Draws the start screen: the title, a line saying what to do (or that the level is loading) and the menu's buttons.</summary>
public sealed class StartScreenPainter(SpriteBatch spriteBatch, UiAtlas atlas)
{
    const string Title = "DUNGEON CRAWLER";
    const string Loading = "LOADING...";
    public static readonly Color Background = new(10, 8, 14);

    /// <summary>Draws over the whole of the current target.</summary>
    public void Draw(int width, int height, float density, StartMenu menu)
    {
        var layout = new StartMenuLayout(width, height, density, menu.ButtonRows);
        spriteBatch.GraphicsDevice.Clear(Background);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        Centred(Title, width / 2, layout.TitleTop, layout.TitleScale, MenuButton.TitleColour);
        string prompt = menu.Chosen == null ? menu.Prompt : Loading;
        Centred(prompt, width / 2, layout.PromptTop, layout.PromptScale(prompt), MenuButton.TextColour);
        foreach (var button in menu.ButtonRows.SelectMany(row => row))
        {
            var lines = ButtonLabels.LinesFor(button, menu);
            // The picked slot stays marked while the highlight is on what it offers.
            bool highlighted = button == menu.HighlightedButton || button is SaveSlotButton slot && slot.SlotNumber == menu.PickedSlotNumber;
            MenuButton.Draw(spriteBatch, atlas, layout.Button(button), lines, layout.ButtonTextScale(button, lines), highlighted);
        }
        spriteBatch.End();
    }

    /// <summary>Draws the title and the loading line over the whole target, with no buttons.</summary>
    public void DrawLoading(int width, int height, float density)
    {
        var layout = new StartMenuLayout(width, height, density, []);
        spriteBatch.GraphicsDevice.Clear(Background);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        Centred(Title, width / 2, layout.TitleTop, layout.TitleScale, MenuButton.TitleColour);
        Centred(Loading, width / 2, layout.PromptTop, layout.PromptScale(Loading), MenuButton.TextColour);
        spriteBatch.End();
    }

    void Centred(string text, int centreX, int top, int scale, Color colour) => MenuButton.Centred(spriteBatch, atlas, text, centreX, top, scale, colour);
}
