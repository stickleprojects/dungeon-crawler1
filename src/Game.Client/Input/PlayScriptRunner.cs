using System;
using System.Collections.Generic;
using System.IO;
using Game.Client.Cameras;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Overlay;
using Game.Client.Rendering.Scene;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Client.Input;

/// <summary>
/// Runs the play script (a desktop test aid): on each tick it takes the steps due on the shot clock, finds where a finger would touch each
/// step's target on the screen, and puts the pointer there. It does not decide what a pointer event means.
/// </summary>
/// <remarks>
/// A press can restart the game in the middle of a tick. The last pointer position and a tap's pending release are kept across a restart;
/// nothing read from the world is kept.
/// </remarks>
public sealed class PlayScriptRunner
{
    const int NoTick = -1; // no release is pending

    readonly IReadOnlyList<ScriptStep> _script;
    readonly WorldSession _session;
    readonly Camera _camera;
    readonly Func<(int Width, int Height)> _viewSize;
    readonly float _density;
    readonly Func<int> _safeBottom;
    readonly Func<float> _alpha;
    readonly TextWriter _log;
    readonly Action<PointerPhase, int, int> _press;
    (int X, int Y)? _pointerPx;
    int _upTick = NoTick;

    /// <param name="viewSize">The physical view; read on every call.</param>
    /// <param name="density">Screen density (dp to px).</param>
    /// <param name="safeBottom">The bottom inset in px, read on every call.</param>
    /// <param name="alpha">The interpolation alpha of the frame being stepped, for where a target is on screen.</param>
    /// <param name="log">Where the SCRIPT lines go.</param>
    /// <param name="press">Takes each pointer event, in physical pixels.</param>
    public PlayScriptRunner(IReadOnlyList<ScriptStep> script, WorldSession session, Camera camera, Func<(int Width, int Height)> viewSize, float density, Func<int> safeBottom,
        Func<float> alpha, TextWriter log, Action<PointerPhase, int, int> press)
    {
        _script = script;
        _session = session;
        _camera = camera;
        _viewSize = viewSize;
        _density = density;
        _safeBottom = safeBottom;
        _alpha = alpha;
        _log = log;
        _press = press;
    }

    /// <summary>The release of a tap due now, then the steps due now, in script order.</summary>
    public void Tick()
    {
        if (_script.Count == 0) return;
        int clock = _session.ShotClock;
        if (_upTick == clock && _pointerPx.HasValue)
        {
            _press(PointerPhase.Up, _pointerPx.Value.X, _pointerPx.Value.Y);
            _upTick = NoTick;
        }
        for (int stepIndex = 0; stepIndex < _script.Count; stepIndex++)
        {
            if (_script[stepIndex].Tick != clock) continue;
            RunStep(stepIndex, clock);
        }
    }

    void RunStep(int stepIndex, int clock)
    {
        var step = _script[stepIndex];
        var (px, py) = TargetToScreen(step, stepIndex, clock);
        _pointerPx = (px, py);
        _log.WriteLine($"SCRIPT t={clock} {PlayScriptParser.WordOf(step.Action)} {step.TargetText} -> screen ({px},{py})");
        switch (step.Action)
        {
            case ScriptAction.Tap:
                _press(PointerPhase.Down, px, py);
                _upTick = clock + 1;
                break;
            case ScriptAction.Down:
                _press(PointerPhase.Down, px, py);
                break;
            case ScriptAction.Move:
                _press(PointerPhase.Move, px, py);
                break;
            case ScriptAction.Up:
                _press(PointerPhase.Up, px, py);
                break;
            case ScriptAction.Cancel:
                _press(PointerPhase.Cancel, px, py);
                break;
            default:
                throw new InvalidOperationException($"unhandled script action {step.Action}");
        }
    }

    /// <summary>Project a script target to physical screen pixels, the way a finger would touch it. Throws when the target cannot be found at this tick (no living enemy, no chest, or no earlier point to repeat).</summary>
    (int X, int Y) TargetToScreen(ScriptStep step, int stepIndex, int clock)
    {
        if (step.Target is ScriptTarget.Previous) return _pointerPx ?? throw TargetNotFound(stepIndex, clock, "no earlier step has put the pointer anywhere to repeat");
        if (step.Target is ScriptTarget.Button button)
            return _session.World.HeroControl.Carries(button.Weapon) ? ButtonCentre(button.Weapon)
                : throw TargetNotFound(stepIndex, clock, $"no {step.TargetText} button: the hero does not carry that weapon");
        if (step.Target is ScriptTarget.TorchButton) return TorchButtonCentre();
        var world = PointInWorld(step, stepIndex, clock);
        var (width, height) = _viewSize();
        var (physicalX, physicalY) = _camera.WorldToScreen(world.X, world.Y, world.Z, width, height);
        return ((int)MathF.Round(physicalX), (int)MathF.Round(physicalY));
    }

    (int X, int Y) ButtonCentre(WeaponKind weapon)
    {
        var (width, height) = _viewSize();
        var buttonRect = HudLayout.ButtonRect(HudLayout.ButtonOf(weapon), width, height, _density, _safeBottom());
        return (buttonRect.CenterX, buttonRect.CenterY);
    }

    (int X, int Y) TorchButtonCentre()
    {
        var (width, height) = _viewSize();
        var buttonRect = HudLayout.TorchButtonRect(width, height, _density, _safeBottom());
        return (buttonRect.CenterX, buttonRect.CenterY);
    }

    /// <summary>The world point of an entity or floor target.</summary>
    (float X, float Y, float Z) PointInWorld(ScriptStep step, int stepIndex, int clock)
    {
        if (step.Target is ScriptTarget.Floor floor) return (floor.X, 0, floor.Z);
        if (step.Target is ScriptTarget.Entity entityTarget)
        {
            var targetEntity = FindTargetEntity(entityTarget.Kind) ?? throw TargetNotFound(stepIndex, clock, $"no {step.TargetText} to point at");
            var renderPos = _session.RenderPos(targetEntity, _alpha());
            float bodyCentreHeight = TypeTables.IsEnemy(entityTarget.Kind) ? CharacterLooks.Of(entityTarget.Kind).BodyHalfHeightUnits : ChestShape.CentreHeightUnits;
            return (renderPos.X, renderPos.Y + bodyCentreHeight, renderPos.Z);
        }
        throw new InvalidOperationException($"unhandled script target {step.Target}");
    }

    static InputFormatException TargetNotFound(int stepIndex, int clock, string reason) =>
        new(PlayScriptParser.TargetProperty(stepIndex), $"{reason} (at tick {clock})");

    /// <summary>The first living enemy of that type, or the first closed chest (the first chest when all are open), depending on the kind.</summary>
    Entity? FindTargetEntity(EntityKind kind)
    {
        Entity? openedChest = null;
        foreach (var entity in _session.World.Entities)
        {
            bool matches = entity.Kind == kind || (kind == EntityKind.Chest && entity.LooksLikeChest);
            if (!matches || !entity.IsAlive) continue;
            if (!entity.IsOpened) return entity;
            openedChest ??= entity;
        }
        return openedChest;
    }
}
