using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using Game.Core;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;
using Game.Client.Cameras;
using Game.Client.Commands;
using Game.Client.Diagnostics;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Tuning;

namespace Game.Client;

/// <summary>Wires up a <see cref="RunningGame"/>: makes the classes a run needs, in the order they depend on each other, and starts the run mode on them.</summary>
internal static class RunningGameBuilder
{
    /// <param name="smooth">Live play and the jitter trace: interpolated entity positions, a following camera and the torch flicker applied after the brightness quantisation.</param>
    /// <param name="stress">The stress room of a stress run, else null.</param>
    /// <param name="finish">Ends the run.</param>
    public static RunningGame BuildAndStart(GraphicsDevice graphicsDevice, ContentManager content, DisplaySettings displaySettings, Camera camera, bool smooth, RunMode mode,
        Level level, StressWorld? stress, IFileSystem fileSystem, Action finish)
    {
        var time = TimeProvider.System;
        var cadence = new StepCadence(time);
        var profile = new DrawProfile(time);
        var spriteBatch = new SpriteBatch(graphicsDevice);
        var sheets = new Sheets(content);
        // Before the painter is made: its glow sizes follow the pixels per unit.
        camera.Ppu = sheets.Ppu;
        var anim = new Anim(sheets);
        var simulation = new Simulation(() => NewWorld(level, stress), smooth, anim, cadence, mode.Offscreen ? Console.Out : null);
        var session = simulation.Session;
        // A stress run plays in its own room, where this level's torches mean nothing.
        IReadOnlyList<Torch> litTorches = Options.StressMode ? [] : level.Torches;
        var drawList = new DrawListBuilder<Sheet>(new SheetSprites(sheets, anim), Anim.DirIndex, camera, session, litTorches, Options.TorchDirOffset);

        // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
        var tune = new Tune();
        var painter = new FramePainter(graphicsDevice, content, spriteBatch, camera, session, tune, litTorches, fileSystem, displaySettings.InternalHeightPx, smooth,
            Options.Stress, Options.StressLoad, Options.LoadAdditive, Options.NoFlicker, profile.Parts);

        (int Width, int Height) ViewSize()
        {
            if (mode.Offscreen) return (painter.InternalWidth * painter.Scale, displaySettings.InternalHeightPx * painter.Scale);
            var presentation = graphicsDevice.PresentationParameters;
            return (presentation.BackBufferWidth, presentation.BackBufferHeight);
        }

        var recorder = new FrameRecorder(time, Console.Out, camera, session, enabled: mode.RecordsFrames, logFrames: Options.LogCommands, showFps: Options.ShowFps,
            logCamera: Options.CamLog, MeasuredRunFactory.FromOptions(time, Console.Out, level, stress, displaySettings.InternalHeightPx, session, profile, ViewSize), level.TorchCentres, profile.Allocations);
        var atlas = new UiAtlas(graphicsDevice);
        var overlays = new OverlayPainter(spriteBatch, atlas, camera, session, () => Options.SafeTop, Options.Density);
        if (!mode.Offscreen) TouchPanel.EnableMouseTouchPoint = true;
        var commands = CommandSourceFactory.Create(mode, session, camera, new Hud(spriteBatch, atlas), overlays, ViewSize, () => cadence.Alpha, simulation.Restart, stress);
        simulation.SetCommandSource(commands);
        tune.Set(TuneStartSettings.Load(fileSystem, Options.TuneSet, Options.TuneValues, tune.Names));
        var game = new RunningGame(graphicsDevice, mode, session, camera, cadence, time, profile, recorder, drawList, painter, overlays, atlas, commands);
        mode.Start(new RunParts(graphicsDevice, painter, overlays, session, camera, cadence, tune, fileSystem, time, level, displaySettings.InternalHeightPx,
            commands, simulation.Step, simulation.RebuildTo, simulation.Restart, finish));
        return game;
    }

    static World NewWorld(Level level, StressWorld? stress) => stress == null ? new World(level.Setup(Rooms.Seed)) : stress.Create(Options.Stress!.Value);
}
