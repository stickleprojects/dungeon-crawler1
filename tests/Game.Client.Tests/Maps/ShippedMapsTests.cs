using System.Linq;
using Game.Client.Launch;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests.Maps;

/// <summary>
/// Every map in data/levels can be chosen at launch (<c>--map</c>), so each must start: it loads with no warning, the game plays some
/// ticks, and there is a scene on screen. What is in the map is not asserted: the maps are content, free to change.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShippedMapsTests(HeadlessDisplay display)
{
    const string LevelPrefix = "levels/", ShotPrefix = "out/shot";
    const int ShotTick = 30;         // half a second of play
    const int WindowPx = 512;        // many times the internal height, so the HUD is small in the picture
    const int VisibleSum = 60;       // red + green + blue above this is something to see, not the black around a map
    const int VisibleShare = 10;     // at least one pixel in this many, in the top half (the buttons are along the bottom)

    public static TheoryData<string> Maps => [.. typeof(ShippedMapsTests).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(LevelPrefix) && name.EndsWith(".tmj"))
        .Select(name => name[LevelPrefix.Length..])];

    // Breaks if a shipped map cannot be loaded and played, draws a warning, or starts with nothing but black on screen.
    [Theory]
    [MemberData(nameof(Maps))]
    public void The_game_starts_on_every_shipped_map(string map)
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new()
        {
            Run = new() { MapFile = map, ShotTicks = [ShotTick] },
            Render = new() { InternalHeightPx = RenderOptions.MinInternalHeightPx, WindowSize = new Point(WindowPx, WindowPx) },
        };

        var topHalf = harness.RunToEndAndRead(ShotPrefix)[..(WindowPx * WindowPx / 2)];

        Assert.DoesNotContain("MAP_WARNING", harness.Output);
        Assert.InRange(topHalf.Count(pixel => pixel.R + pixel.G + pixel.B > VisibleSum), topHalf.Length / VisibleShare, topHalf.Length);
    }
}
