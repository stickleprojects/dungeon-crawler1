using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests.Entities;

public class HeroControlTests
{
    static readonly Vec3 AnyPoint = new(3f, 0f, 4f);

    // Breaks if a new order keeps the point or target of the old one.
    [Fact]
    public void A_new_order_drops_the_target_and_point_of_the_one_before()
    {
        var control = new HeroControl();
        control.OrderAttackAt(AnyPoint);
        control.OrderOpen(chestId: 2);
        Assert.Equal((CommandOrder.OpenChest, 2, (Vec3?)null), (control.Order, control.OrderTargetId, control.OrderPoint));
        control.ClearOrder();
        Assert.Equal((CommandOrder.None, HeroControl.NoTarget), (control.Order, control.OrderTargetId));
    }

    // Breaks if the cooldown goes negative (it is mixed into the state hash).
    [Fact]
    public void The_cooldown_counts_down_and_stops_at_zero()
    {
        var control = new HeroControl();
        control.StartCooldown(1);
        control.CoolDown();
        control.CoolDown();
        Assert.Equal(0, control.Cooldown);
    }
}
