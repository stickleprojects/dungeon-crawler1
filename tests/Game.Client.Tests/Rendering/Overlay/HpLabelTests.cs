using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public class HpLabelTests
{
    const string Name = "HP";

    // Breaks if the HUD text changes: the screenshots would differ.
    [Fact]
    public void Text_is_the_name_then_hp_of_max()
    {
        Assert.Equal("HP 7/12", new HpLabel(Name).For(7, 12));
    }

    // Breaks if the label is rebuilt every frame, which is the allocation this class exists to stop.
    [Fact]
    public void Unchanged_numbers_give_the_same_string_object()
    {
        var label = new HpLabel(Name);
        Assert.Same(label.For(7, 12), label.For(7, 12));
    }

    // Breaks if the cache ignores one of the numbers and the HUD shows a stale value.
    [Theory]
    [InlineData(6, 12)]
    [InlineData(7, 13)]
    public void A_changed_number_rebuilds_the_text(int hp, int maxHp)
    {
        var label = new HpLabel(Name);
        label.For(7, 12);
        Assert.Equal($"{Name} {hp}/{maxHp}", label.For(hp, maxHp));
    }

    // Breaks if a first call with zeroes is taken as "unchanged" and returns the empty string.
    [Fact]
    public void Zero_of_zero_is_still_text()
    {
        Assert.Equal("HP 0/0", new HpLabel(Name).For(0, 0));
    }
}
