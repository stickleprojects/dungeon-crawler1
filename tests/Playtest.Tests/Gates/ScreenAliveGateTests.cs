using Game.Core;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Gates;
using Xunit;

namespace Playtest.Tests.Gates;

public class ScreenAliveGateTests
{
    const int Side = 100;

    readonly ScreenAliveGate _gate = new();

    static HeldFacts Facts(int tick, int heroHp) => new(tick, (ulong)tick, WorldOutcome.Playing, heroHp, 0, CommandOrder.None, -1, WeaponKind.Melee, [WeaponKind.Melee], false, []);

    /// <summary>A picture whose first <paramref name="drawnShare"/> is many colours and the rest black.</summary>
    static HeldPicture Picture(double drawnShare, int seed = 0)
    {
        var pixels = new uint[Side * Side];
        for (int i = 0; i < (int)(pixels.Length * drawnShare); i++) pixels[i] = (uint)((i + seed) % 31 + 1) << 3;
        return new HeldPicture(Side, Side, pixels);
    }

    GateFailure? Check(HeldPicture picture, int tick, int heroHp = 30) => _gate.Check(new Turn(null, null, Facts(tick, heroHp), picture, []));

    /// <summary>Breaks if a black screen with only a HUD on it passes.</summary>
    [Fact]
    public void ABlackScreenWithAHudOnItFails()
    {
        Assert.Equal(ScreenAliveGate.Name, Check(Picture(0.02), 0)?.Gate);
    }

    /// <summary>Breaks if a room with black around it is taken for a black screen.</summary>
    [Fact]
    public void APictureThatIsHalfBlackPasses()
    {
        Assert.Null(Check(Picture(0.5), 0));
    }

    /// <summary>Breaks if a frozen picture passes while the game moves on.</summary>
    [Fact]
    public void TheSamePictureOverManyTicksOfChangeFails()
    {
        Assert.Null(Check(Picture(0.5), 0, heroHp: 30));

        Assert.Equal(ScreenAliveGate.Name, Check(Picture(0.5), ScreenAliveGate.FrozenTicks, heroHp: 29)?.Gate);
    }

    /// <summary>Breaks if a short pause in the picture stops a run.</summary>
    [Fact]
    public void TheSamePictureForFewerTicksPasses()
    {
        Check(Picture(0.5), 0, heroHp: 30);

        Assert.Null(Check(Picture(0.5), ScreenAliveGate.FrozenTicks - 1, heroHp: 29));
    }

    /// <summary>Breaks if a quiet game, where nothing should change on screen, is called frozen.</summary>
    [Fact]
    public void TheSamePictureWhileNothingHappensPasses()
    {
        Check(Picture(0.5), 0);

        Assert.Null(Check(Picture(0.5), ScreenAliveGate.FrozenTicks * 2));
    }

    /// <summary>Breaks if a changing picture does not start the count again.</summary>
    [Fact]
    public void AChangedPictureStartsTheCountAgain()
    {
        Check(Picture(0.5), 0, heroHp: 30);
        Check(Picture(0.5, seed: 1), ScreenAliveGate.FrozenTicks - 1, heroHp: 29);

        Assert.Null(Check(Picture(0.5, seed: 1), ScreenAliveGate.FrozenTicks + 1, heroHp: 28));
    }
}
