using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public class VersionLayoutTests
{
    const string Label = "v0.0.0-alpha.0.999 abcdef0"; // about the longest label an untagged build shows
    const int PhoneWidth = 2340, PhoneHeight = 1080; // the S24 in landscape
    const float PhoneDensity = 3f;
    const int RightInset = 90, BottomInset = 60;
    const float LowDensity = 0.25f; // rounds to a text scale of 0 without the floor

    static PxRect Box() => HudLayout.VersionLabel(Label, PhoneWidth, PhoneHeight, PhoneDensity, RightInset, BottomInset).Bounds;

    // Breaks if the label moves under the cutout or the gesture bar.
    [Fact]
    public void The_label_is_inside_the_right_and_bottom_insets()
    {
        var box = Box();
        Assert.True(box.Right <= PhoneWidth - RightInset && box.Bottom <= PhoneHeight - BottomInset);
    }

    // Breaks if the label grows or moves enough to cover a weapon button on the phone.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void The_label_is_clear_of_the_weapon_buttons(int button)
    {
        Assert.False(Box().Intersects(HudLayout.ButtonRect(button, PhoneWidth, PhoneHeight, PhoneDensity, BottomInset)));
    }

    // Breaks if the label grows or moves enough to cover the torch button on the phone.
    [Fact]
    public void The_label_is_clear_of_the_torch_button()
    {
        Assert.False(Box().Intersects(HudLayout.TorchButtonRect(PhoneWidth, PhoneHeight, PhoneDensity, BottomInset)));
    }

    // Breaks if the scale reaches 0 on a low-density screen, which would draw nothing.
    [Fact]
    public void The_text_scale_is_never_below_one()
    {
        Assert.Equal(1, HudLayout.VersionLabel(Label, PhoneWidth, PhoneHeight, LowDensity, 0, 0).Scale);
    }
}
