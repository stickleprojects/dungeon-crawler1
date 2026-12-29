using Game.Client.Menu;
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
            new StartScreenPainter(spriteBatch, atlas).Draw(Width, Height, 1f, new StartMenu(selected));
            device.SetRenderTarget(null);
            var pixels = new Color[Width * Height];
            target.GetData(pixels);
            var layout = new StartMenuLayout(Width, Height, 1f);
            Color CornerOf(Difficulty difficulty) => pixels[layout.Button(difficulty).Y * Width + layout.Button(difficulty).X];
            return (CornerOf(selected), CornerOf(Difficulty.Medium));
        });
        Assert.Equal(MenuButton.SelectedBorder, selectedCorner);
        Assert.Equal(MenuButton.IdleBorder, mediumCorner);
    }

    // Breaks if the level highlight is drawn on another button than the selected level's.
    [Fact]
    public void Only_the_selected_level_has_the_highlight_border()
    {
        using var harness = new GameShellHarness(display);
        var (first, second) = harness.RunOneFrameThen(game =>
        {
            var device = game.GraphicsDevice;
            using var target = new RenderTarget2D(device, Width, Height);
            using var spriteBatch = new SpriteBatch(device);
            using var atlas = new UiAtlas(device);
            LevelChoice[] levels = [new LevelChoice("first.tmj", 1), new LevelChoice("second.tmj", 2)];
            var menu = new StartMenu(Difficulty.Medium, levels);
            menu.MoveLevel(1);
            device.SetRenderTarget(target);
            new StartScreenPainter(spriteBatch, atlas).Draw(Width, Height, 1f, menu);
            device.SetRenderTarget(null);
            var pixels = new Color[Width * Height];
            target.GetData(pixels);
            var layout = new StartMenuLayout(Width, Height, 1f, levels);
            Color CornerOf(int index) => pixels[layout.Button(new LevelButton(index)).Y * Width + layout.Button(new LevelButton(index)).X];
            return (CornerOf(0), CornerOf(1));
        });
        Assert.Equal(MenuButton.IdleBorder, first);
        Assert.Equal(MenuButton.SelectedBorder, second);
    }
}
