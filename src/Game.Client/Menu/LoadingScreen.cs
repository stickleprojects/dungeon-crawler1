using System;
using Game.Client.Rendering.Overlay;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Menu;

/// <summary>The picture shown while one level replaces another. It owns what it draws with, so nothing of it outlives the change.</summary>
internal sealed class LoadingScreen : IDisposable
{
    readonly SpriteBatch _spriteBatch;
    readonly UiAtlas _atlas;
    readonly StartScreenPainter _painter;

    public LoadingScreen(GraphicsDevice graphicsDevice)
    {
        _spriteBatch = new SpriteBatch(graphicsDevice);
        _atlas = new UiAtlas(graphicsDevice);
        _painter = new StartScreenPainter(_spriteBatch, _atlas);
    }

    public void Draw(int width, int height, float density) => _painter.DrawLoading(width, height, density);

    public void Dispose()
    {
        _atlas.Dispose();
        _spriteBatch.Dispose();
    }
}
