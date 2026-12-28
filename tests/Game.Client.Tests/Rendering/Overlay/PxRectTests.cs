using Xunit;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Tests.Rendering.Overlay;

/// <summary>PxRect.Intersect and Intersects must match XNA's Rectangle.Intersect and Rectangle.Intersects, because the jitter trace and the wall fade replaced the XNA calls with these.</summary>
public class PxRectTests
{
    static readonly PxRect _base = new(10, 20, 30, 40); // spans x 10..40, y 20..60

    [Fact]
    public void OverlappingRectanglesIntersectInTheirOverlap()
    {
        var other = new PxRect(25, 50, 30, 40);
        Assert.True(_base.Intersects(other));
        Assert.Equal(new PxRect(25, 50, 15, 10), PxRect.Intersect(_base, other));
    }

    [Fact]
    public void IntersectionDoesNotDependOnTheOrderOfTheArguments()
    {
        var other = new PxRect(25, 50, 30, 40);
        Assert.Equal(PxRect.Intersect(_base, other), PxRect.Intersect(other, _base));
        Assert.Equal(_base.Intersects(other), other.Intersects(_base));
    }

    [Fact]
    public void RectanglesThatOnlyTouchAlongAnEdgeDoNotIntersect()
    {
        var touchingRight = new PxRect(_base.Right, _base.Y, 5, _base.H);
        var touchingBelow = new PxRect(_base.X, _base.Bottom, _base.W, 5);
        Assert.False(_base.Intersects(touchingRight));
        Assert.False(_base.Intersects(touchingBelow));
        Assert.Equal(PxRect.Empty, PxRect.Intersect(_base, touchingRight));
        Assert.Equal(PxRect.Empty, PxRect.Intersect(_base, touchingBelow));
    }

    [Fact]
    public void RectanglesThatAreApartIntersectAsEmpty()
    {
        var apart = new PxRect(100, 200, 5, 5);
        Assert.False(_base.Intersects(apart));
        Assert.Equal(PxRect.Empty, PxRect.Intersect(_base, apart));
    }

    [Fact]
    public void ARectangleInsideAnotherIntersectsAsTheInnerOne()
    {
        var inner = new PxRect(15, 25, 5, 5);
        Assert.True(_base.Intersects(inner));
        Assert.Equal(inner, PxRect.Intersect(_base, inner));
        Assert.Equal(inner, PxRect.Intersect(inner, _base));
    }

    [Fact]
    public void ARectangleHangingOffTheNegativeSideIsClippedToTheOther()
    {
        // The jitter window is clipped to the render target at (0, 0): a window that starts left of it keeps only the part inside.
        var target = new PxRect(0, 0, 100, 50);
        var window = new PxRect(-20, -10, 72, 48);
        Assert.Equal(new PxRect(0, 0, 52, 38), PxRect.Intersect(window, target));
    }
}
