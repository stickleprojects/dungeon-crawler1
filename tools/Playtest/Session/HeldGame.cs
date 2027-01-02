using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using Game.Client;
using Game.Client.Audio;
using Game.Client.Menu;
using Game.Client.Saves;
using Game.Core;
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
public sealed class HeldGame : IPlayableGame, IDisposable
{
    readonly HeldRun _run;
    readonly GameShell _shell;
    readonly IFileSystem _fileSystem;
    readonly float _density;
    readonly int _internalHeight;

    public HeldGame(GameRequest request, IFileSystem fileSystem, ILevelFiles? levelFiles = null, string? tuneSet = null)
        : this(new GameOptions { Run = new RunOptions { MapFile = request.Map, Seed = request.Seed, Difficulty = request.Difficulty, HeroStartStateJson = request.HeroStartState, TuneSet = tuneSet } },
            new HeldRun(), fileSystem, levelFiles, devices: null, newGameSeed: null)
    {
    }

    /// <summary>A player's game from its start screen, with no sound and with its save slots in <paramref name="saveFolder"/>, so that the owner's saves are never touched.</summary>
    /// <param name="seed">The seed a new game gets.</param>
    public static HeldGame CreateFromStartScreen(ulong seed, string saveFolder, IFileSystem fileSystem, ILevelFiles? levelFiles = null)
    {
        fileSystem.Directory.CreateDirectory(saveFolder);
        var devices = new PlayerDevices(() => new SilentSoundOutput(), new MemoryAudioSettingsStore(),
            new FileSaveSlotTextStore(fileSystem, name => fileSystem.Path.Combine(saveFolder, name)));
        return new HeldGame(new GameOptions(), new HeldRun(isPlayed: true), fileSystem, levelFiles, devices, () => seed);
    }

    HeldGame(GameOptions options, HeldRun run, IFileSystem fileSystem, ILevelFiles? levelFiles, PlayerDevices? devices, Func<ulong>? newGameSeed)
    {
        _run = run;
        _fileSystem = fileSystem;
        _density = options.Render.Density;
        _internalHeight = options.Render.InternalHeightPx;
        // The reference picture size (1024 x 704) for runs compared with earlier ones; a player's game gets the window of live play, which
        // has the phone's shape and shows as much of the room.
        var display = DisplaySettingsFactory.Create(_internalHeight, isScreenshot: !run.IsPlayed, windowOverride: null);
        var camera = CameraSettingsFactory.FromOptions(options.Render, options.Run, isScreenshot: false);
        _shell = new GameShell(display, camera, _run, options, new SafeArea(), fileSystem, levelFiles, devices, newGameSeed: newGameSeed);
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

    public IReadOnlyList<StartButton> VisibleStartButtons => _run.VisibleStartButtons;

    public int LevelsStarted => _run.LevelsStarted;

    public IReadOnlyList<PointerOutcome> PointerOutcomes => _run.PointerOutcomes;

    public World World => _run.World;

    public IReadOnlyList<WorldEvent> LastTickEvents => _run.LastTickEvents;

    public string MapName => _run.MapName;

    public string HeroAtStart => _run.HeroAtStart;

    public (int Width, int Height) ScreenSize => _run.ScreenSize;

    public float Density => _density;

    public (int X, int Y) FloorPointScreenPixel(Vec3 point) => _run.FloorPointScreenPixel(point);

    public Vec3? FloorPointAtPixel(int x, int y) => _run.FloorPointAtPixel(x, y);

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
