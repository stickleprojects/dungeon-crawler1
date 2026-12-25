using System;
using Game.Client;
using Game.Core;
using Xunit;
using Game.Client.Cameras;

namespace Game.Client.Tests.Cameras;

public class CameraTests
{
    static Camera Make(int margin = 1, int scale = 6)
    {
        var c = new Camera();
        c.Configure(14f, 390, 176, scale, margin);
        return c;
    }

    [Fact]
    public void PlacedFocusLandsAtTheFixedScreenSpot()
    {
        var c = Make();
        c.Place(5.3f, 7.9f, subpixel: false);
        var p = c.Proj(5.3f, 0, 7.9f);
        Assert.Equal(390 / 2f + 1, p.X, 0.5f);
        Assert.Equal(176 * 0.64f + 1, p.Y, 0.5f);
    }

    [Fact]
    public void WholePixelOriginAndShiftSumToTheExactOrigin()
    {
        var c = Make(scale: 6);
        c.Place(5.37f, 7.91f, subpixel: true);
        Assert.Equal(MathF.Round(c.ExactOx), c.Ox);
        Assert.True(Math.Abs(c.ShiftX) <= 3 && Math.Abs(c.ShiftY) <= 3); // at most half an internal pixel, in physical px
        Assert.Equal(c.ExactOx, c.EffOx, 1f / 6f);
        Assert.Equal(c.ExactOy, c.EffOy, 1f / 6f);
    }

    [Fact]
    public void WithoutSubpixelThereIsNoShift()
    {
        var c = Make();
        c.Place(5.37f, 7.91f, subpixel: false);
        Assert.Equal(0, c.ShiftX);
        Assert.Equal(0, c.ShiftY);
        Assert.Equal(c.Ox, c.EffOx);
    }

    static LeanInputs NoEnemy => new(false, false, 0, 0);

    [Fact]
    public void LockedCameraHasNoLagOnTheHero()
    {
        var c = Make();
        var f = new SmoothFollow().Focus(new Vec3(6f, 0f, 4f), NoEnemy, 1 / 60f);
        c.Place(f.X, f.Z, true);
        var lag = c.Lag(6f, 4f);
        Assert.Equal(0f, lag.X, 0.01f);
        Assert.Equal(0f, lag.Y, 0.01f);
    }

    [Fact]
    public void ProjectionIsIsometricAndRoundsToWholePixels()
    {
        var c = Make(margin: 0);
        c.Ox = 100; c.Oy = 100;
        var p = c.ProjI(1, 0, 0);
        Assert.Equal(100 + (int)MathF.Round(Camera.Inv2 * 14f), p.X);
        Assert.Equal(100 + (int)MathF.Round(Camera.Inv2 * Camera.Sin30 * 14f), p.Y);
    }
}
