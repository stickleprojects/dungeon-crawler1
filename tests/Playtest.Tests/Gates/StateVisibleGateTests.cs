using Game.Core;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Gates;
using Xunit;

namespace Playtest.Tests.Gates;

public class StateVisibleGateTests
{
    const int First = 3, Second = 5, Seen = StateVisibleGate.MinPixels, Unseen = StateVisibleGate.MinPixels - 1;

    readonly StateVisibleGate _gate = new();

    static Sighting Of(int id, int changed) => new(id, EntityKind.Banshee, 10, 10, changed);

    GateFailure? Check(params Sighting[] sightings) => _gate.Check(new Turn(null, null,
        new HeldFacts(1, 1, WorldOutcome.Playing, 30, 0, CommandOrder.None, -1, WeaponKind.Melee, [WeaponKind.Melee], false, []), new HeldPicture(1, 1, [0]), sightings));

    GateFailure? CheckTimes(int times, params Sighting[] sightings)
    {
        GateFailure? failure = null;
        for (int turn = 0; turn < times; turn++) failure = Check(sightings);
        return failure;
    }

    /// <summary>Breaks if an enemy that is never to be seen is let through for ever, or fails the run at once.</summary>
    [Fact]
    public void AnEnemyUnseenTurnAfterTurnFailsAtTheLimit()
    {
        Assert.Null(CheckTimes(StateVisibleGate.HiddenLimit - 1, Of(First, Unseen)));

        Assert.Equal(StateVisibleGate.Name, Check(Of(First, Unseen))?.Gate);
    }

    /// <summary>Breaks if an enemy that shows is failed.</summary>
    [Fact]
    public void AnEnemyThatShowsNeverFails()
    {
        Assert.Null(CheckTimes(StateVisibleGate.HiddenLimit * 2, Of(First, Seen)));
    }

    /// <summary>Breaks if being seen once does not start the count again.</summary>
    [Fact]
    public void BeingSeenStartsTheCountAgain()
    {
        CheckTimes(StateVisibleGate.HiddenLimit - 1, Of(First, Unseen));
        Check(Of(First, Seen));

        Assert.Null(Check(Of(First, Unseen)));
    }

    /// <summary>Breaks if a turn on which the enemy was not expected (off screen) is counted with those before it.</summary>
    [Fact]
    public void GoingOffScreenStartsTheCountAgain()
    {
        CheckTimes(StateVisibleGate.HiddenLimit - 1, Of(First, Unseen));
        Check();

        Assert.Null(Check(Of(First, Unseen)));
    }

    /// <summary>Breaks if two enemies' unseen turns are added up.</summary>
    [Fact]
    public void EachEnemyIsCountedOnItsOwn()
    {
        CheckTimes(StateVisibleGate.HiddenLimit - 1, Of(First, Unseen));

        Assert.Null(Check(Of(Second, Unseen)));
    }
}
