using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client;

// Milestone 4: playable. One finger (touch, or the mouse as a touch point) drives PlayInput; the commands go to Core,
// which validates them. This file holds the pointer plumbing, hit boxes, the aim/marker overlay in internal pixels and
// the HUD at physical resolution. Core is not touched.
public sealed partial class LookGame
{
    bool UseFixedScene => Options.TuneMode || (_shotPrefix != null && Options.PlayScript == null);
    bool Playing => !UseFixedScene;

    PlayInput _input = null!;
    readonly List<HitBox> _hitBoxes = new();
    readonly List<(int Tick, string Action, string Target)> _script = new();
    (int X, int Y)? _scriptPointerPx;
    int _scriptUpTick = -1;
    float _moveMarkX;
    float _moveMarkZ;
    int _moveMarkTick = -1000;
    /// <summary>Screenshot clock: world ticks plus the ticks of earlier worlds, so a play script and --ticks keep counting across a restart.</summary>
    int _clockOffset;
    int ShotClock => _world.TickCount + _clockOffset;
    int _heroDeadTick = -1;
    int _chestOpenedTick = -1000;
    int _touchId = -1;
    int _lastTouchX;
    int _lastTouchY;

    void InitPlay()
    {
        _input = new PlayInput(ButtonAt, Pick);
        if (_shotPrefix == null) TouchPanel.EnableMouseTouchPoint = true;
        if (Options.PlayScript != null) ParseScript(Options.PlayScript);
    }

    void RestartPlay()
    {
        _clockOffset += _world.TickCount;
        _world = NewWorld();
        _anim = new Anim(_sheets);
        _impacts.Clear();
        _prevPos.Clear();
        _tickAccumulatorSeconds = 0;
        _input = new PlayInput(ButtonAt, Pick);
        _heroDeadTick = -1;
        _chestOpenedTick = -1000;
        _moveMarkTick = -1000;
        _touchId = -1;
    }

    (int W, int H) ViewSize()
    {
        if (_shotPrefix != null) return (_internalWidth * _scale, InternalHeight * _scale);
        var presentation = GraphicsDevice.PresentationParameters;
        return (presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    ViewMap View()
    {
        var (width, height) = ViewSize();
        return new ViewMap(width, height, _internalWidth, InternalHeight, _cam.ShiftX, _cam.ShiftY, Margin);
    }

    // ---------------- pointer ----------------

    /// <summary>Live: read the first touch (the mouse acts as one) and feed OnPointer. Restart by tapping 1 s after the hero died.</summary>
    void PollPointer()
    {
        var touches = TouchPanel.GetState();
        TouchLocation? activeTouch = FindActiveTouch(touches);
        // Desktop: the TouchPanel mouse point did not report in trials, so the mouse is read directly.
        if (activeTouch is null && _touchId < 0 && touches.Count == 0)
        {
            PollMouse();
            return;
        }
        if (_touchId < 0) return;
        // One source per press: a touch is in charge, so the mouse must not start a second press from the same click.
        _mouseDown = Microsoft.Xna.Framework.Input.Mouse.GetState().LeftButton == Microsoft.Xna.Framework.Input.ButtonState.Pressed;
        if (activeTouch is null)
        {
            // The finger vanished without a real Up.
            Feed(PointerPhase.Cancel, _lastTouchX, _lastTouchY);
            _touchId = -1;
            return;
        }
        FeedTouch(activeTouch.Value);
    }

    /// <summary>The touch that owns the press: a new Pressed touch when none is owned yet, else the one with the owned id.</summary>
    TouchLocation? FindActiveTouch(TouchCollection touches)
    {
        foreach (var touch in touches)
        {
            if (_touchId < 0 && touch.State == TouchLocationState.Pressed)
            {
                _touchId = touch.Id;
                return touch;
            }
            if (touch.Id == _touchId) return touch;
        }
        return null;
    }

    void FeedTouch(TouchLocation touch)
    {
        _lastTouchX = (int)touch.Position.X;
        _lastTouchY = (int)touch.Position.Y;
        switch (touch.State)
        {
            case TouchLocationState.Pressed:
                Feed(PointerPhase.Down, _lastTouchX, _lastTouchY);
                break;
            case TouchLocationState.Moved:
                Feed(PointerPhase.Move, _lastTouchX, _lastTouchY);
                break;
            case TouchLocationState.Released:
                Feed(PointerPhase.Up, _lastTouchX, _lastTouchY);
                _touchId = -1;
                break;
            default: // Invalid: the touch was cancelled
                Feed(PointerPhase.Cancel, _lastTouchX, _lastTouchY);
                _touchId = -1;
                break;
        }
    }

    bool _mouseDown;
    /// <summary>Focus lost (or similar): drop any press in progress without firing anything.</summary>
    void CancelPointer()
    {
        if (_touchId >= 0 || _mouseDown) _input.OnPointer(PointerPhase.Cancel, _lastTouchX, _lastTouchY);
        _touchId = -1;
        _mouseDown = false;
    }

    void PollMouse()
    {
        var mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
        bool down = mouse.LeftButton == Microsoft.Xna.Framework.Input.ButtonState.Pressed;
        if (down && !_mouseDown) Feed(PointerPhase.Down, mouse.X, mouse.Y);
        else if (down) Feed(PointerPhase.Move, mouse.X, mouse.Y);
        else if (_mouseDown) Feed(PointerPhase.Up, mouse.X, mouse.Y);
        _mouseDown = down;
    }

    void Feed(PointerPhase phase, int x, int y)
    {
        if (phase == PointerPhase.Down && HeroDead && _world.TickCount - _heroDeadTick >= GameConfig.TickRate)
        {
            RestartPlay();
            return;
        }
        if (Options.LogCommands && phase != PointerPhase.Move)
        {
            var (viewWidth, viewHeight) = ViewSize();
            Console.WriteLine($"PTR {phase} at {x},{y} view {viewWidth}x{viewHeight} density {Options.Density}");
        }
        _input.OnPointer(phase, x, y);
    }

    bool HeroDead => !_world.Hero.IsAlive;
    bool ChestBanner => _world.TickCount - _chestOpenedTick < 90;

    void PlayTick()
    {
        if (Options.StressMode)
        {
            foreach (var command in _stressBot.Next(_world)) _world.Submit(command);
            return;
        }
        if (_script.Count > 0 || _scriptUpTick >= 0) RunScript();
        foreach (var command in _input.Process(_world.TickCount, _world.Hero.Weapon)) SubmitInputCommand(command);
    }

    void SubmitInputCommand(Command command)
    {
        var result = _world.Submit(command);
        if (command is MoveTo moveTo && result.Accepted)
        {
            _moveMarkX = moveTo.Target.X;
            _moveMarkZ = moveTo.Target.Z;
            _moveMarkTick = _world.TickCount;
        }
        if (_shotPrefix != null || Options.LogCommands) Console.WriteLine($"CMD t={_world.TickCount} {command} -> {(result.Accepted ? "ok" : "rejected: " + result.Reason)}");
    }

    void PlayEvent(WorldEvent worldEvent)
    {
        if (worldEvent.Kind == EventKind.ChestOpened) _chestOpenedTick = _world.TickCount;
        if (worldEvent.Kind == EventKind.EntityDied && worldEvent.EntityId == _world.Hero.Id) _heroDeadTick = _world.TickCount;
    }

    // ---------------- picking ----------------

    WeaponKind? ButtonAt(int px, int py)
    {
        var (width, height) = ViewSize();
        for (int i = 0; i < HudLayout.ButtonCount; i++)
        {
            if (HudLayout.ButtonRect(i, width, height, Options.Density, Options.SafeBottom).Contains(px, py)) return i == 0 ? WeaponKind.Melee : WeaponKind.Fireball;
        }
        return null;
    }

    PickResult Pick(int px, int py)
    {
        var view = View();
        var (internalX, internalY) = view.ToInternal(px, py);
        var map = _world.Map;
        var (floorX, floorZ, _) = Iso.ToWorldVisible(internalX, internalY, _cam.Ox, _cam.Oy, Ppu, (x, z) => map.InBounds(x, z) ? map.HeightAt(x, z) : 0f, 4f);
        var hit = HitTester.Pick(_hitBoxes, internalX, internalY, HudLayout.MinHitDp * Options.Density / view.Scale);
        return hit.HasValue ? new PickResult(hit.Value.Kind, hit.Value.Id, floorX, floorZ) : new PickResult(PickKind.Floor, -1, floorX, floorZ);
    }

    /// <summary>Hit boxes in internal pixels for the living banshees and the closed chest, from the scene as just built.</summary>
    void BuildHitBoxes()
    {
        _hitBoxes.Clear();
        float bodyHeight = 1.8f * Ppu * Camera.Cos30;
        foreach (var entity in _world.Entities)
        {
            if (entity.Kind == EntityKind.Banshee && entity.IsAlive)
            {
                var renderPos = RenderPos(entity);
                var feet = _cam.ProjI(renderPos.X, renderPos.Y, renderPos.Z);
                _hitBoxes.Add(new HitBox(PickKind.Enemy, entity.Id, feet.X - 0.45f * Ppu, feet.Y - bodyHeight, 0.9f * Ppu, bodyHeight));
            }
            else if (entity.Kind == EntityKind.Chest && !entity.Opened)
            {
                var chestFeet = _cam.ProjI(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
                float chestHeight = 0.8f * Ppu * Camera.Cos30;
                _hitBoxes.Add(new HitBox(PickKind.Chest, entity.Id, chestFeet.X - 0.5f * Ppu, chestFeet.Y - chestHeight, Ppu, chestHeight));
            }
        }
    }

    // ---------------- play script (desktop test aid) ----------------

    void ParseScript(string script)
    {
        foreach (var entry in script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var fields = entry.Split(',', 3);
            if (fields.Length < 2) throw new ArgumentException("bad play-script entry: " + entry);
            string target = fields.Length > 2 ? fields[2].Trim() : "";
            _script.Add((int.Parse(fields[0], CultureInfo.InvariantCulture), fields[1].Trim().ToLowerInvariant(), target));
        }
    }

    void RunScript()
    {
        int clock = ShotClock;
        if (_scriptUpTick == clock && _scriptPointerPx.HasValue)
        {
            Feed(PointerPhase.Up, _scriptPointerPx.Value.X, _scriptPointerPx.Value.Y);
            _scriptUpTick = -1;
        }
        foreach (var (tick, action, target) in _script)
        {
            if (tick != clock) continue;
            RunScriptStep(clock, action, target);
        }
    }

    void RunScriptStep(int clock, string action, string target)
    {
        var pointerPx = target.Length > 0 ? TargetToScreen(target) : _scriptPointerPx;
        if (pointerPx is null)
        {
            Console.WriteLine($"SCRIPT t={clock} {action} {target}: target not found");
            return;
        }
        _scriptPointerPx = pointerPx;
        var (px, py) = pointerPx.Value;
        Console.WriteLine($"SCRIPT t={clock} {action} {target} -> screen ({px},{py})");
        switch (action)
        {
            case "tap":
                Feed(PointerPhase.Down, px, py);
                _scriptUpTick = clock + 1;
                break;
            case "down":
                Feed(PointerPhase.Down, px, py);
                break;
            case "move":
                Feed(PointerPhase.Move, px, py);
                break;
            case "up":
                Feed(PointerPhase.Up, px, py);
                break;
            case "cancel":
                Feed(PointerPhase.Cancel, px, py);
                break;
            default:
                throw new ArgumentException("unknown play-script action: " + action);
        }
    }

    /// <summary>Project a script target (banshee, chest, floor@x,z, btn:sword, btn:fire) to physical screen pixels, the way a finger would touch it.</summary>
    (int X, int Y)? TargetToScreen(string target)
    {
        var (width, height) = ViewSize();
        if (target.StartsWith("btn:"))
        {
            var buttonRect = HudLayout.ButtonRect(target == "btn:sword" ? 0 : 1, width, height, Options.Density, Options.SafeBottom);
            return (buttonRect.CenterX, buttonRect.CenterY);
        }
        (float X, float Y) internalPoint;
        if (target == "banshee" || target == "chest")
        {
            var targetEntity = FindScriptTargetEntity(target);
            if (targetEntity == null) return null;
            var renderPos = RenderPos(targetEntity);
            internalPoint = _cam.Proj(renderPos.X, renderPos.Y + (target == "banshee" ? 0.9f : 0.4f), renderPos.Z); // body centre
        }
        else if (target.StartsWith("floor@"))
        {
            var floorCoords = target.Substring(6).Split(',');
            internalPoint = _cam.Proj(float.Parse(floorCoords[0], CultureInfo.InvariantCulture), 0, float.Parse(floorCoords[1], CultureInfo.InvariantCulture));
        }
        else
        {
            throw new ArgumentException("unknown play-script target: " + target);
        }
        var (physicalX, physicalY) = View().ToPhysical(internalPoint.X + 0.5f, internalPoint.Y + 0.5f);
        return ((int)MathF.Round(physicalX), (int)MathF.Round(physicalY));
    }

    /// <summary>The first living banshee, or the first chest (open or not), depending on the target word.</summary>
    Entity? FindScriptTargetEntity(string target)
    {
        foreach (var entity in _world.Entities)
        {
            bool matches = target == "banshee" ? entity.Kind == EntityKind.Banshee && entity.IsAlive : entity.Kind == EntityKind.Chest;
            if (matches) return entity;
        }
        return null;
    }

    // ---------------- overlay in internal pixels (after Overlays) ----------------

    void PlayOverlay(float fractionalTick)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        float age = fractionalTick - _moveMarkTick;
        if (age >= 0 && age < 15)
        {
            var colour = new Color(255, 245, 190) * (1f - age / 15f);
            DrawFloorRing(_moveMarkX, _moveMarkZ, 0.3f + 0.35f * age / 15f, colour);
        }
        if (_input.Aiming && _world.Hero.IsAlive) DrawAim();
        _spriteBatch.End();
    }

    void DrawDot(int x, int y, int size, Color colour) => _spriteBatch.Draw(_pixel, new Rectangle(x - size / 2, y - size / 2, size, size), colour);

    /// <summary>A ring on the floor: a circle of this radius in world units, seen in the isometric view.</summary>
    void DrawFloorRing(float wx, float wz, float radius, Color colour)
    {
        var centre = _cam.Proj(wx, 0, wz);
        const int dotCount = 32; // enough dots that the ring reads as a smooth ellipse at the largest mark and splash radius
        for (int i = 0; i < dotCount; i++)
        {
            float angle = i * MathF.Tau / dotCount;
            DrawDot((int)MathF.Round(centre.X + MathF.Cos(angle) * radius * Ppu), (int)MathF.Round(centre.Y + MathF.Sin(angle) * radius * Ppu * Camera.Sin30), 1, colour);
        }
    }

    void DrawAim()
    {
        var pick = _input.AimPick;
        Entity? enemy = pick.Kind == PickKind.Enemy ? _world.Entities.FirstOrDefault(entity => entity.Id == pick.Id) : null;
        Vec3 target = enemy != null
            ? new Vec3(enemy.Pos.X, enemy.Pos.Y + GameConfig.BansheeAimHeight, enemy.Pos.Z)
            : new Vec3(pick.X, 0f, pick.Z);
        var preview = _world.PreviewFireball(target);
        DrawAimArc(target, preview);
        if (preview.Outcome == FireballOutcome.Landed) DrawLandingRings(preview);
        else DrawWallHitCross(preview);
    }

    /// <summary>A dotted arc from the launch point to where the fireball ends (a landing or the wall).</summary>
    void DrawAimArc(Vec3 target, FireballResult preview)
    {
        var heroPos = _world.Hero.Pos;
        var from = new Vec3(heroPos.X, GameConfig.FireballLaunchHeight, heroPos.Z);
        float distance = heroPos.GroundDistanceTo(target);
        float apex = GameConfig.FireballApex(distance);
        (int X, int Y) lastDot = (int.MinValue, int.MinValue);
        const int arcSegments = 80; // enough points that the dot spacing rule below, not the segment length, normally decides where dots fall
        for (int i = 0; i <= arcSegments; i++)
        {
            float s = preview.S * i / arcSegments;
            var point = _cam.ProjI(from.X + (target.X - from.X) * s, FireballTrace.HeightAt(from, target, apex, s), from.Z + (target.Z - from.Z) * s);
            if (i != 0 && MathF.Abs(point.X - lastDot.X) + MathF.Abs(point.Y - lastDot.Y) < 6) continue;
            DrawDot(point.X, point.Y, 2, new Color(255, 235, 150));
            lastDot = point;
        }
    }

    void DrawLandingRings(FireballResult preview)
    {
        DrawFloorRing(preview.Impact.X, preview.Impact.Z, GameConfig.FireballSplash, new Color(255, 250, 200));
        DrawFloorRing(preview.Impact.X, preview.Impact.Z, GameConfig.FireballSplash * 0.5f, new Color(255, 235, 140));
    }

    /// <summary>A red cross with a black outline where the fireball would hit the wall.</summary>
    void DrawWallHitCross(FireballResult preview)
    {
        var centre = _cam.ProjI(preview.Impact.X, preview.Impact.Y, preview.Impact.Z);
        const int crossArm = 5; // dots from the centre along each diagonal
        for (int offset = -crossArm; offset <= crossArm; offset++) DrawCrossDots(centre, offset, 4, Color.Black);
        for (int offset = -crossArm; offset <= crossArm; offset++) DrawCrossDots(centre, offset, 2, new Color(255, 40, 40));
    }

    void DrawCrossDots((int X, int Y) centre, int offset, int dotSize, Color colour)
    {
        DrawDot(centre.X + offset, centre.Y + offset, dotSize, colour);
        DrawDot(centre.X + offset, centre.Y - offset, dotSize, colour);
    }
}
