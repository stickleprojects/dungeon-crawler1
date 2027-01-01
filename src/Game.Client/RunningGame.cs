using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Cameras;
using Game.Client.Commands;
using Game.Client.Diagnostics;
using Game.Client.Input;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Overlay;
using Game.Client.Rendering.Scene;
using Game.Client.Rendering.Sprites;
using Game.Client.Runs;
using Game.Client.Diagnostics.Frames;

namespace Game.Client;

/// <summary>One update and one drawn frame of the built game (see <see cref="RunningGameBuilder"/>). It holds no game rules.</summary>
internal sealed class RunningGame : IDisposable
{
    readonly GraphicsDevice _graphicsDevice;
    readonly RunMode _mode;
    readonly WorldSession _session;
    readonly Camera _camera;
    readonly StepCadence _cadence;
    readonly TimeProvider _time;
    readonly DrawProfile _profile;
    readonly FrameRecorder _recorder;
    readonly DrawListBuilder<Sheet> _drawList;
    readonly SceneTargets _targets;
    readonly FramePainter _painter;
    readonly OverlayPainter _overlays;
    readonly UiAtlas _atlas;
    readonly IReadOnlyList<IDisposable> _levelGraphics;
    readonly CommandSource _commands;
    readonly VersionBadge? _versionBadge; // only where a person plays
    readonly Action _restartLevel;
    // Made once: a method group passed each frame would allocate a delegate each time.
    readonly Func<Entity, Vec3> _renderPos;
    readonly Func<double> _takeStepMs;

    public RunningGame(GraphicsDevice graphicsDevice, RunMode mode, WorldSession session, Camera camera, StepCadence cadence, TimeProvider time, DrawProfile profile,
        FrameRecorder recorder, DrawListBuilder<Sheet> drawList, SceneTargets targets, FramePainter painter, OverlayPainter overlays, UiAtlas atlas, CommandSource commands, VersionBadge? versionBadge,
        Action restartLevel, IReadOnlyList<IDisposable> levelGraphics)
    {
        _graphicsDevice = graphicsDevice;
        _mode = mode;
        _session = session;
        _camera = camera;
        _cadence = cadence;
        _time = time;
        _profile = profile;
        _recorder = recorder;
        _drawList = drawList;
        _targets = targets;
        _painter = painter;
        _overlays = overlays;
        _atlas = atlas;
        _commands = commands;
        _versionBadge = versionBadge;
        _restartLevel = restartLevel;
        _levelGraphics = levelGraphics;
        _renderPos = RenderPos;
        _takeStepMs = cadence.TakeStepMs;
    }

    /// <summary>True once <see cref="Dispose"/> has released the atlas the HUD and overlays draw from.</summary>
    public bool IsAtlasReleased => _atlas.IsDisposed;

    /// <summary>The lights the last frame sent to the light shader.</summary>
    public LightBuffer Lights => _painter.Lights;

    public bool ShowsVersion => _versionBadge != null;

    /// <summary>The world being played; another one after a restart in place.</summary>
    public World World => _session.World;

    /// <summary>One pointer event in physical pixels, handled as a finger's is.</summary>
    public void ForwardPointerEvent(PointerPhase phase, int x, int y) => _commands.Press(phase, x, y);

    /// <summary>Starts the level over, as R and the tap after dying do.</summary>
    public void RestartLevel() => _restartLevel();

    public void Update(GameTime gameTime, bool isActive) => _mode.Update(gameTime, isActive);

    /// <summary>Where an entity is drawn: between its previous and current tick position in the smooth modes, else its tick position.</summary>
    Vec3 RenderPos(Entity entity)
    {
        return _session.RenderPos(entity, _cadence.Alpha);
    }

    public void Draw(GameTime gameTime)
    {
        _profile.StartFrame();
        _targets.EnsureTargetsFit();
        _cadence.FrameDrawn();
        long drawStart = _time.GetTimestamp();
        float frameSeconds = _mode.FrameSeconds(gameTime);
        float fractionalTick = _session.World.TickCount + _cadence.Alpha;
        _camera.Follow(_session.World.Hero, _session.World.Entities, _renderPos, frameSeconds);
        _recorder.RecordFrame(drawStart, _cadence.Alpha, _targets.Scale, _painter.ShadowCasterCount, _takeStepMs);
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
        _mode.SceneBuilt();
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
        _targets.PresentToBackBuffer();
        _profile.Parts.Lap(DrawPart.Present);
        var presentation = _graphicsDevice.PresentationParameters;
        _commands.DrawHud(presentation.BackBufferWidth, presentation.BackBufferHeight);
        _versionBadge?.Draw(presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (_recorder.OverlayText.Length > 0) _overlays.DrawFps(_recorder.OverlayText, presentation.BackBufferWidth);
        _profile.Parts.Lap(DrawPart.Hud);
    }

    /// <summary>Releases what was made on the graphics device for this level. What the content manager loaded is its own to unload.</summary>
    public void Dispose()
    {
        _atlas.Dispose();
        foreach (var graphics in _levelGraphics) graphics.Dispose();
    }
}
