using System;
using System.Linq;
using Game.Client.Input;
using Game.Client.Runs;
using Game.Core;
using Playtest.Tests.Support;
using Playtest.Recording;
using Playtest.Session;
using Playtest.Gates;
using Xunit;

namespace Playtest.Tests.Session;

public class PlaySessionTests
{
    const int WaitTicks = 100, HitTick = 3, DeathTick = 4;

    readonly SessionRig _rig = new();

    static PlayerInput TapEnemy => new PlayerInput.Pointer(ScriptAction.Tap, FakeGame.EnemyX, FakeGame.EnemyY);

    /// <summary>Breaks if an input takes effect at once, so enemies never get to strike first, or a tap is not down then up.</summary>
    [Fact]
    public void ATapIsPressedAfterTheDelayAndReleasedATickLater()
    {
        _rig.Session.Start();

        var reply = _rig.Session.Play(TapEnemy);

        var pointers = _rig.Game.Steps.Where(step => step.Step.Pointer.HasValue).Select(step => (step.Tick, step.Step.Pointer!.Value.Phase));
        Assert.Equal([(SessionRig.DelayTicks, PointerPhase.Down), (SessionRig.DelayTicks + 1, PointerPhase.Up)], pointers);
        Assert.Equal(SessionRig.DelayTicks + 2, reply.Tick);
    }

    /// <summary>Breaks if a held finger is released by itself.</summary>
    [Fact]
    public void ADownIsOneEvent()
    {
        _rig.Session.Start();

        Assert.Equal(SessionRig.DelayTicks + 1, _rig.Session.Play(new PlayerInput.Pointer(ScriptAction.Down, 1, 1)).Tick);
    }

    /// <summary>Breaks if a wait runs on past the hero being hit.</summary>
    [Fact]
    public void AWaitEndsWhenTheHeroIsHit()
    {
        _rig.Game.HitAtTick = HitTick;
        _rig.Session.Start();

        Assert.Equal(HitTick, _rig.Session.Play(new PlayerInput.Wait(WaitTicks)).Tick);
    }

    /// <summary>Breaks if a wait runs on past an enemy dying.</summary>
    [Fact]
    public void AWaitEndsWhenAnEnemyDies()
    {
        _rig.Game.DiesAtTick = DeathTick;
        _rig.Session.Start();

        Assert.Equal(DeathTick, _rig.Session.Play(new PlayerInput.Wait(WaitTicks)).Tick);
    }

    /// <summary>Breaks if an uneventful wait is cut short.</summary>
    [Fact]
    public void AnUneventfulWaitLastsAsLongAsAsked()
    {
        _rig.Session.Start();

        Assert.Equal(WaitTicks, _rig.Session.Play(new PlayerInput.Wait(WaitTicks)).Tick);
    }

    /// <summary>Breaks if a run cannot be replayed from its log: the game, each input with its tick, the hashes and the end.</summary>
    [Fact]
    public void TheLogHoldsTheGameEveryInputWithItsTickAndTheHashes()
    {
        _rig.Session.Start();
        _rig.Session.Play(new PlayerInput.Key(HeldKey.Torch));
        _rig.Session.Play(TapEnemy);
        _rig.Session.Play(new PlayerInput.Wait(WaitTicks));
        _rig.Session.End();
        _rig.CloseAndReadLog();

        var record = RunRecord.Read(_rig.FileSystem, _rig.Folder.LogPath);

        Assert.Equal(_rig.Game.Identity, record.Header.Identity);
        Assert.Equal(_rig.Game.Steps.Where(step => step.Step != new HeldStep(Advance: true)).Select(step => step.Tick), record.Inputs.Keys.Order());
        int end = _rig.Game.Facts.Tick;
        Assert.Equal(end, record.EndTick);
        Assert.Equal(Enumerable.Range(0, end / SessionRig.HashInterval + 1).Select(n => n * SessionRig.HashInterval).Append(end), record.Hashes.Keys.Order());
    }

    /// <summary>Breaks if a black screen does not stop the run at once, or the reason is not logged.</summary>
    [Fact]
    public void APlantedBlackScreenStopsTheRun()
    {
        _rig.Game.BlackScreen = true;

        var reply = _rig.Session.Start();

        Assert.Equal(ScreenAliveGate.Name, reply.Failure?.Gate);
        Assert.Contains("\"stopped\"", _rig.CloseAndReadLog());
        Assert.Throws<InvalidOperationException>(() => _rig.Session.Play(TapEnemy));
    }

    /// <summary>Breaks if a frozen picture is driven on.</summary>
    [Fact]
    public void APlantedFrozenPictureStopsTheRun()
    {
        _rig.Game.FrozenPicture = true;
        _rig.Session.Start();

        Assert.Equal(ScreenAliveGate.Name, _rig.Session.Play(new PlayerInput.Wait(WaitTicks)).Failure?.Gate);
    }

    /// <summary>Breaks if clicks that do nothing are driven on.</summary>
    [Fact]
    public void PlantedDeadClicksStopTheRun()
    {
        _rig.Game.ClicksDoNothing = true;
        _rig.Session.Start();

        var replies = Enumerable.Range(0, ClicksLandGate.MissLimit).Select(_ => _rig.Session.Play(TapEnemy)).ToList();

        Assert.Equal(ClicksLandGate.Name, replies[^1].Failure?.Gate);
        Assert.All(replies.Take(ClicksLandGate.MissLimit - 1), reply => Assert.Null(reply.Failure));
    }

    /// <summary>Breaks if quitting is taken as a move in the game.</summary>
    [Fact]
    public void QuitIsNotATurn()
    {
        _rig.Session.Start();

        Assert.Throws<InvalidOperationException>(() => _rig.Session.Play(new PlayerInput.Quit()));
    }

    /// <summary>Breaks if a run goes on although its enemy is never drawn.</summary>
    [Fact]
    public void AnEnemyThatIsNeverDrawnStopsTheRun()
    {
        var rig = new SessionRig();
        rig.Game.InvisibleEnemy = true;
        var reply = rig.Session.Start();
        for (int turn = 1; turn < StateVisibleGate.HiddenLimit; turn++) reply = rig.Session.Play(new PlayerInput.Wait(1));

        Assert.Equal(StateVisibleGate.Name, reply.Failure?.Gate);
    }

    /// <summary>Breaks if a won run is driven on, so that a tap restarts it, or the log does not say it was won.</summary>
    [Fact]
    public void AClearedLevelEndsTheRun()
    {
        _rig.Game.ClearedAtTick = HitTick;
        _rig.Session.Start();

        var reply = _rig.Session.Play(new PlayerInput.Wait(WaitTicks));

        Assert.True(reply.LevelCleared);
        Assert.Equal(HitTick, reply.Tick);
        Assert.Throws<InvalidOperationException>(() => _rig.Session.Play(TapEnemy));
        _rig.CloseAndReadLog();
        var record = RunRecord.Read(_rig.FileSystem, _rig.Folder.LogPath);
        Assert.Equal(HitTick, record.Cleared?.Tick);
        Assert.Equal(HitTick, record.EndTick);
    }

    /// <summary>A delay long enough that a press after it counts as the tap that restarts a won game.</summary>
    const int LongDelayTicks = 2 * GameConfig.TickRate;

    /// <summary>Breaks if an input still on its way when the level is won reaches the game: it restarts it, and the win is lost.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AWinDuringTheInputDelayEndsTheRunBeforeTheInput(bool tap)
    {
        var rig = new SessionRig(LongDelayTicks);
        rig.Game.ClearedAtTick = HitTick;
        rig.Session.Start();

        var reply = rig.Session.Play(tap ? TapEnemy : new PlayerInput.Key(HeldKey.Restart));

        Assert.True(reply.LevelCleared);
        Assert.Equal(HitTick, reply.Tick);
        rig.CloseAndReadLog();
        var record = RunRecord.Read(rig.FileSystem, rig.Folder.LogPath);
        Assert.Equal(HitTick, record.Cleared?.Tick);
        Assert.Empty(record.Inputs);
    }
}
