using Xunit;

namespace Game.Client.Tests;

/// <summary>PxRect.Intersect and Intersects must match XNA's Rectangle.Intersect and Rectangle.Intersects, because the jitter trace and the wall fade replaced the XNA calls with these.</summary>
public class PxRectTests
{
    static readonly PxRect Base = new(10, 20, 30, 40); // spans x 10..40, y 20..60

    [Fact]
    public void OverlappingRectanglesIntersectInTheirOverlap()
    {
        var other = new PxRect(25, 50, 30, 40);
        Assert.True(Base.Intersects(other));
        Assert.Equal(new PxRect(25, 50, 15, 10), PxRect.Intersect(Base, other));
    }

    [Fact]
    public void IntersectionDoesNotDependOnTheOrderOfTheArguments()
    {
        var other = new PxRect(25, 50, 30, 40);
        Assert.Equal(PxRect.Intersect(Base, other), PxRect.Intersect(other, Base));
        Assert.Equal(Base.Intersects(other), other.Intersects(Base));
    }

    [Fact]
    public void RectanglesThatOnlyTouchAlongAnEdgeDoNotIntersect()
    {
        var touchingRight = new PxRect(Base.Right, Base.Y, 5, Base.H);
        var touchingBelow = new PxRect(Base.X, Base.Bottom, Base.W, 5);
        Assert.False(Base.Intersects(touchingRight));
        Assert.False(Base.Intersects(touchingBelow));
        Assert.Equal(PxRect.Empty, PxRect.Intersect(Base, touchingRight));
        Assert.Equal(PxRect.Empty, PxRect.Intersect(Base, touchingBelow));
    }

    [Fact]
    public void RectanglesThatAreApartIntersectAsEmpty()
    {
        var apart = new PxRect(100, 200, 5, 5);
        Assert.False(Base.Intersects(apart));
        Assert.Equal(PxRect.Empty, PxRect.Intersect(Base, apart));
    }

    [Fact]
    public void ARectangleInsideAnotherIntersectsAsTheInnerOne()
    {
        var inner = new PxRect(15, 25, 5, 5);
        Assert.True(Base.Intersects(inner));
        Assert.Equal(inner, PxRect.Intersect(Base, inner));
        Assert.Equal(inner, PxRect.Intersect(inner, Base));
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
