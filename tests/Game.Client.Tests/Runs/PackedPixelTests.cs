using Game.Client.Runs;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests.Runs;

public class PackedPixelTests
{
    // Breaks if two channels are swapped: the playtester's gates and the jitter trace would read the wrong colour.
    [Fact]
    public void Each_channel_is_the_one_the_colour_was_packed_from()
    {
        var colour = new Color(11, 22, 33, 44); // any four different values
        Assert.Equal((colour.R, colour.G, colour.B),
            (PackedPixel.Red(colour.PackedValue), PackedPixel.Green(colour.PackedValue), PackedPixel.Blue(colour.PackedValue)));
    }
}
