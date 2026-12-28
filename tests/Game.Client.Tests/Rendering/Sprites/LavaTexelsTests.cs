using System.Linq;
using Game.Client.Rendering.Sprites;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

public sealed class LavaTexelsTests
{
    const int Width = 24, Height = 12;

    // A floor picture that is solid on its left half only.
    static readonly Color[] Floor = Enumerable.Range(0, Width * Height).Select(i => i % Width < Width / 2 ? Color.Gray : Color.Transparent).ToArray();

    // Breaks if the lava picture stops matching the floor's shape, and tiles gap or overlap.
    [Fact]
    public void It_is_solid_exactly_where_the_floor_is() =>
        Assert.Equal(Floor.Select(texel => texel.A), LavaTexels.Of(Floor, Width).Select(texel => texel.A));

    // Breaks if the floor's own colour shows through, or the pool is one flat colour.
    [Fact]
    public void Its_solid_pixels_take_several_colours_of_its_ramp()
    {
        var colours = LavaTexels.Of(Floor, Width).Where(texel => texel.A != 0).Distinct().ToList();
        Assert.All(colours, colour => Assert.Contains(colour, LavaTexels.Ramp));
        Assert.True(colours.Count > 2);
    }
}
