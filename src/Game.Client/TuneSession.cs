using System;
using System.IO.Abstractions;
using Microsoft.Xna.Framework.Input;

namespace Game.Client;

/// <summary>
/// The MonoGame side of tune mode: reads the keyboard for <see cref="TuneController"/>, rebuilds the world at the ticks it asks for,
/// saves its shots and draws its overlay.
/// </summary>
internal sealed class TuneSession
{
    // The overlay shot sits beside the tune auto shot.
    const string OverlayShotSuffix = "-overlay";

    readonly TuneController _controller;
    readonly StepCadence _cadence;
    readonly FramePainter _painter;
    readonly OverlayPainter _overlays;
    readonly string? _autoShotPath;
    readonly Action<int> _setTick;
    KeyboardState _keyboard;
    KeyboardState _keyboardPrev;

    /// <param name="startTick">The tick to open on; above 0 the world is rebuilt at once.</param>
    /// <param name="autoShotPath">Save the picture and the overlay here and end the run, or null.</param>
    /// <param name="setTick">Builds a new world and steps it to the tick.</param>
    public TuneSession(Tune tune, int startTick, string? autoShotPath, IFileSystem fileSystem, TimeProvider time, StepCadence cadence, FramePainter painter, OverlayPainter overlays, Action<int> setTick)
    {
        _controller = new TuneController(tune.All, tune.Line, startTick, fileSystem, time, Console.Out);
        _cadence = cadence;
        _painter = painter;
        _overlays = overlays;
        _autoShotPath = autoShotPath;
        _setTick = setTick;
        if (startTick > 0) setTick(startTick);
    }

    /// <summary>Call once per update. True when the user asked to leave.</summary>
    public bool Update(bool isActive, double elapsedSeconds)
    {
        _cadence.Tune();
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        if (!isActive) return false;
        var update = _controller.Update(ReadKeys(), elapsedSeconds);
        if (update.Exit) return true;
        foreach (int tick in update.RebuildTicks) _setTick(tick);
        return false;
    }

    /// <summary>
    /// Call once per drawn frame: takes a shot on request (S key) or automatically on frame 3 (--tune-shot), then draws the overlay.
    /// True when the automatic shot was saved, which ends the run.
    /// </summary>
    public bool DrawFrame()
    {
        bool autoShotFrame = _controller.FrameDrawn();
        bool autoShot = _autoShotPath != null && autoShotFrame;
        if (_controller.TakeShotRequest() || autoShot) SaveShot(autoShot);
        _overlays.DrawTune(_controller.OverlayText());
        return autoShot;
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
        using var shotTarget = _painter.BeginShot();
        shotTarget.Present();
        string path = autoShot ? _autoShotPath! : _controller.NextShotPath();
        shotTarget.Save(path);
        ShotFiles.Report(path);
        if (autoShot) SaveOverlayShot(shotTarget, path);
    }

    /// <summary>Trial aid: the tune overlay as drawn, saved beside the auto shot.</summary>
    void SaveOverlayShot(FramePainter.ShotTarget shotTarget, string shotPath)
    {
        shotTarget.Activate();
        _overlays.DrawTune(_controller.OverlayText());
        string overlayPath = shotPath.Replace(ShotFiles.PngExtension, OverlayShotSuffix + ShotFiles.PngExtension);
        shotTarget.Save(overlayPath);
        ShotFiles.Report(overlayPath);
    }
}
