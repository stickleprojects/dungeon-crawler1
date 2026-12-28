using System;

namespace Game.Client.Tests.Support;

/// <summary>
/// Declare it after a test's game, so that it runs before the game is disposed. MonoGame only deletes a disposed texture at the next
/// present, so without this every game leaves its sprite sheets in native memory (93 MB a game measured, 26 Dec 2026) and a run of the
/// whole project takes gigabytes. Nothing may be drawn after it.
/// </summary>
internal readonly struct TextureRelease(Microsoft.Xna.Framework.Game game) : IDisposable
{
    public void Dispose()
    {
        if (game.GraphicsDevice == null) return; // no frame was run, so nothing was loaded
        game.Content.Unload();
        game.GraphicsDevice.Present(); // one present queues the deletions of the frame before, the next runs them
        game.GraphicsDevice.Present();
    }
}
