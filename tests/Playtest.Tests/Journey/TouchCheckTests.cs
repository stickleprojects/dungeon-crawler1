using System.Collections.Generic;
using Game.Client.Runs;
using Game.Core;
using Playtest.Journey;
using Xunit;

namespace Playtest.Tests.Journey;

public sealed class TouchCheckTests
{
    static IReadOnlyList<PointerOutcome> OnePairList(Command command, CommandResult? result = null) => [new PointerOutcome(command, result ?? CommandResult.Ok)];

    static Vec3 AnyFloorPoint() => new(3f, 0f, 4f);

    /// <summary>Breaks if the rounding of a tap to a pixel counts as another place.</summary>
    [Fact]
    public void ATapAPixelOffIsTheSameWalk() =>
        Assert.Null(TouchCheck.Difference(new MoveTo(AnyFloorPoint()), OnePairList(new MoveTo(AnyFloorPoint() with { X = AnyFloorPoint().X + 0.1f }))));

    /// <summary>Breaks if a throw or walk to another place passes for the one meant.</summary>
    [Fact]
    public void AThrowElsewhereIsADifference() =>
        Assert.NotNull(TouchCheck.Difference(new Attack(AnyFloorPoint()), OnePairList(new Attack(AnyFloorPoint() with { Z = 9f }))));

    /// <summary>Breaks if a gesture that did nothing passes.</summary>
    [Fact]
    public void NoCommandIsADifference() => Assert.Contains("no command", TouchCheck.Difference(new ToggleTorch(), []));

    /// <summary>Breaks if a refused command passes: the reason must be kept for the record.</summary>
    [Fact]
    public void ARefusalIsADifferenceThatNamesWhy() =>
        Assert.Contains("too far", TouchCheck.Difference(new ToggleTorch(), OnePairList(new ToggleTorch(), CommandResult.Reject("too far"))));
}
