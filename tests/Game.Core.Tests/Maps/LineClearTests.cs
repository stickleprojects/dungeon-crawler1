using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Maps;

public class LineClearTests
{
    // A wall in column 3 with a gap only in row 0.
    static TileMap Wall() => TestWorlds.Map("...m..", "...m..", "...m..", "...m..", "...m..");

    [Fact]
    public void Line_clear_basics()
    {
        var map = Wall();
        Assert.True(map.LineClear(0.5f, 0.5f, 2.5f, 4.5f));
        Assert.False(map.LineClear(2.9f, 2.5f, 4.1f, 2.5f));
        Assert.True(map.LineClear(2.5f, 2.5f, 2.5f, 2.5f));
    }
}
