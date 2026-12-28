using System.Linq;
using Xunit;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Rendering.Scene;

/// <summary>A tap through a faded wall in the whole game: that the pointer is given the walls of the frame the draw list built.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class TapThroughWallsRunTests(HeadlessDisplay display)
{
    // A wall at (7, 7), and a hero far enough to one side that it hides nothing of the tile he stands on.
    static readonly string[] _room = Enumerable.Range(0, 11)
        .Select(z => new string(Enumerable.Range(0, 11).Select(x => (x, z) switch { (7, 7) => TorchRooms.Wall, (2, 8) => TorchRooms.Hero, _ => TorchRooms.Floor }).ToArray()))
        .ToArray();

    // After the first frames, so that walls have been chosen; the floor point lies behind the wall in the picture.
    const string TapBehindTheWall = "2,tap,floor@6.2,6.2";
    const int ShotTick = 6;

    // Breaks if the pointer is not told which walls are faded: the tap picks the wall, and the move is rejected.
    [Theory]
    [InlineData(false, "-> ok")]
    [InlineData(true, "-> rejected")]
    public void A_tap_goes_through_a_wall_only_when_the_game_has_faded_it(bool solidWalls, string outcome)
    {
        var rooms = new TorchRooms(display, facing: 'S', focus: (5f, 5f)) { PlayScript = TapBehindTheWall, Tick = ShotTick, SolidWalls = solidWalls };

        var command = Assert.Single(rooms.Log(_room).Split('\n'), line => line.StartsWith("CMD "));

        Assert.Contains(outcome, command);
    }
}
