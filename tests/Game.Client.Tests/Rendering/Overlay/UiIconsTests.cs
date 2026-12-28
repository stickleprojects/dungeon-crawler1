using System;
using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public class UiIconsTests
{
    [Theory]
    [InlineData(UiIcon.Sword)]
    [InlineData(UiIcon.Fireball)]
    [InlineData(UiIcon.Torch)]
    public void The_layers_of_an_icon_never_light_the_same_cell(UiIcon icon)
    {
        var main = UiIcons.Mask(icon, IconLayer.Main);
        var second = UiIcons.Mask(icon, IconLayer.Second);
        for (int y = 0; y < UiIcons.Cells; y++)
        {
            for (int x = 0; x < UiIcons.Cells; x++) Assert.False(main[x, y] && second[x, y], $"cell {x},{y}");
        }
    }

    [Fact]
    public void An_unknown_icon_is_rejected()
    {
        var unknown = (UiIcon)(Enum.GetValues<UiIcon>().Length);
        Assert.Equal("icon", Assert.Throws<ArgumentOutOfRangeException>(() => UiIcons.Mask(unknown, IconLayer.Main)).ParamName);
    }

    [Fact]
    public void An_unknown_layer_is_rejected()
    {
        var unknown = (IconLayer)(Enum.GetValues<IconLayer>().Length);
        Assert.Equal("layer", Assert.Throws<ArgumentOutOfRangeException>(() => UiIcons.Mask(UiIcon.Sword, unknown)).ParamName);
    }
}
