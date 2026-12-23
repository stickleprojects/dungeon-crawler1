using Game.Client;
using Game.Core;
using Xunit;

namespace Game.Client.Tests;

public class RoomMapTests
{
    [Fact]
    public void BuiltInMap_LoadsTheSampleRoom()
    {
        var m = RoomMap.Current;
        Assert.Equal(14, m.Map.Width);
        Assert.Equal(11, m.Map.Depth);
        Assert.Equal(3f, m.Map.HeightAt(0, 0));
        Assert.NotEmpty(m.Banshees);
        Assert.NotEmpty(m.Torches);
        Assert.NotNull(m.Chest);
        Assert.Equal(1, new World(m.ToSetup(7, 1)).Entities.Count - 2); // hero + chest + one banshee
    }
}
