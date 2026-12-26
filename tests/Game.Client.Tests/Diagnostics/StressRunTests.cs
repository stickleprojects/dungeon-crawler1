using Game.Core.Tests;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Diagnostics;
using Game.Client.Maps;
using Game.Core.Entities;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Diagnostics;

public sealed class StressRunTests(ITestOutputHelper output)
{
    // Breaks if the world is made with another number of enemies than the run asked for.
    [Fact]
    public void A_new_world_has_the_enemies_the_run_asks_for()
    {
        var any = new AnyInput(output);
        var spec = new StressSpec(any.AnyCount(StressSpec.MaxLights), any.AnyCount(StressSpec.MaxEnemies));
        var run = new StressRun(spec, new StressWorld(Level.Load(Rooms.StressMap, new MockFileSystem(), new EmbeddedLevelFiles())));
        Assert.Equal(spec.Enemies, run.NewWorld(TestBalance.Shipped).Entities.Count(entity => entity.Kind == EntityKind.Banshee));
    }
}
