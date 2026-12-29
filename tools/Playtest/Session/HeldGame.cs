using System;
using System.IO.Abstractions;
using Game.Client;
using Game.Client.Cameras;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Core.Balancing;
using Microsoft.Xna.Framework.Graphics;

namespace Playtest.Session;

/// <summary>The real game, held: a <see cref="GameShell"/> in a <see cref="HeldRun"/> with the settings of live play. It needs a display (run.sh gives it a private one).</summary>
public sealed class HeldGame : IHeldGame, IDisposable
{
    readonly HeldRun _run = new();
    readonly GameShell _shell;
    readonly IFileSystem _fileSystem;
    readonly float _density;
    readonly int _internalHeight;

    public HeldGame(GameRequest request, IFileSystem fileSystem, ILevelFiles? levelFiles = null, string? tuneSet = null)
    {
        var options = new GameOptions { Run = new RunOptions { MapFile = request.Map, Seed = request.Seed, Difficulty = request.Difficulty, HeroStartStateJson = request.HeroStartState, TuneSet = tuneSet } };
        _fileSystem = fileSystem;
        _density = options.Render.Density;
        _internalHeight = options.Render.InternalHeightPx;
        // The reference picture size (1024 x 704), with the camera of live play.
        var display = DisplaySettingsFactory.Create(_internalHeight, isScreenshot: true, windowOverride: null);
        var camera = CameraSettingsFactory.FromOptions(options.Render, options.Run, isScreenshot: false);
        _shell = new GameShell(display, camera, _run, options, new SafeArea(), fileSystem, levelFiles);
        try
        {
            _shell.RunOneFrame(); // builds the game; the facts are those of tick 0
        }
        catch
        {
            _shell.Dispose();
            throw;
        }
    }

    public void Frame(HeldStep step)
    {
        _run.Ask(step);
        _shell.RunOneFrame();
    }

    public HeldFacts Facts => _run.Facts();

    public HeldPicture Picture => _run.Picture ?? throw new InvalidOperationException("no frame has been asked for a picture yet");

    public DrawnFrame Drawn => _run.Drawn ?? throw new InvalidOperationException("no frame has been looked at yet");

    public void SavePicture(string path, HeldPicture picture)
    {
        using var texture = new Texture2D(_shell.GraphicsDevice, picture.Width, picture.Height);
        texture.SetData(picture.Pixels);
        using var stream = _fileSystem.File.Create(path);
        texture.SaveAsPng(stream, picture.Width, picture.Height);
    }

    public RunIdentity Identity => new(_run.MapName, _run.MapHash, _run.Seed, _run.ScreenSize.Width, _run.ScreenSize.Height, _internalHeight, _density,
        BuildStamp.Of(typeof(GameShell).Assembly).Commit, _run.Balance.Hash, _run.Balance.Difficulty, _run.HeroAtStart);

    public Balance Balance => _run.Balance;

    public string RanOn => _run.RanOn;

    public void Dispose() => _shell.Dispose();
}
