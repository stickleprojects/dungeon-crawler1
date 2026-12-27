using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Client.Cameras;
using Game.Client.Menu;
using Game.Client.Rendering;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Client.Input;

/// <summary>Where the last accepted move was, and the tick it was accepted on; the overlay draws a ring there that grows and fades.</summary>
public readonly record struct MoveMark(float X, float Z, int Tick);

/// <summary>
/// Turns pointer input and the play script into commands for the hero, and keeps the play state the HUD and the overlay show (move mark,
/// hero death or win, chest banner, hit boxes). It decides which finger owns a press, when a tap after the game has ended restarts, and where a script
/// target is on the screen. It is not <see cref="PlayInput"/>: that class turns one finger's events into gestures (tap, hold to run,
/// hold to aim); this one decides which events reach it and what the HUD shows around it.
/// </summary>
/// <remarks>
/// Insets are read through a function on every call, never copied: the activity rewrites them on each focus change (rotation, system bars).
/// Nothing here keeps the world, the input or a script step across a call that can restart: a restart replaces them in the middle of a tick.
/// </remarks>
public sealed class PlayController
{
    const int NoTick = -1; // "has not happened": an end of the game or script release that is not pending
    // A tick far enough back that no timer built on it (the 90-tick banner, the 15-tick mark) is still running.
    const int LongAgoTick = -1000;
    const int NoTouchId = -1; // no finger owns the press; real touch ids are never negative
    const int NoEntityId = -1; // a pick that hit the floor, not an entity

    const int ChestBannerSeconds = 3;

    /// <summary>How many ticks the chest banner shows, counting the tick the chest opened on.</summary>
    public const int ChestBannerTicks = ChestBannerSeconds * GameConfig.TickRate;

    // The chest hit box, in world units: a 1 unit wide, 0.8 unit high box on the floor plane.
    const float ChestWidthUnits = 1f;
    internal const float ChestHalfWidthUnits = ChestWidthUnits / 2f;
    const float ChestHeightUnits = 0.8f;
    internal const float ChestCentreHeightUnits = ChestHeightUnits / 2f; // where a script target taps the chest


    readonly WorldSession _session;
    readonly Camera _camera;
    readonly Func<(int Width, int Height)> _viewSize;
    readonly float _density;
    readonly Func<int> _safeBottom;
    readonly Func<float> _alpha;
    readonly IReadOnlyList<ScriptStep> _script;
    readonly Action _restart;
    readonly TextWriter _log;
    readonly bool _logPointer;
    readonly bool _logCommands;
    readonly List<HitBox> _hitBoxes = new();
    readonly OptionsMenu? _menu; // only where a person plays
    PlayInput _input;
    (int X, int Y)? _scriptPointerPx;
    int _scriptUpTick = NoTick;
    int _endedTick = NoTick; // when the hero died or won
    int _chestOpenedTick = LongAgoTick;
    ChestBanner _chestNews; // what the banner says while it shows
    int _touchId = NoTouchId;
    int _lastTouchX;
    int _lastTouchY;
    bool _mouseDown;
    bool _torchKeyPressed;

    /// <param name="viewSize">The physical view (the shot size or the back buffer); read on every call, as the window can be resized.</param>
    /// <param name="density">Screen density (dp to px); set once before the game is made.</param>
    /// <param name="safeBottom">The bottom inset in px, read on every call: it changes with focus.</param>
    /// <param name="alpha">The interpolation alpha of the frame being stepped or drawn, for where a script target is on screen.</param>
    /// <param name="script">The play script; empty for none.</param>
    /// <param name="restart">The simulation's restart: new session world, cleared anim, accumulator reset, then <see cref="ResetAfterRestart"/>.</param>
    /// <param name="log">Where the PTR, SCRIPT and CMD lines go.</param>
    /// <param name="logPointer">Write a PTR line for each pointer phase except Move.</param>
    /// <param name="logCommands">Write a CMD line for each command submitted.</param>
    /// <param name="menu">The options screen; null where there is none.</param>
    public PlayController(WorldSession session, Camera camera, Func<(int Width, int Height)> viewSize, float density, Func<int> safeBottom, Func<float> alpha,
        IReadOnlyList<ScriptStep> script, Action restart, TextWriter log, bool logPointer, bool logCommands, OptionsMenu? menu = null)
    {
        _menu = menu;
        _session = session;
        _camera = camera;
        _viewSize = viewSize;
        _density = density;
        _safeBottom = safeBottom;
        _alpha = alpha;
        _script = script;
        _restart = restart;
        _log = log;
        _logPointer = logPointer;
        _logCommands = logCommands;
        _input = new PlayInput(ButtonAt, Pick);
    }

    /// <summary>The options screen is open: the game stands still and the pointer is the screen's.</summary>
    public bool Paused => _menu?.IsOpen ?? false;

    public bool HeroDead => !_session.World.Hero.IsAlive;

    /// <summary>The goal chest's own banner is "level cleared", so none for the chest is shown over it.</summary>
    public ChestBanner ChestBanner => _session.World.Outcome != WorldOutcome.LevelCleared && _session.World.TickCount - _chestOpenedTick < ChestBannerTicks
        ? _chestNews : ChestBanner.None;

    public MoveMark MoveMark { get; private set; } = new(0f, 0f, LongAgoTick);

    /// <summary>A finger is held long enough to be aiming a fireball.</summary>
    public bool Aiming => _input.Aiming;

    /// <summary>While aiming: what is under the finger.</summary>
    public PickResult AimPick => _input.AimPick;

    /// <summary>Hit boxes in internal pixels for the living banshees and the closed chests, from the scene as just built.</summary>
    public IReadOnlyList<HitBox> HitBoxes => _hitBoxes;

    /// <summary>
    /// Live: feed the first touch (the mouse acts as one when no touch is down). The mouse state is always given, because a touch in
    /// charge still sets whether the mouse button counts as held, which <see cref="CancelPointer"/> uses.
    /// </summary>
    public void Poll(IReadOnlyList<PointerState> touches, bool mouseDown, int mouseX, int mouseY)
    {
        var activeTouch = FindActiveTouch(touches);
        // Desktop: the TouchPanel mouse point did not report in trials, so the mouse is read directly.
        if (activeTouch is null && _touchId < 0 && touches.Count == 0)
        {
            PollMouse(mouseDown, mouseX, mouseY);
            return;
        }
        if (_touchId < 0) return;
        // One source per press: a touch is in charge, so the mouse must not start a second press from the same click.
        _mouseDown = mouseDown;
        if (activeTouch is null)
        {
            // The finger vanished without a real Up.
            Feed(PointerPhase.Cancel, _lastTouchX, _lastTouchY);
            _touchId = NoTouchId;
            return;
        }
        FeedTouch(activeTouch.Value);
    }

    /// <summary>One pointer event in physical pixels, handled as a finger's or a script step's is: the path of a driver that holds the game (<see cref="Runs.HeldRun"/>).</summary>
    public void Press(PointerPhase phase, int x, int y) => Feed(phase, x, y);

    /// <summary>Focus lost (or similar): drop any press in progress without firing anything.</summary>
    public void CancelPointer()
    {
        if (_touchId >= 0 || _mouseDown) _input.OnPointer(PointerPhase.Cancel, _lastTouchX, _lastTouchY);
        _menu?.Pointer(PointerPhase.Cancel, _lastTouchX, _lastTouchY);
        _touchId = NoTouchId;
        _mouseDown = false;
    }

    /// <summary>The per-tick hook: the script steps due now, then the gestures that became commands, submitted to the world.</summary>
    public void Tick()
    {
        if (_script.Count > 0 || _scriptUpTick >= 0) RunScript();
        if (_torchKeyPressed) SubmitInputCommand(new ToggleTorch());
        _torchKeyPressed = false;
        var world = _session.World;
        foreach (var command in _input.Process(world.TickCount, world.HeroControl.Weapon, world.Hero.Loadout.HasInstantCast)) SubmitInputCommand(command);
    }

    /// <summary>The torch key was pressed: the torch is lit or put away at the next tick.</summary>
    public void PressTorchKey() => _torchKeyPressed = true;

    /// <summary>The options key: opens the screen, or closes it. Nothing where there is no screen.</summary>
    public void PressOptionsKey()
    {
        if (_menu == null) return;
        if (_menu.IsOpen) _menu.Close();
        else OpenMenu(_menu);
    }

    /// <summary>The mute key: both channels off, or on again.</summary>
    public void PressMuteKey() => _menu?.ToggleMuteAll();

    public void OnWorldEvent(WorldEvent worldEvent)
    {
        if (worldEvent.Kind == EventKind.ChestOpened) ShowChestBanner(ChestBanner.Opened);
        if (worldEvent.Kind == EventKind.FireStaffFound) ShowChestBanner(ChestBanner.FireStaffFound); // it follows the opening, and says more
        if (worldEvent.Kind == EventKind.InstantCastFound) ShowChestBanner(ChestBanner.InstantCastFound);
        bool heroDied = worldEvent.Kind == EventKind.EntityDied && worldEvent.EntityId == _session.World.Hero.Id;
        if (heroDied || worldEvent.Kind == EventKind.LevelCleared) _endedTick = _session.World.TickCount;
    }

    void ShowChestBanner(ChestBanner news)
    {
        _chestNews = news;
        _chestOpenedTick = _session.World.TickCount;
    }

    /// <summary>Called by the simulation's restart, after the session has a new world: forget the old input, death or win, banner, mark and touch.</summary>
    public void ResetAfterRestart()
    {
        _input = new PlayInput(ButtonAt, Pick);
        _endedTick = NoTick;
        _chestOpenedTick = LongAgoTick;
        MoveMark = MoveMark with { Tick = LongAgoTick };
        _touchId = NoTouchId;
        _torchKeyPressed = false;
    }

    /// <summary>Rebuilds the boxes from the scene as just built; <see cref="PlayInput"/> picks against them in the next update.</summary>
    public void BuildHitBoxes()
    {
        _hitBoxes.Clear();
        float ppu = _camera.Ppu;
        foreach (var entity in _session.World.Entities)
        {
            if (entity.IsEnemy && entity.IsAlive)
            {
                var renderPos = _session.RenderPos(entity, _alpha());
                var feet = _camera.ProjI(renderPos.X, renderPos.Y, renderPos.Z);
                var look = CharacterLooks.Of(entity.Kind);
                float bodyHeight = look.BodyHeightPx(ppu);
                _hitBoxes.Add(new HitBox(PickKind.Enemy, entity.Id, feet.X - look.BodyHalfWidthUnits * ppu, feet.Y - bodyHeight, look.BodyWidthUnits * ppu, bodyHeight));
            }
            else if (entity.LooksLikeClosedChest)
            {
                var chestFeet = _camera.ProjI(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
                float chestHeight = ChestHeightUnits * ppu * Camera.Cos30;
                _hitBoxes.Add(new HitBox(PickKind.Chest, entity.Id, chestFeet.X - ChestHalfWidthUnits * ppu, chestFeet.Y - chestHeight, ChestWidthUnits * ppu, chestHeight));
            }
        }
    }

    // ---------------- pointer ----------------

    /// <summary>The touch that owns the press: a new Down touch when none is owned yet, else the one with the owned id.</summary>
    PointerState? FindActiveTouch(IReadOnlyList<PointerState> touches)
    {
        foreach (var touch in touches)
        {
            if (_touchId < 0 && touch.Phase == PointerPhase.Down)
            {
                _touchId = touch.Id;
                return touch;
            }
            if (touch.Id == _touchId) return touch;
        }
        return null;
    }

    void FeedTouch(PointerState touch)
    {
        _lastTouchX = touch.X;
        _lastTouchY = touch.Y;
        Feed(touch.Phase, _lastTouchX, _lastTouchY);
        if (touch.Phase is PointerPhase.Up or PointerPhase.Cancel) _touchId = NoTouchId;
    }

    void PollMouse(bool down, int x, int y)
    {
        if (down && !_mouseDown) Feed(PointerPhase.Down, x, y);
        else if (down) Feed(PointerPhase.Move, x, y);
        else if (_mouseDown) Feed(PointerPhase.Up, x, y);
        _mouseDown = down;
    }

    /// <summary>Opens the screen and forgets the press in progress, so that nothing it asked for happens on the way back.</summary>
    void OpenMenu(OptionsMenu menu)
    {
        menu.Open();
        _input = new PlayInput(ButtonAt, Pick);
        _torchKeyPressed = false;
    }

    void Feed(PointerPhase phase, int x, int y)
    {
        if (_menu != null)
        {
            if (_menu.IsOpen)
            {
                _menu.Pointer(phase, x, y);
                return;
            }
            if (phase == PointerPhase.Down && _menu.IsOnButton(x, y))
            {
                OpenMenu(_menu);
                return;
            }
            // A press from elsewhere that ends on the button does nothing there, an aimed fireball included.
            if (phase == PointerPhase.Up && _menu.IsOnButton(x, y)) phase = PointerPhase.Cancel;
        }
        if (phase == PointerPhase.Down && _session.World.Outcome != WorldOutcome.Playing && _session.World.TickCount - _endedTick >= GameConfig.TickRate)
        {
            _restart();
            return;
        }
        if (_logPointer && phase != PointerPhase.Move)
        {
            var (viewWidth, viewHeight) = _viewSize();
            _log.WriteLine($"PTR {phase} at {x},{y} view {viewWidth}x{viewHeight} density {_density}");
        }
        _input.OnPointer(phase, x, y);
    }

    void SubmitInputCommand(Command command)
    {
        var result = _session.World.Submit(command);
        if (command is MoveTo moveTo && result.Accepted) MoveMark = new MoveMark(moveTo.Target.X, moveTo.Target.Z, _session.World.TickCount);
        if (_logCommands) _log.WriteLine($"CMD t={_session.World.TickCount} {command} -> {(result.Accepted ? "ok" : "rejected: " + result.Reason)}");
    }

    // ---------------- picking ----------------

    Command? ButtonAt(int px, int py)
    {
        var (width, height) = _viewSize();
        for (int i = 0; i < HudLayout.ButtonCount; i++)
        {
            var weapon = HudLayout.ButtonWeapons[i];
            if (_session.World.HeroControl.Carries(weapon) && HudLayout.ButtonRect(i, width, height, _density, _safeBottom()).Contains(px, py)) return new SelectWeapon(weapon);
        }
        if (HudLayout.TorchButtonRect(width, height, _density, _safeBottom()).Contains(px, py)) return new ToggleTorch();
        return null;
    }

    PickResult Pick(int px, int py)
    {
        var (width, height) = _viewSize();
        var view = _camera.ViewOn(width, height);
        var (internalX, internalY) = view.ToInternal(px, py); // the hit boxes are in target px
        var map = _session.World.Map;
        var (floorX, floorZ, _) = _camera.ScreenToWorld(px, py, width, height, (x, z) => map.InBounds(x, z) ? map.HeightAt(x, z) : 0f, SceneMetrics.MaxWallHeightUnits);
        var hit = HitTester.Pick(_hitBoxes, internalX, internalY, HudLayout.MinHitDp * _density / view.Scale);
        if (!hit.HasValue) return new PickResult(PickKind.Floor, NoEntityId, floorX, floorZ);
        var picked = new PickResult(hit.Value.Kind, hit.Value.Id, floorX, floorZ);
        if (hit.Value.Kind != PickKind.Enemy) return picked;
        var pos = _session.World.Entities.First(entity => entity.Id == hit.Value.Id).Pos;
        return picked with { Feet = new Vec3(pos.X, 0f, pos.Z), OverBarredGround = !_session.World.HeroCanEnter(pos) };
    }

    // ---------------- play script (desktop test aid) ----------------

    void RunScript()
    {
        int clock = _session.ShotClock;
        if (_scriptUpTick == clock && _scriptPointerPx.HasValue)
        {
            Feed(PointerPhase.Up, _scriptPointerPx.Value.X, _scriptPointerPx.Value.Y);
            _scriptUpTick = NoTick;
        }
        for (int stepIndex = 0; stepIndex < _script.Count; stepIndex++)
        {
            if (_script[stepIndex].Tick != clock) continue;
            RunScriptStep(stepIndex, clock);
        }
    }

    void RunScriptStep(int stepIndex, int clock)
    {
        var step = _script[stepIndex];
        var (px, py) = TargetToScreen(step, stepIndex, clock);
        _scriptPointerPx = (px, py);
        _log.WriteLine($"SCRIPT t={clock} {PlayScriptParser.WordOf(step.Action)} {step.TargetText} -> screen ({px},{py})");
        switch (step.Action)
        {
            case ScriptAction.Tap:
                Feed(PointerPhase.Down, px, py);
                _scriptUpTick = clock + 1;
                break;
            case ScriptAction.Down:
                Feed(PointerPhase.Down, px, py);
                break;
            case ScriptAction.Move:
                Feed(PointerPhase.Move, px, py);
                break;
            case ScriptAction.Up:
                Feed(PointerPhase.Up, px, py);
                break;
            case ScriptAction.Cancel:
                Feed(PointerPhase.Cancel, px, py);
                break;
            default:
                throw new InvalidOperationException($"unhandled script action {step.Action}");
        }
    }

    /// <summary>Project a script target to physical screen pixels, the way a finger would touch it. Throws when the target cannot be found at this tick (no living enemy, no chest, or no earlier point to repeat).</summary>
    (int X, int Y) TargetToScreen(ScriptStep step, int stepIndex, int clock)
    {
        if (step.Target is ScriptTarget.Previous) return _scriptPointerPx ?? throw TargetNotFound(stepIndex, clock, "no earlier step has put the pointer anywhere to repeat");
        if (step.Target is ScriptTarget.Button button)
            return _session.World.HeroControl.Carries(button.Weapon) ? ButtonCentre(button.Weapon)
                : throw TargetNotFound(stepIndex, clock, $"no {step.TargetText} button: the hero does not carry that weapon");
        if (step.Target is ScriptTarget.TorchButton) return TorchButtonCentre();
        var world = ScriptPointInWorld(step, stepIndex, clock);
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
    (float X, float Y, float Z) ScriptPointInWorld(ScriptStep step, int stepIndex, int clock)
    {
        if (step.Target is ScriptTarget.Floor floor) return (floor.X, 0, floor.Z);
        if (step.Target is ScriptTarget.Entity entityTarget)
        {
            var targetEntity = FindScriptTargetEntity(entityTarget.Kind) ?? throw TargetNotFound(stepIndex, clock, $"no {step.TargetText} to point at");
            var renderPos = _session.RenderPos(targetEntity, _alpha());
            float bodyCentreHeight = TypeTables.IsEnemy(entityTarget.Kind) ? CharacterLooks.Of(entityTarget.Kind).BodyHalfHeightUnits : ChestCentreHeightUnits;
            return (renderPos.X, renderPos.Y + bodyCentreHeight, renderPos.Z);
        }
        throw new InvalidOperationException($"unhandled script target {step.Target}");
    }

    static InputFormatException TargetNotFound(int stepIndex, int clock, string reason) =>
        new(PlayScriptParser.TargetProperty(stepIndex), $"{reason} (at tick {clock})");

    /// <summary>The first living enemy of that type, or the first closed chest (the first chest when all are open), depending on the kind.</summary>
    Entity? FindScriptTargetEntity(EntityKind kind)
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
