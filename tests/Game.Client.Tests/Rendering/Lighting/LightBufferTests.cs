using Game.Client.Rendering.Lighting;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests.Rendering.Lighting;

public class LightBufferTests
{
    static Vector3 Marked(int number) => new(number, number + 1, number + 2);

    // Breaks if positions and colours drift apart or the count is wrong: lights would take each other's colour.
    [Fact]
    public void Added_lights_fill_the_slots_in_order()
    {
        var lights = new LightBuffer();
        lights.Add(Marked(1), Marked(2));
        lights.Add(Marked(3), Marked(4));
        Assert.Equal(2, lights.Count);
        Assert.Equal(new[] { Marked(1), Marked(3) }, lights.Positions[..2]);
        Assert.Equal(new[] { Marked(2), Marked(4) }, lights.Colours[..2]);
    }

    // Breaks if a ninth light overflows the shader's array or replaces an earlier one.
    [Fact]
    public void Lights_beyond_the_capacity_are_dropped()
    {
        var lights = new LightBuffer();
        for (int i = 0; i <= LightBuffer.Capacity; i++) lights.Add(Marked(i), Marked(i));
        Assert.Equal(LightBuffer.Capacity, lights.Count);
        Assert.Equal(Marked(LightBuffer.Capacity - 1), lights.Positions[^1]);
    }

    // Breaks if last frame's lights stay in the unused slots.
    [Fact]
    public void Clear_empties_every_slot()
    {
        var lights = new LightBuffer();
        lights.Add(Marked(1), Marked(2));
        lights.Clear();
        Assert.Equal(0, lights.Count);
        Assert.All(lights.Positions, position => Assert.Equal(Vector3.Zero, position));
        Assert.All(lights.Colours, colour => Assert.Equal(Vector3.Zero, colour));
    }
}
