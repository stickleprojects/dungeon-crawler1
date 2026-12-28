using Game.Client.Launch;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Launch;

public sealed class SafeAreaTests(ITestOutputHelper output)
{
    const int MaxAnyInsetPx = 200;

    // Breaks if two sides are crossed.
    [Fact]
    public void Each_side_is_kept_as_set()
    {
        var any = new AnyInput(output);
        var (left, top, right, bottom) = (any.AnyCount(MaxAnyInsetPx), any.AnyCount(MaxAnyInsetPx), any.AnyCount(MaxAnyInsetPx), any.AnyCount(MaxAnyInsetPx));
        var area = new SafeArea();
        area.Set(left, top, right, bottom);
        Assert.Equal((left, top, right, bottom), (area.Left, area.Top, area.Right, area.Bottom));
    }
}
