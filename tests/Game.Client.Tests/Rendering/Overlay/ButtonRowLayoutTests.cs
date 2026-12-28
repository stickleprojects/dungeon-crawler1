using System;
using System.Linq;
using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public class ButtonRowLayoutTests
{
    const int PhoneWidth = 2340, PhoneHeight = 1080; // the S24 in landscape
    const float PhoneDensity = 2.6f;
    const int PhoneBottomInset = 72;
    const int DesktopWidth = 1024, DesktopHeight = 704;
    const float DesktopDensity = 1f;
    const int ThreeButtons = 3; // one more than the game has today, so a row that assumes two cannot pass

    static PxRect Row(int index, int count) => HudLayout.RowButtonRect(index, count, PhoneWidth, PhoneHeight, PhoneDensity, PhoneBottomInset);

    static int Gap => (int)MathF.Round(HudLayout.ButtonGapDp * PhoneDensity);

    // The pinned pixels the screenshot baselines were made with. Breaks if either of the two buttons moves or changes size.
    [Fact]
    public void The_two_weapon_buttons_stay_where_the_screenshot_baselines_have_them()
    {
        Assert.Equal(new PxRect(1013, 831, 146, 146), HudLayout.ButtonRect(0, PhoneWidth, PhoneHeight, PhoneDensity, PhoneBottomInset));
        Assert.Equal(new PxRect(1180, 831, 146, 146), HudLayout.ButtonRect(1, PhoneWidth, PhoneHeight, PhoneDensity, PhoneBottomInset));
        Assert.Equal(new PxRect(452, 636, 56, 56), HudLayout.ButtonRect(0, DesktopWidth, DesktopHeight, DesktopDensity, 0));
        Assert.Equal(new PxRect(516, 636, 56, 56), HudLayout.ButtonRect(1, DesktopWidth, DesktopHeight, DesktopDensity, 0));
    }

    // Breaks if a third button lands on another one or the spacing differs.
    [Fact]
    public void Three_buttons_are_each_one_gap_apart()
    {
        var row = Enumerable.Range(0, ThreeButtons).Select(i => Row(i, ThreeButtons)).ToList();
        Assert.All(Enumerable.Range(1, ThreeButtons - 1), i => Assert.Equal(row[i - 1].Right + Gap, row[i].X));
    }

    // Breaks if the row is centred as if it still had two buttons.
    [Fact]
    public void Three_buttons_are_centred_as_a_row()
    {
        int rightGap = PhoneWidth - Row(ThreeButtons - 1, ThreeButtons).Right;
        Assert.InRange(rightGap - Row(0, ThreeButtons).X, -1, 1); // whole pixels
    }

    // Breaks if a button that does not exist is given another button's place, which would hide the mistake.
    [Theory]
    [InlineData(-1)]
    [InlineData(ThreeButtons)]
    public void An_index_outside_the_row_throws_and_names_it(int index)
    {
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => Row(index, ThreeButtons));
        Assert.Equal(nameof(index), thrown.ParamName);
        Assert.Equal(index, thrown.ActualValue);
    }

    // Breaks if the torch button drifts away from the weapon row or overlaps it.
    [Fact]
    public void The_torch_button_is_one_gap_right_of_the_last_weapon_button()
    {
        var last = HudLayout.ButtonRect(HudLayout.ButtonCount - 1, PhoneWidth, PhoneHeight, PhoneDensity, PhoneBottomInset);
        Assert.Equal(last.Right + Gap, HudLayout.TorchButtonRect(PhoneWidth, PhoneHeight, PhoneDensity, PhoneBottomInset).X);
    }
}
