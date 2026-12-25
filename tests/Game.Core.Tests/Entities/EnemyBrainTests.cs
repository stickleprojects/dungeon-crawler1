using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Entities;

public class EnemyBrainTests
{
    // Breaks if the cooldown goes negative: an enemy attacks only at exactly zero.
    [Fact]
    public void The_cooldown_counts_down_and_stops_at_zero()
    {
        var brain = new EnemyBrain();
        brain.StartCooldown(1);
        brain.CoolDown();
        brain.CoolDown();
        Assert.Equal(0, brain.Cooldown);
    }
}
