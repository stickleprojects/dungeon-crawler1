using System;
using Xunit;
using Game.Core.Tests.Support;

namespace Game.Core.Tests;

/// <summary>
/// The simulation must give the same bits on every platform, so Core may call only the maths that IEEE 754 fixes. This reads the list of
/// outside members the compiled assembly refers to: a call cannot hide behind a <c>using static</c> or an alias, and a comment cannot set
/// it off. What is allowed is listed, not what is banned, so a function nobody thought of is refused until someone adds it here.
/// </summary>
public class PlatformMathGuardTests
{
    // Breaks if Core calls a function whose result may differ between platforms; the message names it. Use DeterministicMath, or write
    // the function there. A call that is exact everywhere goes in PlatformMathRefusals, with the reason.
    [Fact]
    public void Core_calls_no_maths_that_differs_between_platforms()
    {
        var refused = PlatformMathRefusals.In(typeof(World).Assembly);
        Assert.True(refused.Count == 0, $"Game.Core calls {string.Join(", ", refused)}: not the same on every platform (see DeterministicMath)");
    }

    // Breaks if the guard stops seeing calls, so that it would pass whatever Core did. These tests call the C library on purpose.
    [Fact]
    public void The_guard_sees_a_call_to_the_C_library()
    {
        var refused = PlatformMathRefusals.In(typeof(PlatformMathGuardTests).Assembly);
        Assert.Contains($"{typeof(Math).FullName}.{nameof(Math.Atan2)}", refused);
    }
}
