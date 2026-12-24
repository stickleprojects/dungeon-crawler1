using Microsoft.Xna.Framework;

namespace Game.Client;

/// <summary>Saves the frame at the requested ticks and ends after the last.</summary>
/// <param name="scripted">A play script drives the pointer, in place of the fixed command list.</param>
public sealed class ScreenshotRun(ScreenshotSettings settings, bool scripted) : RunMode
{
    RunParts _parts = null!; // set by Start
    ScreenshotCapture _capture = null!;

    public override bool UsesFixedScene => !scripted;

    public override bool Offscreen => true;

    internal override void Start(RunParts parts)
    {
        _parts = parts;
        _capture = new ScreenshotCapture(settings, parts.Painter, parts.Session, parts.DrawShotHud);
    }

    internal override void Update(GameTime gameTime, bool isActive) => _parts.Cadence.Screenshot(_parts.StepWorld);

    internal override void AfterPresent()
    {
        if (_capture.SaveIfDue()) _parts.Finish();
    }
}
