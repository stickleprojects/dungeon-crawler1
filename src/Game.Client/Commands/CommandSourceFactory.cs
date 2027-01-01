using System;
using System.Collections.Generic;
using Game.Client.Cameras;
using Game.Client.Diagnostics.Stress;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Menu;
using Game.Client.Rendering.Overlay;
using Game.Client.Runs;

namespace Game.Client.Commands;

/// <summary>Builds the <see cref="CommandSource"/> a run needs, with the pointer settings of the launch options.</summary>
internal static class CommandSourceFactory
{
    /// <param name="viewSize">The physical view, read on every call.</param>
    /// <param name="alpha">The interpolation alpha of the frame being stepped or drawn.</param>
    /// <param name="isSeenThrough">True for a wall tile faded in the frame just built.</param>
    /// <param name="restart">What a tap after the game has ended does.</param>
    /// <param name="stress">The stress run, else null.</param>
    /// <param name="menu">The options screen and what draws it; both null where there is none.</param>
    public static CommandSource Create(RunMode mode, WorldSession session, Camera camera, Hud hud, OverlayPainter overlays,
        Func<(int Width, int Height)> viewSize, Func<float> alpha, Func<int, int, bool> isSeenThrough, Action restart, StressRun? stress, RunOptions run, DiagnosticsOptions diagnostics, float density, SafeArea safeArea,
        OptionsMenu? menu = null, OptionsPainter? options = null)
    {
        if (mode.UsesFixedScene) return new FixedSceneCommands(session);
        IReadOnlyList<ScriptStep> script = run.PlayScript != null ? PlayScriptParser.Parse(run.PlayScript) : Array.Empty<ScriptStep>();
        var play = new PlayController(session, camera, viewSize, density, () => safeArea.Bottom, alpha, isSeenThrough, script, restart, Console.Out,
            logPointer: diagnostics.LogCommands, logCommands: mode.Offscreen || diagnostics.LogCommands, menu, mode.ReceivePointerCommandResult);
        play.IgnoreHeldMouseButton(); // the click that left the level before must not move the hero in this one
        if (stress == null) return new PlayerCommands(play, session, hud, overlays, options);
        return new StressBotCommands(play, session, hud, overlays, new StressBot(stress.Room.Patrol));
    }
}
