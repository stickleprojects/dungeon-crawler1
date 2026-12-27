using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client.Runs;

/// <summary>Live play: the world follows real time and the pointer drives it.</summary>
/// <param name="logActive">Print an ACTIVE line about once a second.</param>
public sealed class LiveRun(bool logActive) : RunMode
{
    const int LogFrameInterval = 60; // frames between ACTIVE log lines: about one a second at 60 Hz

    RunParts _parts = null!; // set by Start
    int _logFrames;
    KeyboardState _keyboard;
    KeyboardState _keyboardPrev;
    bool _backWasDown;

    public override bool UsesFixedScene => false;

    public override bool IsPlayed => true;

    public override bool RecordsFrames => true;

    public override bool ShowsVersion => true;

    internal override void Start(RunParts parts) => _parts = parts;

    internal override void Update(GameTime gameTime, bool isActive)
    {
        // Pause the demo while the window is not in focus (it also stops burning CPU on a shared laptop).
        if (logActive) LogActiveOncePerInterval(isActive);
        if (!isActive)
        {
            _parts.Commands.CancelPointer();
            _parts.Cadence.HoldAlpha();
            return;
        }
        // R restarts the demo from tick 0: a fresh World from the same setup. T lights the torch or puts it away.
        // Escape opens and closes the options; M mutes. On a phone the Back button closes them.
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        bool back = GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed;
        if (WasPressed(Keys.Escape) || (back && !_backWasDown && _parts.Commands.Paused)) _parts.Commands.PressOptionsKey();
        _backWasDown = back;
        if (WasPressed(Keys.M)) _parts.Commands.PressMuteKey();
        if (!_parts.Commands.Paused)
        {
            if (WasPressed(Keys.R)) _parts.Restart();
            if (WasPressed(Keys.T)) _parts.Commands.PressTorchKey();
        }
        _parts.Commands.PollPointer();
        // Also when this frame's pointer has just opened the options.
        if (_parts.Commands.Paused)
        {
            _parts.Cadence.HoldAlpha();
            return;
        }
        _parts.Cadence.Live(gameTime.ElapsedGameTime.TotalSeconds, _parts.StepWorld);
    }

    bool WasPressed(Keys key) => _keyboard.IsKeyDown(key) && _keyboardPrev.IsKeyUp(key);

    void LogActiveOncePerInterval(bool isActive)
    {
        bool isDue = _logFrames % LogFrameInterval == 0;
        _logFrames++;
        if (isDue) Console.WriteLine($"ACTIVE {isActive} touches {TouchPanel.GetState().Count} mouse {Mouse.GetState().LeftButton}");
    }
}
