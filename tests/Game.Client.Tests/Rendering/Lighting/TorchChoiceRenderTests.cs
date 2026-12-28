using System.Linq;
using Game.Client.Rendering.Lighting;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Rendering.Lighting;

/// <summary>A map with more torches than the light shader takes, judged on rendered pictures: the torch in view lights it, wherever it is listed.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class TorchChoiceRenderTests(HeadlessDisplay display)
{
    // A long hall. The far torches (one more than the shader takes) are listed first, the near one last.
    const int Length = 40, Depth = 7, FirstFarTorch = 20;
    const float ViewX = 4.5f, ViewZ = 3.5f;

    static string[] Hall(bool nearTorch)
    {
        var rows = Enumerable.Range(0, Depth)
            .Select(z => z == 0 || z == Depth - 1 ? new string(TorchRooms.Wall, Length) : TorchRooms.Wall + new string(TorchRooms.Floor, Length - 2) + TorchRooms.Wall)
            .Select(row => row.ToCharArray()).ToArray();
        for (int i = 0; i <= LightBuffer.Capacity; i++) rows[0][FirstFarTorch + i] = TorchRooms.TorchWall;
        if (nearTorch) rows[^1][(int)ViewX] = TorchRooms.TorchWall;
        rows[1][1] = TorchRooms.Hero;
        return rows.Select(row => new string(row)).ToArray();
    }

    // Breaks if torches past the shader's limit are dropped in map order again: the near, last listed torch then lights nothing.
    [Fact]
    public void The_torch_in_view_lights_it_though_many_are_listed_before_it()
    {
        var rooms = new TorchRooms(display, facing: 'N', focus: (ViewX, ViewZ));

        Assert.NotEqual(rooms.Picture(Hall(nearTorch: false)), rooms.Picture(Hall(nearTorch: true)));
    }
}
