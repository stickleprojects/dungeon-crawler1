using Microsoft.Xna.Framework;
using Game.Client.Diagnostics.Jitter;

using Game.Client.Launch;

namespace Game.Client.Runs;

/// <summary>The jitter trace: two display frames per tick, like a 60 Hz window on a 30 Hz Core, one CSV row for each.</summary>
/// <param name="path">The CSV to write.</param>
/// <param name="scripted">A play script drives the pointer, in place of the fixed command list.</param>
public sealed class TraceRun(string path, bool scripted) : RunMode
{
    const float DisplayFrameSeconds = 1f / 60f;

    RunParts _parts = null!; // set by Start
    JitterTraceRecorder _recorder = null!;

    public override bool UsesFixedScene => !scripted;

    public override bool Offscreen => true;

    internal override void Start(RunParts parts)
    {
        _parts = parts;
        // The trace measures the first torch's pool, so it needs one. Checked before the trace file is created.
        if (parts.Level.Torches.Count == 0) throw new InputFormatException(RunOptions.JitterTraceOption, $"map '{parts.Level.FileName}' has no torch for the trace to measure");
        _recorder = new JitterTraceRecorder(parts.FileSystem, path, parts.Targets, parts.Session, parts.Camera, parts.Cadence, parts.Level.Torches[0], parts.InternalHeightPx);
    }

    internal override void Update(GameTime gameTime, bool isActive) => _parts.Cadence.Trace(_parts.StepWorld);

    internal override float FrameSeconds(GameTime gameTime) => DisplayFrameSeconds;

    internal override void AfterPresent()
    {
        if (_recorder.RecordFrame()) _parts.Finish();
        _parts.GraphicsDevice.SetRenderTarget(null);
    }
}
