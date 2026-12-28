using System.Linq;
using Xunit;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Rendering.Lighting;

/// <summary>
/// Whether a wall stops torch light, judged on rendered pictures of the room behind it: with the torch in the map and without.
/// The view is so small that neither the torch nor the lit room is in it; only light that crosses the wall can change the picture.
/// This covers the desktop's software driver only: a driver that reads the compiled shader differently needs its own look (Android).
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class WallShadowTests(HeadlessDisplay display)
{
    // The view: aimed two tiles behind the dividing wall, in the row of the torch.
    const float FocusAlongTheRay = 7.5f, FocusAcrossTheRay = 4.5f;

    // H = wall, . = floor, t = a torch on a wall, facing the next room, h = the hero (TorchRooms). As written, the light runs along x.
    static readonly string[] _dividedRooms =
    {
        "HHHHHHHHHHH",
        "H....H....H",
        "H....H....H",
        "H....H....H",
        "t....H....H",
        "H....H....H",
        "H....H....H",
        "H....H...hH",
        "HHHHHHHHHHH",
    };

    static readonly string[] _roomsWithADoorway =
    {
        "HHHHHHHHHHH",
        "H....H....H",
        "H....H....H",
        "H....H....H",
        "t.........H",
        "H....H....H",
        "H....H....H",
        "H....H...hH",
        "HHHHHHHHHHH",
    };

    static string[] WithoutTorch(string[] rows) => rows.Select(row => row.Replace(TorchRooms.TorchWall, TorchRooms.Wall)).ToArray();

    /// <summary>The same rooms with x and z swapped, so the light runs along z.</summary>
    static string[] Turned(string[] rows) => Enumerable.Range(0, rows[0].Length).Select(x => string.Concat(rows.Select(row => row[x]))).ToArray();

    byte[] PictureBehindTheWall(string[] rows, bool lightAlongZ) =>
        new TorchRooms(display, facing: lightAlongZ ? 'S' : 'E', focus: lightAlongZ ? (FocusAcrossTheRay, FocusAlongTheRay) : (FocusAlongTheRay, FocusAcrossTheRay)) { SolidWalls = true }
            .Picture(lightAlongZ ? Turned(rows) : rows);

    // Breaks if walls stop casting shadows: the torch then lights the floor of the room behind the wall.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_torch_does_not_light_the_room_behind_a_wall(bool lightAlongZ)
    {
        Assert.Equal(PictureBehindTheWall(WithoutTorch(_dividedRooms), lightAlongZ), PictureBehindTheWall(_dividedRooms, lightAlongZ));
    }

    // Breaks if the shadow covers open floor too, or the ray runs on past the light into the wall behind it: nothing then comes through the doorway.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_torch_lights_the_next_room_through_a_doorway(bool lightAlongZ)
    {
        Assert.NotEqual(PictureBehindTheWall(WithoutTorch(_roomsWithADoorway), lightAlongZ), PictureBehindTheWall(_roomsWithADoorway, lightAlongZ));
    }
}
