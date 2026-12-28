using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Diagnostics.Stress;
using Game.Client.Maps;
using Game.Core.Entities;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Diagnostics.Stress;

public sealed class StressRunTests(ITestOutputHelper output)
{
    // Breaks if the world is made with another number of enemies than the run asked for.
    [Fact]
    public void A_new_world_has_the_enemies_the_run_asks_for()
    {
        var any = new AnyInput(output);
        var spec = new StressSpec(any.AnyCount(StressSpec.MaxLights), any.AnyCount(StressSpec.MaxEnemies));
        var run = new StressRun(spec, new StressWorld(Level.Load(Rooms.StressMap, new MockFileSystem(), new EmbeddedLevelFiles())));
        Assert.Equal(spec.Enemies, run.NewWorld(TestBalance.Shipped, StressWorld.Seed).Entities.Count(entity => entity.Kind == EntityKind.Banshee));
    }

    // Breaks if --seed is dropped by a stress run: the ring of enemies would not move.
    [Fact]
    public void A_new_world_is_made_from_the_seed_it_is_given()
    {
        var run = new StressRun(new StressSpec(1, 10), new StressWorld(Level.Load(Rooms.StressMap, new MockFileSystem(), new EmbeddedLevelFiles())));
        var world = run.NewWorld(TestBalance.Shipped, StressWorld.Seed + 1);
        Assert.Equal(StressWorld.Seed + 1, world.Seed);
        Assert.NotEqual(run.NewWorld(TestBalance.Shipped, StressWorld.Seed).StateHash(), world.StateHash());
    }
}
