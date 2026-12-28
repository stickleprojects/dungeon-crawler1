using System.IO.Abstractions;
using Game.Client.Cameras;
using Game.Client.Maps;
using Game.Client.Rendering.Scene;
using Game.Client.Runs;
using static Game.Client.Rendering.Scene.SceneMetrics;

namespace Game.Client.Diagnostics.Jitter;

/// <summary>
/// Trial aid: records the jitter trace. Per display frame it writes the camera origin, the hero's screen position, the measured scroll of
/// the far wall (best whole-pixel shift of the top rows of the colour target against the previous frame) and the torch-pool pixels.
/// The measurements and the CSV are <see cref="JitterAnalysis"/>; this class reads the frame they are taken from.
/// </summary>
internal sealed class JitterTraceRecorder(IFileSystem fileSystem, string path, SceneTargets targets, WorldSession session, Camera camera, StepCadence cadence, Torch torch, int internalHeightPx)
{
    // The trace torch point: the torch's tile, 1 unit further in z than its centre (it ignores facing; ROADMAP).
    const float TorchDepthOffsetUnits = 1f;

    JitterAnalysis? _analysis; // made on the first trace frame, after that frame is drawn, as the trace file always was

    /// <summary>Call once per drawn frame. True when this frame was past the last recorded tick and the trace file is closed.</summary>
    public bool RecordFrame()
    {
        _analysis ??= new JitterAnalysis(fileSystem.File.CreateText(path), targets.InternalWidth, internalHeightPx);
        int tick = session.World.TickCount;
        var (scrollDx, scrollDy) = _analysis.MeasureWallScroll(targets.ReadColourStrip(JitterAnalysis.StripRows));
        int torchEdgesMoved = CountTorchEdgesMoved(_analysis);
        var heroPos = session.RenderPos(session.World.Hero, cadence.Alpha);
        var heroScreen = camera.Proj(heroPos.X, 0, heroPos.Z);
        var heroFeet = camera.ProjI(heroPos.X, 0, heroPos.Z);
        var lag = camera.Lag(heroPos.X, heroPos.Z);
        _analysis.WriteRow(new JitterRow(cadence.TraceFrame, tick, cadence.Alpha, camera.Ox, camera.Oy, heroScreen.X, heroScreen.Y, scrollDx, scrollDy, torchEdgesMoved,
            camera.PhysX(camera.Ox), camera.PhysY(camera.Oy), camera.PhysX(heroFeet.X), camera.PhysY(heroFeet.Y), lag.X, lag.Y));
        if (!JitterAnalysis.IsPastLastRow(tick)) return false;
        _analysis.Finish();
        return true;
    }

    /// <summary>Torch-pool pixels: a window on the lit target around the torch flame, compared with the previous frame.</summary>
    int CountTorchEdgesMoved(JitterAnalysis analysis)
    {
        var flame = camera.ProjI(torch.TileX + TileCentreUnits, Torch.FlameHeightUnits, torch.TileZ + TorchDepthOffsetUnits);
        var window = analysis.TorchWindow(flame.X, flame.Y);
        return analysis.CountTorchEdgesMoved(targets.ReadLitWindow(window), window);
    }
}
