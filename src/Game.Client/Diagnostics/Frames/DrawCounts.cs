using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Diagnostics.Frames;

/// <summary>What MonoGame counted while a frame was drawn.</summary>
public readonly record struct DrawCounts(long DrawCalls, long Sprites, long Textures, long Targets, long Clears)
{
    /// <summary>From <c>GraphicsDevice.Metrics</c>, which counts from the last present.</summary>
    public static DrawCounts Of(GraphicsMetrics metrics) =>
        new(metrics.DrawCount, metrics.SpriteCount, metrics.TextureCount, metrics.TargetCount, metrics.ClearCount);
}
