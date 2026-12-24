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

    public override bool UsesFixedScene => false;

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
        // R restarts the demo from tick 0: a fresh World from the same setup.
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        if (_keyboard.IsKeyDown(Keys.R) && _keyboardPrev.IsKeyUp(Keys.R)) _parts.Restart();
        _parts.Commands.PollPointer();
        _parts.Cadence.Live(gameTime.ElapsedGameTime.TotalSeconds, _parts.StepWorld);
    }

    void LogActiveOncePerInterval(bool isActive)
    {
        bool isDue = _logFrames % LogFrameInterval == 0;
        _logFrames++;
        if (isDue) Console.WriteLine($"ACTIVE {isActive} touches {TouchPanel.GetState().Count} mouse {Mouse.GetState().LeftButton}");
    }
}
