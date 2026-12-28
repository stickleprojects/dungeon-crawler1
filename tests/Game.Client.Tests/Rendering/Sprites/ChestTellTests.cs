using System.Linq;
using Game.Client.Rendering.Sprites;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

/// <summary>The lifting lid is the only way to tell a coffer from a chest before it wakes.</summary>
public class ChestTellTests
{
    static int LiftedTicksInAPeriod(int entityId) => Enumerable.Range(0, ChestTell.PeriodTicks).Count(tick => ChestTell.IsLifted(entityId, tick));

    [Fact]
    public void TheLidLiftsBrieflyOnceAPeriod()
    {
        Assert.Equal(ChestTell.LiftedTicks, LiftedTicksInAPeriod(1));
    }

    [Fact]
    public void TwoOfThemDoNotLiftTogether()
    {
        Assert.DoesNotContain(Enumerable.Range(0, ChestTell.PeriodTicks), tick => ChestTell.IsLifted(1, tick) && ChestTell.IsLifted(2, tick));
    }
}
