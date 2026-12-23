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
    float _markX, _markZ; int _markTick = -1000;
    /// <summary>Screenshot clock: world ticks plus the ticks of earlier worlds, so a play script and --ticks keep counting across a restart.</summary>
    int _clockOffset;
    int ShotClock => _world.TickCount + _clockOffset;
    int _heroDeadTick = -1, _chestOpenedTick = -1000;
    int _touchId = -1; int _lastTouchX, _lastTouchY;


    void InitPlay()
    {
        _input = new PlayInput(ButtonAt, Pick);
        if (_shotPrefix == null) TouchPanel.EnableMouseTouchPoint = true;
        if (Options.PlayScript != null) ParseScript(Options.PlayScript);
    }

    void RestartPlay()
    {
        _clockOffset += _world.TickCount;
        _world = NewWorld(); _anim = new Anim(_sheets); _impacts.Clear(); _prevPos.Clear(); _tickAccumulatorSeconds = 0;
        _input = new PlayInput(ButtonAt, Pick);
        _heroDeadTick = -1; _chestOpenedTick = -1000; _markTick = -1000; _touchId = -1;
    }

    (int W, int H) ViewSize()
    {
        if (_shotPrefix != null) return (_internalWidth * _scale, InternalHeight * _scale);
        var pp = GraphicsDevice.PresentationParameters;
        return (pp.BackBufferWidth, pp.BackBufferHeight);
    }

    ViewMap View() { var (w, h) = ViewSize(); return new ViewMap(w, h, _internalWidth, InternalHeight, _cam.ShiftX, _cam.ShiftY, Margin); }

    // ---------------- pointer ----------------

    /// <summary>Live: read the first touch (the mouse acts as one) and feed OnPointer. Restart by tapping 1 s after the hero died.</summary>
    void PollPointer()
    {
        var ts = TouchPanel.GetState();
        TouchLocation? mine = null;
        foreach (var t in ts)
        {
            if (_touchId < 0 && t.State == TouchLocationState.Pressed) { _touchId = t.Id; mine = t; break; }
            if (t.Id == _touchId) { mine = t; break; }
        }
        if (mine is null && _touchId < 0 && ts.Count == 0) { PollMouse(); return; } // desktop: the TouchPanel mouse point did not report in trials, so the mouse is read directly
        if (_touchId < 0) return;
        // one source per press: a touch is in charge, so the mouse must not start a second press from the same click
        _mouseDown = Microsoft.Xna.Framework.Input.Mouse.GetState().LeftButton == Microsoft.Xna.Framework.Input.ButtonState.Pressed;
        if (mine is null) { Feed(PointerPhase.Cancel, _lastTouchX, _lastTouchY); _touchId = -1; return; } // the finger vanished without a real Up
        var m = mine.Value;
        _lastTouchX = (int)m.Position.X; _lastTouchY = (int)m.Position.Y;
        switch (m.State)
        {
            case TouchLocationState.Pressed: Feed(PointerPhase.Down, _lastTouchX, _lastTouchY); break;
            case TouchLocationState.Moved: Feed(PointerPhase.Move, _lastTouchX, _lastTouchY); break;
            case TouchLocationState.Released: Feed(PointerPhase.Up, _lastTouchX, _lastTouchY); _touchId = -1; break;
            default: Feed(PointerPhase.Cancel, _lastTouchX, _lastTouchY); _touchId = -1; break; // Invalid: the touch was cancelled
        }
    }

    bool _mouseDown;
    /// <summary>Focus lost (or similar): drop any press in progress without firing anything.</summary>
    void CancelPointer()
    {
        if (_touchId >= 0 || _mouseDown) _input.OnPointer(PointerPhase.Cancel, _lastTouchX, _lastTouchY);
        _touchId = -1; _mouseDown = false;
    }

    void PollMouse()
    {
        var m = Microsoft.Xna.Framework.Input.Mouse.GetState();
        bool down = m.LeftButton == Microsoft.Xna.Framework.Input.ButtonState.Pressed;
        if (down && !_mouseDown) Feed(PointerPhase.Down, m.X, m.Y);
        else if (down) Feed(PointerPhase.Move, m.X, m.Y);
        else if (_mouseDown) Feed(PointerPhase.Up, m.X, m.Y);
        _mouseDown = down;
    }

    void Feed(PointerPhase phase, int x, int y)
    {
        if (phase == PointerPhase.Down && HeroDead && _world.TickCount - _heroDeadTick >= GameConfig.TickRate) { RestartPlay(); return; }
        if (Options.LogCommands && phase != PointerPhase.Move) { var (vw, vh) = ViewSize(); Console.WriteLine($"PTR {phase} at {x},{y} view {vw}x{vh} density {Options.Density}"); }
        _input.OnPointer(phase, x, y);
    }

    bool HeroDead => !_world.Hero.IsAlive;
    bool ChestBanner => _world.TickCount - _chestOpenedTick < 90;

    void PlayTick()
    {
        if (Options.StressMode) { foreach (var c in _stressBot.Next(_world)) _world.Submit(c); return; }
        if (_script.Count > 0 || _scriptUpTick >= 0) RunScript();
        foreach (var c in _input.Process(_world.TickCount, _world.Hero.Weapon))
        {
            var r = _world.Submit(c);
            if (c is MoveTo mt && r.Accepted) { _markX = mt.Target.X; _markZ = mt.Target.Z; _markTick = _world.TickCount; }
            if (_shotPrefix != null || Options.LogCommands) Console.WriteLine($"CMD t={_world.TickCount} {c} -> {(r.Accepted ? "ok" : "rejected: " + r.Reason)}");
        }
    }

    void PlayEvent(WorldEvent e)
    {
        if (e.Kind == EventKind.ChestOpened) _chestOpenedTick = _world.TickCount;
        if (e.Kind == EventKind.EntityDied && e.EntityId == _world.Hero.Id) _heroDeadTick = _world.TickCount;
    }

    // ---------------- picking ----------------

    WeaponKind? ButtonAt(int px, int py)
    {
        var (w, h) = ViewSize();
        for (int i = 0; i < HudLayout.ButtonCount; i++)
            if (HudLayout.ButtonRect(i, w, h, Options.Density, Options.SafeBottom).Contains(px, py)) return i == 0 ? WeaponKind.Melee : WeaponKind.Fireball;
        return null;
    }

    PickResult Pick(int px, int py)
    {
        var vm = View();
        var (ix, iy) = vm.ToInternal(px, py);
        var map = _world.Map;
        var (fx, fz, _) = Iso.ToWorldVisible(ix, iy, _cam.Ox, _cam.Oy, Ppu, (x, z) => map.InBounds(x, z) ? map.HeightAt(x, z) : 0f, 4f);
        var hit = HitTester.Pick(_hitBoxes, ix, iy, HudLayout.MinHitDp * Options.Density / vm.Scale);
        return hit.HasValue ? new PickResult(hit.Value.Kind, hit.Value.Id, fx, fz) : new PickResult(PickKind.Floor, -1, fx, fz);
    }

    /// <summary>Hit boxes in internal pixels for the living banshees and the closed chest, from the scene as just built.</summary>
    void BuildHitBoxes()
    {
        _hitBoxes.Clear();
        float bh = 1.8f * Ppu * Camera.Cos30;
        foreach (var e in _world.Entities)
        {
            if (e.Kind == EntityKind.Banshee && e.IsAlive)
            {
                var rp = RenderPos(e);
                var feet = ProjI(rp.X, rp.Y, rp.Z);
                _hitBoxes.Add(new HitBox(PickKind.Enemy, e.Id, feet.X - 0.45f * Ppu, feet.Y - bh, 0.9f * Ppu, bh));
            }
            else if (e.Kind == EntityKind.Chest && !e.Opened)
            {
                var c = ProjI(e.Pos.X, e.Pos.Y, e.Pos.Z);
                float h = 0.8f * Ppu * Camera.Cos30;
                _hitBoxes.Add(new HitBox(PickKind.Chest, e.Id, c.X - 0.5f * Ppu, c.Y - h, Ppu, h));
            }
        }
    }

    // ---------------- play script (desktop test aid) ----------------

    void ParseScript(string s)
    {
        foreach (var part in s.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var f = part.Split(',', 3);
            if (f.Length < 2) throw new ArgumentException("bad play-script entry: " + part);
            _script.Add((int.Parse(f[0], CultureInfo.InvariantCulture), f[1].Trim().ToLowerInvariant(), f.Length > 2 ? f[2].Trim() : ""));
        }
    }

    void RunScript()
    {
        int t = ShotClock;
        if (_scriptUpTick == t && _scriptPointerPx.HasValue) { Feed(PointerPhase.Up, _scriptPointerPx.Value.X, _scriptPointerPx.Value.Y); _scriptUpTick = -1; }
        foreach (var (tick, action, target) in _script)
        {
            if (tick != t) continue;
            var px = target.Length > 0 ? TargetToScreen(target) : _scriptPointerPx;
            if (px is null) { Console.WriteLine($"SCRIPT t={t} {action} {target}: target not found"); continue; }
            _scriptPointerPx = px;
            Console.WriteLine($"SCRIPT t={t} {action} {target} -> screen ({px.Value.X},{px.Value.Y})");
            switch (action)
            {
                case "tap": Feed(PointerPhase.Down, px.Value.X, px.Value.Y); _scriptUpTick = t + 1; break;
                case "down": Feed(PointerPhase.Down, px.Value.X, px.Value.Y); break;
                case "move": Feed(PointerPhase.Move, px.Value.X, px.Value.Y); break;
                case "up": Feed(PointerPhase.Up, px.Value.X, px.Value.Y); break;
                case "cancel": Feed(PointerPhase.Cancel, px.Value.X, px.Value.Y); break;
                default: throw new ArgumentException("unknown play-script action: " + action);
            }
        }
    }

    /// <summary>Project a script target (banshee, chest, floor@x,z, btn:sword, btn:fire) to physical screen pixels, the way a finger would touch it.</summary>
    (int X, int Y)? TargetToScreen(string target)
    {
        var (w, h) = ViewSize();
        if (target.StartsWith("btn:"))
        {
            var r = HudLayout.ButtonRect(target == "btn:sword" ? 0 : 1, w, h, Options.Density, Options.SafeBottom);
            return (r.CenterX, r.CenterY);
        }
        (float X, float Y) ip;
        if (target == "banshee" || target == "chest")
        {
            Entity? ent = null;
            foreach (var e in _world.Entities)
                if (target == "banshee" ? e.Kind == EntityKind.Banshee && e.IsAlive : e.Kind == EntityKind.Chest) { ent = e; break; }
            if (ent == null) return null;
            var rp = RenderPos(ent);
            ip = Proj(rp.X, rp.Y + (target == "banshee" ? 0.9f : 0.4f), rp.Z); // body centre
        }
        else if (target.StartsWith("floor@"))
        {
            var q = target.Substring(6).Split(',');
            ip = Proj(float.Parse(q[0], CultureInfo.InvariantCulture), 0, float.Parse(q[1], CultureInfo.InvariantCulture));
        }
        else throw new ArgumentException("unknown play-script target: " + target);
        var (px, py) = View().ToPhysical(ip.X + 0.5f, ip.Y + 0.5f);
        return ((int)MathF.Round(px), (int)MathF.Round(py));
    }

    // ---------------- overlay in internal pixels (after Overlays) ----------------

    void PlayOverlay(float tickF)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        float age = tickF - _markTick;
        if (age >= 0 && age < 15)
        {
            var col = new Color(255, 245, 190) * (1f - age / 15f);
            DrawFloorRing(_markX, _markZ, 0.3f + 0.35f * age / 15f, col);
        }
        if (_input.Aiming && _world.Hero.IsAlive) DrawAim();
        _spriteBatch.End();
    }

    void DrawDot(int x, int y, int size, Color c) => _spriteBatch.Draw(_pixel, new Rectangle(x - size / 2, y - size / 2, size, size), c);

    /// <summary>A ring on the floor: a circle of this radius in world units, seen in the isometric view.</summary>
    void DrawFloorRing(float wx, float wz, float r, Color c)
    {
        var o = Proj(wx, 0, wz);
        const int n = 32;
        for (int i = 0; i < n; i++)
        {
            float a = i * MathF.Tau / n;
            DrawDot((int)MathF.Round(o.X + MathF.Cos(a) * r * Ppu), (int)MathF.Round(o.Y + MathF.Sin(a) * r * Ppu * Camera.Sin30), 1, c);
        }
    }

    void DrawAim()
    {
        var pick = _input.AimPick;
        Entity? enemy = pick.Kind == PickKind.Enemy ? _world.Entities.FirstOrDefault(e => e.Id == pick.Id) : null;
        Vec3 target = enemy != null
            ? new Vec3(enemy.Pos.X, enemy.Pos.Y + GameConfig.BansheeAimHeight, enemy.Pos.Z)
            : new Vec3(pick.X, 0f, pick.Z);
        var res = _world.PreviewFireball(target);
        var h = _world.Hero.Pos;
        var from = new Vec3(h.X, GameConfig.FireballLaunchHeight, h.Z);
        float d = h.GroundDistanceTo(target);
        float apex = GameConfig.FireballApex(d);
        // dotted arc from the launch point to where it ends (a landing or the wall)
        (int X, int Y) last = (int.MinValue, int.MinValue);
        const int steps = 80;
        for (int i = 0; i <= steps; i++)
        {
            float s = res.S * i / steps;
            var p = ProjI(from.X + (target.X - from.X) * s, FireballTrace.HeightAt(from, target, apex, s), from.Z + (target.Z - from.Z) * s);
            if (i == 0 || MathF.Abs(p.X - last.X) + MathF.Abs(p.Y - last.Y) >= 6) { DrawDot(p.X, p.Y, 2, new Color(255, 235, 150)); last = p; }
        }
        if (res.Outcome == FireballOutcome.Landed)
        {
            DrawFloorRing(res.Impact.X, res.Impact.Z, GameConfig.FireballSplash, new Color(255, 250, 200));
            DrawFloorRing(res.Impact.X, res.Impact.Z, GameConfig.FireballSplash * 0.5f, new Color(255, 235, 140));
        }
        else
        {
            var c = ProjI(res.Impact.X, res.Impact.Y, res.Impact.Z);
            int arm = 5;
            for (int k = -arm; k <= arm; k++)
            {
                foreach (var (dx, dy) in new[] { (k, k), (k, -k) })
                {
                    DrawDot(c.X + dx, c.Y + dy, 4, Color.Black);
                }
            }
            for (int k = -arm; k <= arm; k++)
                foreach (var (dx, dy) in new[] { (k, k), (k, -k) })
                    DrawDot(c.X + dx, c.Y + dy, 2, new Color(255, 40, 40));
        }
    }
}
