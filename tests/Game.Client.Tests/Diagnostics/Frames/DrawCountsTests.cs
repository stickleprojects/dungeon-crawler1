using System.Reflection;
using Microsoft.Xna.Framework.Graphics;
using Xunit;
using Game.Client.Diagnostics.Frames;

namespace Game.Client.Tests.Diagnostics.Frames;

public class DrawCountsTests
{
    // GraphicsMetrics has no public constructor or setters, so its fields are set by reflection; a MonoGame that renames one fails here.
    static void Set(object metrics, string field, long value) =>
        typeof(GraphicsMetrics).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(metrics, value);

    [Fact]
    public void Each_count_comes_from_its_own_metric()
    {
        object metrics = default(GraphicsMetrics);
        Set(metrics, "_drawCount", 1);
        Set(metrics, "_spriteCount", 2);
        Set(metrics, "_textureCount", 3);
        Set(metrics, "_targetCount", 4);
        Set(metrics, "_clearCount", 5);
        Assert.Equal(new DrawCounts(1, 2, 3, 4, 5), DrawCounts.Of((GraphicsMetrics)metrics));
    }
}
