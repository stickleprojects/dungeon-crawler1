using Game.Core.Tests;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Bots.Tests;

public class PlatformMathGuardTests
{
    // Breaks if a bot calls maths that differs between platforms, so that a seed would give another game elsewhere.
    [Fact]
    public void Bots_call_no_maths_that_differs_between_platforms()
    {
        var refused = PlatformMathRefusals.In(typeof(BotGame).Assembly);
        Assert.True(refused.Count == 0, $"Game.Bots calls {string.Join(", ", refused)}: not the same on every platform (see DeterministicMath)");
    }
}
