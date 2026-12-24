using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using Game.Core;
using Microsoft.Xna.Framework;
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

/// <summary>
/// The game once content can be loaded: the classes that own the state (world session, command source, draw list, painters,
/// frame recorder), made together so that none is ever missing, and one update and one drawn frame of them.
/// </summary>
internal sealed class RunningGame : IDisposable
{
    readonly GraphicsDevice _graphicsDevice;
    readonly DisplaySettings _displaySettings;
    readonly RunMode _mode;
    readonly Sheets _sheets;
    readonly Camera _camera;
    readonly TimeProvider _time = TimeProvider.System;
    readonly StepCadence _cadence;
    // Made once: a method group passed each frame would allocate a delegate each time.
    readonly Func<Entity, Vec3> _renderPos;
    readonly Func<double> _takeStepMs;
    readonly FrameRecorder _recorder;
    readonly DrawProfile _profile;
    readonly FramePainter _painter;
    readonly UiAtlas _atlas;
    readonly OverlayPainter _overlays;
    readonly DrawListBuilder<Sheet> _drawList;
    readonly CommandSource _commands;
    readonly WorldSession _session;
    Anim _anim;
    readonly Level _level;
    readonly StressWorld? _stress; // stress runs only

    /// <param name="smooth">Live play and the jitter trace: interpolated entity positions, a following camera and the torch flicker applied after the brightness quantisation.</param>
    /// <param name="finish">Ends the run.</param>
    public RunningGame(GraphicsDevice graphicsDevice, ContentManager content, DisplaySettings displaySettings, Camera camera, bool smooth, RunMode mode,
        Level level, StressWorld? stress, IFileSystem fileSystem, Action finish)
    {
        _graphicsDevice = graphicsDevice;
        _displaySettings = displaySettings;
        _camera = camera;
        _mode = mode;
        _level = level;
        _stress = stress;
        _cadence = new StepCadence(_time);
        _profile = new DrawProfile(_time);
        _renderPos = RenderPos;
        _takeStepMs = _cadence.TakeStepMs;
        var spriteBatch = new SpriteBatch(graphicsDevice);
        _sheets = new Sheets(content);
        // Before the painter is made: its glow sizes follow the pixels per unit.
        _camera.Ppu = _sheets.Ppu;
        _session = new WorldSession(NewWorld, smooth, HandleWorldEvent, mode.Offscreen ? Console.Out : null);
        _recorder = new FrameRecorder(_time, Console.Out, _camera, _session, enabled: mode.RecordsFrames, logFrames: Options.LogCommands, showFps: Options.ShowFps,
            logCamera: Options.CamLog, MeasuredRun(), level.TorchCentres, _profile.Allocations);
        _anim = new Anim(_sheets);
        // A stress run plays in its own room, where this level's torches mean nothing.
        IReadOnlyList<Torch> litTorches = Options.StressMode ? [] : level.Torches;
        _drawList = new DrawListBuilder<Sheet>(new SheetSprites(_sheets, () => _anim), Anim.DirIndex, _camera, _session, litTorches, Options.TorchDirOffset);

        // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
        var tune = new Tune();
        _painter = new FramePainter(graphicsDevice, content, spriteBatch, _camera, _session, tune, litTorches, fileSystem, displaySettings.InternalHeightPx, smooth,
            Options.Stress, Options.StressLoad, Options.LoadAdditive, Options.NoFlicker, _profile.Parts);
        _atlas = new UiAtlas(graphicsDevice);
        _overlays = new OverlayPainter(spriteBatch, _atlas, _camera, _session, () => Options.SafeTop, Options.Density);
        if (!mode.Offscreen) TouchPanel.EnableMouseTouchPoint = true;
        _commands = CommandSourceFactory.Create(mode, _session, _camera, new Hud(spriteBatch, _atlas), _overlays, ViewSize, () => _cadence.Alpha, Restart, stress);
        tune.Set(TuneStartSettings.Load(fileSystem, Options.TuneSet, Options.TuneValues, tune.Names));
        mode.Start(new RunParts(graphicsDevice, _painter, _overlays, _session, _camera, _cadence, tune, fileSystem, _time, level, displaySettings.InternalHeightPx,
            _commands, StepWorld, SetTick, Restart, finish));
    }

    /// <summary>True once <see cref="Dispose"/> has released the atlas the HUD and overlays draw from.</summary>
    public bool IsAtlasReleased => _atlas.IsDisposed;

    /// <summary>The run STRESS_SUMMARY is printed for: a stress run, or a normal run with logging on; null for any other run.</summary>
    MeasuredRunRecorder? MeasuredRun()
    {
        if (_stress == null && !Options.LogCommands) return null;
        var build = BuildStamp.Of(typeof(RunningGame).Assembly);
        var info = _stress == null
            ? MeasuredRunInfo.ForNormalRun(_level, Options.StressWarmup, Options.StressSeconds, _displaySettings.InternalHeightPx, build)
            : new MeasuredRunInfo(Options.Stress!.Value, Options.StressWarmup, Options.StressSeconds, Options.StressLoad, _displaySettings.InternalHeightPx,
                _stress.Level.Keys(), build, IsStress: true);
        return new MeasuredRunRecorder(_time, Console.Out, _session, info, _profile, ViewSize);
    }

    // ---------------- simulation ----------------

    void Restart()
    {
        _session.Restart();
        _anim = new Anim(_sheets);
        _cadence.ResetAccumulator();
        _commands.Restart();
    }

    (int Width, int Height) ViewSize()
    {
        if (_mode.Offscreen) return (_painter.InternalWidth * _painter.Scale, _displaySettings.InternalHeightPx * _painter.Scale);
        var presentation = _graphicsDevice.PresentationParameters;
        return (presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    /// <summary>Tune mode: a new world stepped to the tick. The anim is replaced first, so the rebuild's events feed the new one.</summary>
    void SetTick(int tick)
    {
        _anim = new Anim(_sheets);
        _session.Rebuild(tick, SubmitCommands);
    }

    void StepWorld()
    {
        _session.Step(SubmitCommands);
    }

    // Not _commands.Submit itself: the source is made after the session, and a restart can happen inside it.
    void SubmitCommands() => _commands.Submit();

    void HandleWorldEvent(WorldEvent worldEvent)
    {
        _anim.OnEvent(worldEvent);
        _commands.OnWorldEvent(worldEvent);
    }

    public void Update(GameTime gameTime, bool isActive) => _mode.Update(gameTime, isActive);

    // ---------------- projection ----------------

    /// <summary>Where an entity is drawn: between its previous and current tick position in the smooth modes, else its tick position.</summary>
    Vec3 RenderPos(Entity entity)
    {
        return _session.RenderPos(entity, _cadence.Alpha);
    }

    public void Draw(GameTime gameTime)
    {
        _profile.StartFrame();
        _painter.EnsureTargetsFit();
        _cadence.FrameDrawn();
        long drawStart = _time.GetTimestamp();
        float frameSeconds = _mode.FrameSeconds(gameTime);
        float fractionalTick = _session.World.TickCount + _cadence.Alpha;
        _camera.Follow(_session.World.Hero, _session.World.Entities, _renderPos, frameSeconds);
        _recorder.RecordFrame(drawStart, _cadence.Alpha, _painter.Scale, _painter.ShadowCasterCount, _takeStepMs);
        BuildSceneTimed(fractionalTick);
        DrawLitScene(fractionalTick);
        PresentToBackBuffer();
        _recorder.DrawFinished(ElapsedMs(drawStart, _time.GetTimestamp()));
        _profile.EndFrame(DrawCounts.Of(_graphicsDevice.Metrics));
        _mode.AfterPresent();
    }

    /// <summary>Milliseconds between two timestamps of the clock.</summary>
    double ElapsedMs(long startTimestamp, long endTimestamp) => Timing.ElapsedMs(startTimestamp, endTimestamp, _time.TimestampFrequency);

    void BuildSceneTimed(float fractionalTick)
    {
        long sceneStart = _time.GetTimestamp();
        _drawList.Build(fractionalTick, _cadence.Alpha);
        _recorder.SceneBuilt(ElapsedMs(sceneStart, _time.GetTimestamp()));
        _commands.SceneBuilt();
    }

    /// <summary>The lit scene in the low-res targets, then the aim overlay on top of it.</summary>
    void DrawLitScene(float fractionalTick)
    {
        _painter.DrawScene(_drawList, fractionalTick, _cadence.Alpha);
        _commands.DrawAim(fractionalTick);
    }

    void PresentToBackBuffer()
    {
        _profile.Parts.Mark();
        _painter.PresentToBackBuffer();
        _profile.Parts.Lap(DrawPart.Present);
        var presentation = _graphicsDevice.PresentationParameters;
        _commands.DrawHud(presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (Options.ShowFps && _recorder.FpsText.Length > 0) _overlays.DrawFps(_recorder.FpsText, presentation.BackBufferWidth);
        _profile.Parts.Lap(DrawPart.Hud);
    }

    World NewWorld() => _stress == null ? new World(_level.Setup(Rooms.Seed)) : _stress.Create(Options.Stress!.Value);

    /// <summary>Releases the atlas. The other graphics resources go with the graphics device.</summary>
    public void Dispose() => _atlas.Dispose();
}
