using Game.Client;
using Xunit;

namespace Game.Client.Tests;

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
    public void ButtonsDoNotOverlapAndHitTestingFindsTheRightOne()
    {
        var a = HudLayout.ButtonRect(0, 1170, 540, 2f, 0);
        var b = HudLayout.ButtonRect(1, 1170, 540, 2f, 0);
        Assert.False(a.Contains(b.CenterX, b.CenterY));
        Assert.True(a.Contains(a.CenterX, a.CenterY));
        Assert.True(a.Contains(a.X, a.Y));
        Assert.False(a.Contains(a.Right, a.Y)); // right edge is outside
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
}
