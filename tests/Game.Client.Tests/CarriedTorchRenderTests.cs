using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests;

/// <summary>
/// The carried torch on rendered pictures, lit and put away by the play script. Only the top half of a picture is compared: the
/// buttons, one of which lights up with the torch, are along the bottom.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CarriedTorchRenderTests(HeadlessDisplay display)
{
    const string Lit = "0,tap,btn:torch", PutAway = "0,tap,btn:sword", LitThenPutAway = "0,tap,btn:torch;3,tap,btn:torch";
    const int ShotTick = 6;
    const byte FlameMinRed = 255, FlameMinGreen = 200, FlameMaxBlue = 180; // colour channels, 0 to 255
    const int WindowPx = 512; // many times the internal height, so the HUD is small in the picture

    const int FlameFreeParts = 3; // the left third of the picture

    static readonly string[] _room =
    {
        "HHHHHHH",
        "H.....H",
        "H.....H",
        "H..h..H",
        "H.....H",
        "H.....H",
        "HHHHHHH",
    };

    // The hero is in the left room and the view is deep in the right one.
    static readonly string[] _dividedRooms =
    {
        "HHHHHHHHHHH",
        "H....H....H",
        "H....H....H",
        "H....H....H",
        "H.h..H....H",
        "H....H....H",
        "H....H....H",
        "H....H....H",
        "HHHHHHHHHHH",
    };
    static readonly string[] _roomsWithADoorway = _dividedRooms.Select((row, z) => z == 4 ? "H.h.......H" : row).ToArray();

    Color[] TopHalf(string[] rows, (float X, float Z) focus, string script) =>
        new TorchRooms(display, facing: 'S', focus) { PlayScript = script, Tick = ShotTick, WindowPx = WindowPx }.Pixels(rows)[..(WindowPx * WindowPx / 2)];

    // The flame is full red and yellow. The lit floor and walls have less green, lit metal stops short of full red, and white text has more blue.
    static bool IsFlameYellow(Color pixel) => pixel.R >= FlameMinRed && pixel.G >= FlameMinGreen && pixel.B <= FlameMaxBlue;

    static long Brightness(IEnumerable<Color> pixels) => pixels.Sum(pixel => (long)pixel.R + pixel.G + pixel.B);

    // The hero is in the middle of the picture, so its left part has floor and wall but no flame.
    static IEnumerable<Color> AwayFromTheFlame(Color[] pixels) => pixels.Where((_, i) => i % WindowPx < WindowPx / FlameFreeParts);

    // Breaks if the lit torch adds no light to the scene around the hero.
    [Fact]
    public void Lighting_the_torch_brightens_the_room_around_the_hero()
    {
        var focus = (3.5f, 3.5f);

        var lit = TopHalf(_room, focus, Lit);
        var dark = TopHalf(_room, focus, PutAway);

        Assert.True(Brightness(AwayFromTheFlame(lit)) > Brightness(AwayFromTheFlame(dark)));
    }

    // Breaks if the lit torch is drawn without its flame: the light alone turns nothing this yellow.
    [Fact]
    public void A_lit_torch_shows_its_flame()
    {
        var focus = (3.5f, 3.5f);

        Assert.DoesNotContain(TopHalf(_room, focus, PutAway), IsFlameYellow);
        Assert.Contains(TopHalf(_room, focus, Lit), IsFlameYellow);
    }

    // Breaks if the light or the flame stays after the torch is put away.
    [Fact]
    public void Putting_the_torch_away_leaves_the_scene_as_it_was()
    {
        var focus = (3.5f, 3.5f);

        Assert.Equal(TopHalf(_room, focus, PutAway), TopHalf(_room, focus, LitThenPutAway));
    }

    // Breaks if the carried light is not stopped by walls.
    [Fact]
    public void A_carried_torch_does_not_light_the_room_behind_a_wall()
    {
        var focus = (7.5f, 4.5f);

        Assert.Equal(TopHalf(_dividedRooms, focus, PutAway), TopHalf(_dividedRooms, focus, Lit));
    }

    // Breaks if the wall test above would pass anyway because the light does not reach that far.
    [Fact]
    public void A_carried_torch_lights_the_next_room_through_a_doorway()
    {
        var focus = (7.5f, 4.5f);

        Assert.NotEqual(TopHalf(_roomsWithADoorway, focus, PutAway), TopHalf(_roomsWithADoorway, focus, Lit));
    }
}
