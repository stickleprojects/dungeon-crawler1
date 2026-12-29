using Game.Bots;
using Game.Core;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class StuckTrailTests
{
    // Breaks if what he was doing is not told for a time out, or is told for a game that ended.
    [Theory]
    [InlineData(GameEnd.TimedOut, true)]
    [InlineData(GameEnd.Died, false)]
    public void Only_a_time_out_is_described(GameEnd end, bool described)
    {
        var world = new World(new WorldSetup(TileMap.FromRows("..."), 1, new Vec3(0.5f, 0f, 0.5f), [], [], TestBalance.Shipped));
        var figures = new GameFigures();
        var trail = new StuckTrail(figures, new RoomLookup([]));
        trail.RecordCommand(0, new MoveTo(world.Hero.Pos));
        trail.RecordTick(world);

        trail.RecordOutcome(world, new GameResult(end, 1, 1));

        Assert.Equal(described, figures.SortedFigures.ContainsKey(("time out: the last 30 s", "commands: MoveTo")));
    }
}
