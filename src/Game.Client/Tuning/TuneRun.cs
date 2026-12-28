using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Game.Client.Rendering.Scene;
using Game.Client.Runs;

namespace Game.Client.Tuning;

/// <summary>
/// Tune mode: reads the keyboard for <see cref="TuneController"/>, rebuilds the world at the ticks it asks for,
/// saves its shots and draws its overlay.
/// </summary>
/// <param name="startTick">The tick to open on.</param>
/// <param name="autoShotPath">Save the picture and the overlay here and end the run, or null.</param>
public sealed class TuneRun(int startTick, string? autoShotPath) : RunMode
{
    // The overlay shot sits beside the tune auto shot.
    const string OverlayShotSuffix = "-overlay";

    RunParts _parts = null!; // set by Start
    TuneController _controller = null!;
    KeyboardState _keyboard;
    KeyboardState _keyboardPrev;

    public override bool UsesFixedScene => true;

    internal override void Start(RunParts parts)
    {
        _parts = parts;
        _controller = new TuneController(parts.Tune.All, parts.Tune.Line, startTick, parts.FileSystem, parts.Time, Console.Out);
        if (startTick > 0) parts.SetTick(startTick);
    }

    internal override void Update(GameTime gameTime, bool isActive)
    {
        _parts.Cadence.Tune();
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        if (!isActive) return;
        var update = _controller.Update(ReadKeys(), gameTime.ElapsedGameTime.TotalSeconds);
        if (update.Exit)
        {
            _parts.Finish();
            return;
        }
        foreach (int tick in update.RebuildTicks) _parts.SetTick(tick);
    }

    /// <summary>Takes a shot on request (S key) or automatically on frame 3 (--tune-shot), then draws the overlay. The automatic shot ends the run.</summary>
    internal override void AfterPresent()
    {
        bool autoShotFrame = _controller.FrameDrawn();
        bool autoShot = autoShotPath != null && autoShotFrame;
        if (_controller.TakeShotRequest() || autoShot) SaveShot(autoShot);
        _parts.Overlays.DrawTune(_controller.OverlayText());
        if (autoShot) _parts.Finish();
    }

    bool WasPressed(Keys key) => _keyboard.IsKeyDown(key) && _keyboardPrev.IsKeyUp(key);

    TuneKeys ReadKeys() => new(
        EscapePressed: WasPressed(Keys.Escape),
        UpPressed: WasPressed(Keys.Up),
        DownPressed: WasPressed(Keys.Down),
        LeftPressed: WasPressed(Keys.Left),
        RightPressed: WasPressed(Keys.Right),
        LeftHeld: _keyboard.IsKeyDown(Keys.Left),
        RightHeld: _keyboard.IsKeyDown(Keys.Right),
        ShiftHeld: _keyboard.IsKeyDown(Keys.LeftShift) || _keyboard.IsKeyDown(Keys.RightShift),
        CtrlHeld: _keyboard.IsKeyDown(Keys.LeftControl) || _keyboard.IsKeyDown(Keys.RightControl),
        ResetPressed: WasPressed(Keys.R),
        PrintPressed: WasPressed(Keys.P),
        ShotPressed: WasPressed(Keys.S),
        TorchesPressed: WasPressed(Keys.L),
        PresetTickPressed: WasPressed(Keys.F),
        StartTickPressed: WasPressed(Keys.T));

    void SaveShot(bool autoShot)
    {
        using var shotTarget = _parts.Targets.BeginShot();
        shotTarget.Present();
        string path = autoShot ? autoShotPath! : _controller.NextShotPath();
        shotTarget.Save(path);
        ShotFiles.Report(path);
        if (autoShot) SaveOverlayShot(shotTarget, path);
    }

    /// <summary>Trial aid: the tune overlay as drawn, saved beside the auto shot.</summary>
    void SaveOverlayShot(SceneTargets.ShotTarget shotTarget, string shotPath)
    {
        shotTarget.Activate();
        _parts.Overlays.DrawTune(_controller.OverlayText());
        string overlayPath = shotPath.Replace(ShotFiles.PngExtension, OverlayShotSuffix + ShotFiles.PngExtension);
        shotTarget.Save(overlayPath);
        ShotFiles.Report(overlayPath);
    }
}
