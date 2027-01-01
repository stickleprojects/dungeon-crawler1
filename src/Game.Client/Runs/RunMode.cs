using System;
using Microsoft.Xna.Framework;
using Game.Client.Menu;
using Game.Core;

namespace Game.Client.Runs;

/// <summary>
/// One kind of run (live, screenshot, jitter trace, tune), chosen once before the game is created by <see cref="RunModeFactory"/>.
/// It says how the game is set up, how the world advances and what happens once a frame is on screen. A mode serves one game.
/// </summary>
public abstract class RunMode
{
    // Clamp of the measured frame time: a stall must not teleport the camera.
    const float MinFrameSeconds = 1f / 240f;
    const float MaxFrameSeconds = 0.1f;

    /// <summary>The fixed command list drives the world, on the screenshot map; otherwise a pointer does, on the listed levels.</summary>
    public abstract bool UsesFixedScene { get; }

    /// <summary>A person plays it, so it need not repeat an earlier run.</summary>
    public virtual bool IsPlayed => false;

    /// <summary>The run has no user in front of it: it steps once per frame, takes no touches, and logs its events and commands.</summary>
    public virtual bool Offscreen => false;

    /// <summary>Frame timings are recorded and printed.</summary>
    public virtual bool RecordsFrames => false;

    /// <summary>The version label is on screen: only where a person plays, so that it is in no saved picture.</summary>
    public virtual bool ShowsVersion => false;

    /// <summary>Called once, when everything a mode works on exists and before the first update.</summary>
    internal abstract void Start(RunParts parts);

    internal abstract void Update(GameTime gameTime, bool isActive);

    /// <summary>The start screen's one update of a frame: from the keyboard, touches and mouse, unless the mode's driver is the pointer.</summary>
    internal virtual void ApplyFrameInputToStartMenu(StartScreen startScreen, bool isActive) => startScreen.Update(isActive);

    /// <summary>A frame in which one level is replaced by another: no level takes this frame's input.</summary>
    internal virtual void DiscardInputOnLevelChange() { }

    /// <summary>Told each command the player's pointer produced and what the world answered; it must only read.</summary>
    internal virtual void ReceivePointerCommandResult(Command command, CommandResult result) { }

    /// <summary>The frame time the camera moves by.</summary>
    internal virtual float FrameSeconds(GameTime gameTime) => Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, MinFrameSeconds, MaxFrameSeconds);

    /// <summary>Called once per drawn frame, after the picture is on the back buffer.</summary>
    internal virtual void AfterPresent() { }

    /// <summary>Called once per drawn frame, after the list of things to draw is made and before it is drawn.</summary>
    internal virtual void SceneBuilt() { }
}
