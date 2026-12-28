using System.Linq;
using Game.Client.Rendering.Sprites;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

/// <summary>The wisp's pictures are its warning and its death, so what tells them apart is checked.</summary>
public class EmberWispTexelsTests
{
    static int Painted(Color[] texels) => texels.Count(texel => texel.A != 0);

    static float Brightness(Color[] texels) => (float)texels.Where(texel => texel.A != 0).Average(texel => (texel.R + texel.G + texel.B) / 3.0);

    // Breaks if the warning cannot be read: it must grow and whiten on every frame.
    [Fact]
    public void Each_frame_of_the_warning_is_bigger_and_whiter_than_the_one_before()
    {
        var frames = Enumerable.Range(0, EmberWispTexels.SwellFrames).Select(EmberWispTexels.Swell).Prepend(EmberWispTexels.Float(0)).ToArray();

        for (int i = 1; i < frames.Length; i++)
        {
            Assert.True(Painted(frames[i]) > Painted(frames[i - 1]));
            Assert.True(Brightness(frames[i]) > Brightness(frames[i - 1]));
        }
    }

    // Breaks if a burst wisp leaves a body behind.
    [Fact]
    public void The_last_frame_of_its_burst_is_empty() => Assert.Equal(0, Painted(EmberWispTexels.Burst(EmberWispTexels.BurstFrames - 1)));

    // Breaks if a pixel has a colour and no shape for the lighting passes, or the other way round.
    [Fact]
    public void The_normal_and_height_pictures_have_the_colour_pictures_shape()
    {
        var colour = EmberWispTexels.Float(0);

        Assert.Equal(colour.Select(texel => texel.A != 0), EmberWispTexels.Normals(colour).Select(texel => texel.A != 0));
        Assert.Equal(colour.Select(texel => texel.A != 0), EmberWispTexels.Heights(colour).Select(texel => texel.A != 0));
    }
}
