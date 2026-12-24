using System;
using System.Collections.Generic;
using Game.Client.Cameras;
using Game.Client.Diagnostics;
using Game.Client.Input;
using Game.Client.Launch;
using Game.Client.Rendering;
using Game.Client.Runs;

namespace Game.Client.Commands;

/// <summary>Builds the <see cref="CommandSource"/> a run needs, with the pointer settings of the launch options.</summary>
internal static class CommandSourceFactory
{
    /// <param name="viewSize">The physical view, read on every call.</param>
    /// <param name="alpha">The interpolation alpha of the frame being stepped or drawn.</param>
    /// <param name="restart">The simulation's restart.</param>
    /// <param name="stress">The stress run, else null.</param>
    public static CommandSource Create(RunMode mode, WorldSession session, Camera camera, Hud hud, OverlayPainter overlays,
        Func<(int Width, int Height)> viewSize, Func<float> alpha, Action restart, StressRun? stress, GameOptions options, SafeArea safeArea)
    {
        if (mode.UsesFixedScene) return new FixedSceneCommands(session);
        IReadOnlyList<ScriptStep> script = options.Run.PlayScript != null ? PlayScriptParser.Parse(options.Run.PlayScript) : Array.Empty<ScriptStep>();
        var play = new PlayController(session, camera, viewSize, options.Render.Density, () => safeArea.Bottom, alpha, script, restart, Console.Out,
            logPointer: options.Diagnostics.LogCommands, logCommands: mode.Offscreen || options.Diagnostics.LogCommands);
        if (stress == null) return new PlayerCommands(play, session, hud, overlays);
        return new StressBotCommands(play, session, hud, overlays, new StressBot(stress.Room.Patrol));
    }
}
