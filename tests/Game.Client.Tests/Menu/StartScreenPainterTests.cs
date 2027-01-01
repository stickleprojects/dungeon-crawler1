using System.IO;
using Game.Client.Menu;
using Game.Client.Saves;
using Game.Core.Tests.Support;
using Game.Client.Rendering.Overlay;
using Game.Core.Balancing;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace Game.Client.Tests.Menu;

[Collection(HeadlessCollection.Name)]
public sealed class StartScreenPainterTests(HeadlessDisplay display)
{
    const int Width = 640, Height = 360;

    // Breaks if the highlight is drawn on another button than the menu has selected, or on none.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Hard)]
    public void Only_the_selected_button_has_the_highlight_border(Difficulty selected)
    {
        using var harness = new GameShellHarness(display);
        var (selectedCorner, mediumCorner) = harness.RunOneFrameThen(game =>
        {
            var device = game.GraphicsDevice;
            using var target = new RenderTarget2D(device, Width, Height);
            using var spriteBatch = new SpriteBatch(device);
            using var atlas = new UiAtlas(device);
            device.SetRenderTarget(target);
            var menu = new StartMenu(selected);
            new StartScreenPainter(spriteBatch, atlas).Draw(Width, Height, 1f, menu);
            device.SetRenderTarget(null);
            var pixels = new Color[Width * Height];
            target.GetData(pixels);
            var layout = new StartMenuLayout(Width, Height, 1f, menu.ButtonRows);
            Color CornerOf(Difficulty difficulty) => CornerAt(pixels, layout.Button(new DifficultyButton(difficulty)));
            return (CornerOf(selected), CornerOf(Difficulty.Medium));
        });
        Assert.Equal(MenuButton.SelectedBorder, selectedCorner);
        Assert.Equal(MenuButton.IdleBorder, mediumCorner);
    }

    // Breaks if the picked slot loses its mark when the highlight is on what it offers, or another slot has one.
    [Fact]
    public void The_picked_slot_and_the_highlighted_button_have_the_highlight_border()
    {
        using var harness = new GameShellHarness(display);
        var (picked, other, offered) = harness.RunOneFrameThen(game =>
        {
            var device = game.GraphicsDevice;
            using var target = new RenderTarget2D(device, Width, Height);
            using var spriteBatch = new SpriteBatch(device);
            using var atlas = new UiAtlas(device);
            LevelChoice[] levels = [new LevelChoice("first.tmj", 1)];
            var menu = new StartMenu(Difficulty.Medium, levels, new SaveSlotManager(new MemorySaveSlotTextStore(), TestBalance.Shipped, levels, TextWriter.Null));
            menu.ClickButton(new SaveSlotButton(2));
            device.SetRenderTarget(target);
            new StartScreenPainter(spriteBatch, atlas).Draw(Width, Height, 1f, menu);
            device.SetRenderTarget(null);
            var pixels = new Color[Width * Height];
            target.GetData(pixels);
            var layout = new StartMenuLayout(Width, Height, 1f, menu.ButtonRows);
            return (CornerAt(pixels, layout.Button(new SaveSlotButton(2))), CornerAt(pixels, layout.Button(new SaveSlotButton(1))),
                CornerAt(pixels, layout.Button(new NewGameButton())));
        });
        Assert.Equal((MenuButton.SelectedBorder, MenuButton.IdleBorder, MenuButton.SelectedBorder), (picked, other, offered));
    }

    static Color CornerAt(Color[] pixels, PxRect button) => pixels[button.Y * Width + button.X];
}
