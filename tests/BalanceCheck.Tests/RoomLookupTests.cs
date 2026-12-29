using System.Drawing;
using Game.Core;
using Xunit;

namespace BalanceCheck.Tests;

public class RoomLookupTests
{
    // Breaks if a position is put in the wrong room, or one outside every room is put in any.
    [Theory]
    [InlineData(1.5f, "room 7")]
    [InlineData(4.5f, RoomLookup.NoRoom)]
    public void A_position_is_named_by_the_room_it_is_in(float x, string label) =>
        Assert.Equal(label, new RoomLookup([new Room(7, new Rectangle(0, 0, 3, 3))]).AreaLabelAt(new Vec3(x, 0f, 1.5f)));
}
