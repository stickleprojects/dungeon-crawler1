using System;
using System.Linq;
using Game.Client;
using Game.Core.Combat;
using Xunit;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Tests.Rendering.Overlay;

public class HudLayoutTests
{
    [Fact]
    public void ButtonsAreSquareCentredAsAPairAndKeepClearOfTheBottomInset()
    {
        var a = HudLayout.ButtonRect(0, 2340, 1080, 2.6f, 72);
        var b = HudLayout.ButtonRect(1, 2340, 1080, 2.6f, 72);
        Assert.Equal(a.W, a.H);
        Assert.Equal(146, a.W); // 56 dp at 2.6
        Assert.True(b.X > a.Right);            // a gap between them
        Assert.Equal(a.Y, b.Y);
        Assert.InRange(2340 - b.Right - a.X, -1, 1); // the pair is centred (whole pixels)
        Assert.True(a.Bottom <= 1080 - 72);    // above the gesture bar
    }

    [Fact]
    public void EveryWeaponHasExactlyOneButtonAndTheButtonMapsBackToIt()
    {
        foreach (var weapon in Enum.GetValues<WeaponKind>())
        {
            int button = HudLayout.ButtonOf(weapon);
            Assert.Equal(weapon, HudLayout.ButtonWeapons[button]);
            Assert.Single(HudLayout.ButtonWeapons, w => w == weapon);
        }
    }

    [Fact]
    public void EveryWeaponHasAButton()
    {
        Assert.Equal(Enum.GetValues<WeaponKind>().Length, HudLayout.ButtonCount);
    }

    [Fact]
    public void ButtonOfAnUnknownWeaponThrowsAndNamesIt()
    {
        var unknown = (WeaponKind)Enum.GetValues<WeaponKind>().Length;
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => HudLayout.ButtonOf(unknown));
        Assert.Equal("weapon", thrown.ParamName);
        Assert.Equal(unknown, thrown.ActualValue);
    }

    [Fact]
    public void ButtonsDoNotOverlapAndHitTestingFindsTheRightOne()
    {
        var a = HudLayout.ButtonRect(0, 1170, 540, 2f, 0);
        var b = HudLayout.ButtonRect(1, 1170, 540, 2f, 0);
        Assert.False(a.Contains(b.CenterX, b.CenterY));
        Assert.True(a.Contains(a.CenterX, a.CenterY));
        Assert.True(a.Contains(a.X, a.Y));
        Assert.False(a.Contains(a.Right, a.Y)); // right edge is outside
    }

    // Breaks if the torch button covers a weapon button, leaves the row or runs off a phone screen.
    [Fact]
    public void TheTorchButtonSitsRightOfTheWeaponPair()
    {
        const int width = 2340, height = 1080, inset = 72;
        const float density = 2.6f;
        var last = HudLayout.ButtonRect(HudLayout.ButtonCount - 1, width, height, density, inset);
        var torch = HudLayout.TorchButtonRect(width, height, density, inset);

        Assert.True(torch.X > last.Right);
        Assert.Equal((last.Y, last.W, last.H), (torch.Y, torch.W, torch.H));
        Assert.True(torch.Right <= width);
    }

    [Fact]
    public void BarsStayInsideTheSafeInsets()
    {
        var hero = HudLayout.HeroBar(2.6f, 100, 80);
        var enemy = HudLayout.EnemyBar(2340, 2.6f, 120, 80);
        Assert.True(hero.X >= 100 && hero.Y >= 80);
        Assert.True(enemy.Right <= 2340 - 120 && enemy.Y >= 80);
        Assert.Equal(hero.W, enemy.W);
    }

    [Fact]
    public void FontScaleIsAtLeastTwo()
    {
        Assert.Equal(2, HudLayout.Metrics(1f).FontScale);
        Assert.Equal(3, HudLayout.Metrics(2.6f).FontScale);
    }

    // Breaks if the options button covers another button or the version label, or sits under a cutout: phone, desktop, narrow phone.
    [Theory]
    [InlineData(2340, 1080, 3f)]
    [InlineData(1024, 704, 1f)]
    [InlineData(1600, 720, 2f)]
    public void TheOptionsButtonCollidesWithNothingAndKeepsClearOfTheInsets(int width, int height, float density)
    {
        const int inset = 60;
        var options = HudLayout.OptionsButtonRect(height, density, inset, inset);
        Assert.True(options.X >= inset && options.Bottom <= height - inset);
        Assert.All(Enumerable.Range(0, HudLayout.ButtonCount), i => Assert.False(options.Intersects(HudLayout.ButtonRect(i, width, height, density, inset))));
        Assert.False(options.Intersects(HudLayout.TorchButtonRect(width, height, density, inset)));
        Assert.False(options.Intersects(HudLayout.VersionLabel("v1.2.3-preview.45+abcdef0", width, height, density, inset, inset).Bounds));
    }
}
