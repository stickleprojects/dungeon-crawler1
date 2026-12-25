using Game.Client.Cameras;
using Xunit;

namespace Game.Client.Tests.Cameras;

public class ViewMapTests
{
    [Fact]
    public void Centres_and_scales_like_the_present_step()
    {
        var m = new ViewMap(2340, 1056, 390, 176); // 6x, 2340 - 2340 = 0 side bars, 0 top bars
        Assert.Equal(6, m.Scale);
        var m2 = new ViewMap(1024, 704, 256, 176); // 4x -> 1024x704
        Assert.Equal(4, m2.Scale);
        Assert.Equal(0, m2.DestX);
        var m3 = new ViewMap(1100, 800, 256, 176); // 4x, 1024x704 centred
        Assert.Equal(38, m3.DestX); Assert.Equal(48, m3.DestY);
        var (ix, iy) = m3.ToInternal(38 + 8, 48 + 20);
        Assert.Equal(2f, ix); Assert.Equal(5f, iy);
    }

    [Fact]
    public void Round_trip_screen_internal()
    {
        var m = new ViewMap(2340, 1080, 390, 176);
        var (px, py) = m.ToPhysical(100.5f, 40.25f);
        var (ix, iy) = m.ToInternal(px, py);
        Assert.Equal(100.5f, ix, 3); Assert.Equal(40.25f, iy, 3);
    }
}

public class ViewMapShiftTests
{
    [Fact]
    public void Shift_and_margin_map_a_tap_back_to_the_drawn_target_pixel()
    {
        // 6x, target has a 1 px margin, picture shifted 3 px right and 2 px up on the screen
        var m = new ViewMap(2340, 1080, 390, 176, 3, -2, 1);
        // target pixel (11, 21) is drawn at screen x = (11-1)*6 + 0 + 3 = 63 .. 68, y = (21-1)*6 + 12 - 2 = 130 .. 135
        var (ix, iy) = m.ToInternal(63.5f, 130.5f);
        Assert.Equal(11, (int)ix); Assert.Equal(21, (int)iy);
        var (ix2, _) = m.ToInternal(62.5f, 130.5f); // one physical pixel left of it is the previous target pixel
        Assert.Equal(10, (int)ix2);
        var (px, py) = m.ToPhysical(11f, 21f);
        Assert.Equal(63f, px, 3); Assert.Equal(130f, py, 3);
    }

    [Fact]
    public void No_shift_no_margin_is_the_old_mapping()
    {
        var a = new ViewMap(2340, 1080, 390, 176); var b = new ViewMap(2340, 1080, 390, 176, 0, 0, 0);
        Assert.Equal(a.ToInternal(500, 300), b.ToInternal(500, 300));
    }
}
