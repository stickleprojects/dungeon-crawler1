using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Game.Client.Diagnostics.Stress;
using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Rendering.Overlay;
using Xunit;

namespace Game.Client.Tests.Runs;

[Collection(HeadlessCollection.Name)]
public sealed class HeldRunTests : IDisposable
{
    const string PicturePath = "/shots/held.png";
    const int IdleFrames = 5, TicksToGetMoving = 2;
    const float Tolerance = 0.0001f;
    const float InsideTheEdgePx = 2f; // clear of the rounding to whole pixels

    readonly MockFileSystem _fileSystem = new();
    readonly HeldRun _run = new();
    readonly GameShell _shell;

    public HeldRunTests(HeadlessDisplay display)
    {
        ArgumentNullException.ThrowIfNull(display);
        var options = new GameOptions { Run = new RunOptions { MapFile = Rooms.ScreenshotMap } };
        var settings = DisplaySettingsFactory.Create(options.Render.InternalHeightPx, isScreenshot: true, windowOverride: null);
        var camera = CameraSettingsFactory.FromOptions(options.Render, options.Run, isScreenshot: false);
        _shell = new GameShell(settings, camera, _run, options, new SafeArea(), _fileSystem, new EmbeddedLevelFiles());
        _shell.RunOneFrame();
    }

    public void Dispose()
    {
        using var game = _shell;
        using var release = new TextureRelease(_shell);
    }

    void Frame(HeldStep step)
    {
        _run.Ask(step);
        _shell.RunOneFrame();
    }

    /// <summary>Breaks if a held game moves on its own.</summary>
    [Fact]
    public void FramesThatAskForNothingDoNotStepTheWorld()
    {
        for (int frame = 0; frame < IdleFrames; frame++) _shell.RunOneFrame();

        Assert.Equal(0, _run.Facts().Tick);
    }

    /// <summary>Breaks if one step is not exactly one tick.</summary>
    [Fact]
    public void AnAdvancingFrameStepsOneTick()
    {
        Frame(new HeldStep(Advance: true));

        Assert.Equal(1, _run.Facts().Tick);
    }

    /// <summary>Breaks if a second request silently replaces one that has not run.</summary>
    [Fact]
    public void AskingTwiceWithoutAFrameThrows()
    {
        _run.Ask(new HeldStep(Advance: true));

        Assert.Throws<InvalidOperationException>(() => _run.Ask(new HeldStep(Advance: true)));
    }

    /// <summary>Breaks if the picture is not the screen's size, or is not saved where it was asked.</summary>
    [Fact]
    public void APictureIsSavedAndKeptAtTheScreenSize()
    {
        Assert.Null(_run.Picture);

        Frame(new HeldStep(PicturePath: PicturePath));

        Assert.True(_fileSystem.File.Exists(PicturePath));
        Assert.Equal(_run.ScreenSize, (_run.Picture!.Width, _run.Picture.Height));
        Assert.Equal(_run.Picture.Width * _run.Picture.Height, _run.Picture.Pixels.Length);
    }

    /// <summary>Breaks if a press does not go through the game's pointer path: the sword button's neighbour selects the fireball.</summary>
    [Fact]
    public void APressOnTheFireButtonSelectsTheFireball()
    {
        var (width, height) = _run.ScreenSize;
        var button = HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), width, height, new RenderOptions().Density, 0);

        Frame(new HeldStep(Advance: true, Pointer: new HeldPointer(PointerPhase.Down, button.CenterX, button.CenterY)));

        Assert.Equal(WeaponKind.Fireball, _run.Facts().Weapon);
    }

    /// <summary>Breaks if the torch or restart key is not acted on.</summary>
    [Fact]
    public void TheTorchKeyLightsTheTorchAndTheRestartKeyStartsAgain()
    {
        Frame(new HeldStep(Advance: true, Key: HeldKey.Torch));
        Assert.True(_run.Facts().TorchLit);

        Frame(new HeldStep(Advance: true, Key: HeldKey.Restart));

        Assert.False(_run.Facts().TorchLit);
        Assert.Equal(2, _run.Facts().Tick); // the clock keeps counting across a restart
    }

    /// <summary>Breaks if the positions a referee is given are not where a tap hits: a tap there must order the attack.</summary>
    [Fact]
    public void ATapWhereTheFactsPutAnEnemyOrdersAnAttackOnIt()
    {
        var enemy = _run.Facts().Things.First(thing => thing.Kind == EntityKind.Banshee);

        Frame(new HeldStep(Advance: true, Pointer: new HeldPointer(PointerPhase.Down, (int)enemy.ScreenX, (int)enemy.ScreenY)));

        Assert.Equal(CommandOrder.Attack, _run.Facts().Order);
        Assert.Equal(enemy.Id, _run.Facts().OrderTargetId);
    }

    /// <summary>Breaks if the half height a referee is given is not the body's: an enemy is taken by a tap near its top, above its tap circle.</summary>
    [Fact]
    public void ATapNearTheTopOfAnEnemysBodyOrdersAnAttackOnIt()
    {
        var enemy = _run.Facts().Things.First(thing => thing.Kind == EntityKind.Banshee);
        float top = enemy.ScreenY - enemy.HalfHeightPx + InsideTheEdgePx;

        Frame(new HeldStep(Advance: true, Pointer: new HeldPointer(PointerPhase.Down, (int)enemy.ScreenX, (int)top)));

        Assert.True(top < enemy.ScreenY - enemy.RadiusPx);
        Assert.Equal(enemy.Id, _run.Facts().OrderTargetId);
    }

    /// <summary>Breaks if the map cannot be told apart from another by name and content.</summary>
    [Fact]
    public void TheMapIsNamedAndHashed()
    {
        Assert.Equal(Rooms.ScreenshotMap, _run.MapName);
        Assert.Equal(Level.Load(Rooms.ScreenshotMap, _fileSystem, new EmbeddedLevelFiles()).ContentHash(), _run.MapHash);
    }

    /// <summary>Breaks if a playtester report does not say which balance it was played with.</summary>
    [Fact]
    public void WhatItRanOnNamesTheBalance()
    {
        Assert.Contains(StressInfo.BalanceKey(TestBalance.Shipped.Hash), _run.RanOn);
    }

    /// <summary>Breaks if a looked-at frame does not say which characters it drew, or saves a file nobody asked for.</summary>
    [Fact]
    public void ALookSaysWhoWasDrawnAndSavesNoFile()
    {
        Frame(new HeldStep(Look: true));

        var hero = _run.Drawn!.Characters.Single(character => character.Kind == EntityKind.Hero);
        Assert.Equal("idle", hero.Animation);
        Assert.InRange(hero.Frame, 0, hero.FrameCount - 1);
        Assert.Contains(_run.Drawn.Characters, character => character.Kind == EntityKind.Banshee);
        Assert.Empty(_fileSystem.AllFiles);
    }

    /// <summary>Breaks if a frame asked for between two ticks is drawn on a tick, so smoothing would go unseen.</summary>
    [Fact]
    public void AHalfFrameDrawsAMovingThingBetweenItsTicks()
    {
        int enemy = _run.Facts().Things.First(thing => thing.Kind == EntityKind.Banshee).Id;
        for (int tick = 0; tick < TicksToGetMoving; tick++) Frame(new HeldStep(Advance: true));
        float At(HeldStep step)
        {
            Frame(step with { Look = true });
            var ground = _run.Drawn!.Characters.Single(character => character.Id == enemy).Ground;
            return ground.X + ground.Z; // it may walk along either axis
        }

        float before = At(new HeldStep(Advance: true));
        float between = At(new HeldStep(Alpha: 0.5f));
        float after = At(new HeldStep(Alpha: 1f));

        Assert.NotEqual(before, after);
        Assert.Equal((before + after) / 2, between, Tolerance);
    }
}
