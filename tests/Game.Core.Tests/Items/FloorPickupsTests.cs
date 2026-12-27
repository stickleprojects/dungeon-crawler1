using System.Linq;
using Game.Core.Items;
using Xunit;

namespace Game.Core.Tests.Items;

public class FloorPickupsTests
{
    const float Range = 0.6f;
    static readonly Vec3 _here = new(3.5f, 0f, 3.5f);
    static readonly Vec3 _far = new(8.5f, 0f, 3.5f);

    static FloorPickups With(params Vec3[] spots)
    {
        var pickups = new FloorPickups();
        foreach (var spot in spots) pickups.Drop(PickupKind.HealingPotion, spot);
        return pickups;
    }

    // Breaks if two items share an id: an event or a hash could not tell them apart, above all after one is taken.
    [Fact]
    public void An_id_is_not_used_again_after_its_item_is_taken()
    {
        var pickups = With(_here);
        var first = pickups.Items.Single();
        pickups.TakeWithin(_here, Range, _ => true);

        Assert.NotEqual(first.Id, pickups.Drop(PickupKind.HealingPotion, _here).Id);
    }

    // Breaks if an item out of reach is offered, or taking one stops the others being offered.
    [Fact]
    public void Every_item_within_range_is_offered_and_no_other()
    {
        var pickups = With(_here, _far, _here);

        pickups.TakeWithin(_here, Range, _ => true);

        Assert.Equal(_far, pickups.Items.Single().Pos);
    }

    // Breaks if an item the taker turns down is removed all the same.
    [Fact]
    public void An_item_not_taken_stays()
    {
        var pickups = With(_here);

        pickups.TakeWithin(_here, Range, _ => false);

        Assert.Single(pickups.Items);
    }

    // Breaks if a second drop could land on the first.
    [Theory]
    [InlineData(3, 3, true)]
    [InlineData(4, 3, false)]
    public void A_tile_knows_whether_an_item_lies_on_it(int x, int z, bool expected) => Assert.Equal(expected, With(_here).IsOn(x, z));
}
