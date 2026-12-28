using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using Game.Core;
using Game.Core.Balancing;
using Game.Client.Audio;
using Game.Client.Menu;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;
using Game.Client.Cameras;
using Game.Client.Commands;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Tuning;

namespace Game.Client;

/// <summary>Wires up a <see cref="RunningGame"/>: makes the classes a run needs, in the order they depend on each other, and starts the run mode on them.</summary>
internal static class RunningGameBuilder
{
    /// <summary>Starts the line that says which seed and difficulty a run with a window is played with.</summary>
    public const string RunStartTag = "RUN_START";

    /// <param name="smooth">Live play and the jitter trace: interpolated entity positions, a following camera and the torch flicker applied after the brightness quantisation.</param>
    /// <param name="balance">The numbers every world of the run is played with.</param>
    /// <param name="seed">The seed of every world of the run.</param>
    /// <param name="stress">The stress run, else null.</param>
    /// <param name="options">The launch options; each class made here is given only its own part.</param>
    /// <param name="safeArea">Read by the HUD, the overlays and the pointer at each use.</param>
    /// <param name="finish">Ends the run.</param>
    /// <param name="devices">The speakers and saved choices; used only for a game somebody plays.</param>
    /// <param name="stageDone">Told as the sprites and then the shaders have loaded.</param>
    public static RunningGame BuildAndStart(GraphicsDevice graphicsDevice, ContentManager content, DisplaySettings displaySettings, Camera camera, bool smooth, RunMode mode,
        Level level, Balance balance, ulong seed, StressRun? stress, GameOptions options, SafeArea safeArea, IFileSystem fileSystem, Action finish, Action<LoadStage> stageDone, PlayerDevices? devices = null)
    {
        var time = TimeProvider.System;
        var cadence = new StepCadence(time);
        var profile = new DrawProfile(time);
        var spriteBatch = new SpriteBatch(graphicsDevice);
        // A stress run plays in its own room with its own monsters.
        var looks = stress != null ? stress.Room.Looks : level.Looks;
        var sheets = new Sheets(content, looks);
        stageDone(LoadStage.Sprites);
        // Before the targets and the glows are made: the camera is configured and the glow sizes follow the pixels per unit.
        camera.Ppu = sheets.Ppu;
        var anim = new Anim(sheets, balance);
        // Somebody listens to and changes settings in a live game that no script or bot drives, and in no other run.
        var heard = mode.IsPlayed && stress == null && options.Run.PlayScript == null ? devices : null;
        var audio = new AudioControls(heard?.Settings ?? new MemoryAudioSettingsStore());
        var sounds = new GameSounds(heard?.OpenSound() ?? new SilentSoundOutput(), audio, new Random());
        var simulation = new Simulation(() => NewWorld(level, balance, seed, stress), smooth, anim, cadence, mode.Offscreen ? Console.Out : null, sounds.OnWorldEvent);
        var session = simulation.Session;
        // A run with a person in front of it says what a replay of it needs: --seed and --difficulty.
        if (!mode.Offscreen) Console.WriteLine($"{RunStartTag} map={(stress == null ? level.FileName : stress.Room.Level.FileName)} {StressInfo.RunKeys(session.World)}");
        // This level's torches mean nothing in the stress room.
        IReadOnlyList<Torch> litTorches = stress != null ? [] : level.Torches;
        var drawList = new DrawListBuilder<Sheet>(new SheetSprites(sheets, anim), Anim.DirIndex, camera, session, litTorches, options.Render.TorchDirOffset, looks, (stress?.Room.Level ?? level).Terrain);

        // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
        var tune = new Tune(options.Run.TuneFactory);
        var targets = new SceneTargets(graphicsDevice, spriteBatch, camera, fileSystem, displaySettings.InternalHeightPx, smooth);
        var sprites = new SpritePasses(graphicsDevice, spriteBatch, content.Load<Effect>("Sprite"));
        var lights = new SceneLights(session, camera, tune, litTorches, smooth, stress?.Spec, options.Render.NoFlicker);
        var lightPass = new LightPass(graphicsDevice, content.Load<Effect>("Lit"), camera, session, tune, looks, stress?.Spec, options.Stress.Load, options.Stress.LoadAdditive);
        var glows = new GlowEffects(graphicsDevice, spriteBatch, camera, session, tune, litTorches);
        var painter = new FramePainter(graphicsDevice, targets, sprites, lights, lightPass, glows, profile.Parts);
        stageDone(LoadStage.Shaders);

        (int Width, int Height) ViewSize()
        {
            if (mode.Offscreen) return (targets.InternalWidth * targets.Scale, displaySettings.InternalHeightPx * targets.Scale);
            var presentation = graphicsDevice.PresentationParameters;
            return (presentation.BackBufferWidth, presentation.BackBufferHeight);
        }

        var measuredRun = MeasuredRunFactory.FromOptions(options.Stress, options.Diagnostics, time, Console.Out, level, stress, displaySettings.InternalHeightPx, session, profile, ViewSize);
        var recorder = new FrameRecorder(time, Console.Out, camera, session, enabled: mode.RecordsFrames, logFrames: options.Diagnostics.LogCommands, showFps: options.Diagnostics.ShowFps,
            logCamera: options.Diagnostics.CamLog, measuredRun, level.TorchCentres, profile.Allocations);
        var atlas = new UiAtlas(graphicsDevice);
        var overlays = new OverlayPainter(spriteBatch, atlas, camera, session, () => safeArea.Top, options.Render.Density);
        // Not in a measured run (stress, or a normal run with logging on): the label would add to its draw counts.
        VersionBadge? versionBadge = mode.ShowsVersion && measuredRun == null
            ? new VersionBadge(spriteBatch, atlas, BuildStamp.Of(typeof(RunningGameBuilder).Assembly).DisplayLabel, options.Render.Density, safeArea)
            : null;
        if (!mode.Offscreen) TouchPanel.EnableMouseTouchPoint = true;
        // The options screen follows the version label's rule: where a person plays, so that it is in no saved or measured picture.
        OptionsMenu? menu = mode.ShowsVersion && measuredRun == null ? new OptionsMenu(audio, ViewSize, options.Render.Density, safeArea) : null;
        var hud = new Hud(spriteBatch, atlas, options.Render.Density, safeArea, showsOptionsButton: menu != null);
        var commands = CommandSourceFactory.Create(mode, session, camera, hud, overlays, ViewSize, () => cadence.Alpha, drawList.SeeThrough.Contains, simulation.Restart, stress, options.Run, options.Diagnostics, options.Render.Density, safeArea,
            menu, menu == null ? null : new OptionsPainter(spriteBatch, atlas, menu));
        simulation.SetCommandSource(commands);
        tune.Set(TuneStartSettings.Load(fileSystem, options.Run.TuneSet, options.Run.TuneValues, tune.Names));
        var game = new RunningGame(graphicsDevice, mode, session, camera, cadence, time, profile, recorder, drawList, targets, painter, overlays, atlas, commands, versionBadge);
        mode.Start(new RunParts(graphicsDevice, targets, overlays, session, camera, cadence, tune, fileSystem, time, level, displaySettings.InternalHeightPx,
            commands, simulation.Step, simulation.RebuildTo, simulation.Restart, finish, drawList, sheets));
        return game;
    }

    static World NewWorld(Level level, Balance balance, ulong seed, StressRun? stress) =>
        stress == null ? new World(level.Setup(seed, balance)) : stress.NewWorld(balance, seed);
}
