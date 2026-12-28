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
}
