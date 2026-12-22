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
    /// <summary>--demo: keep the old scripted demo in the live window instead of playing.</summary>
    public static bool Demo;
    /// <summary>Env DC_LOG=1: print accepted and rejected commands in the live window too (trial aid).</summary>
    /// <summary>Trial aid: print commands and touch events (desktop DC_LOG=1; Android: intent extra --es log 1, read with adb logcat -s mono-stdout).</summary>
    public static bool LogCommands = Environment.GetEnvironmentVariable("DC_LOG") == "1";
    /// <summary>Pixels per dp (Android: Resources.DisplayMetrics.Density; desktop --density). Sizes in dp are multiplied by it.</summary>
    public static float Density = 1f;
    /// <summary>--play-script "tick,action,target;...": drives the pointer from a list in screenshot mode (see Program.cs).</summary>
    public static string? PlayScript;
    /// <summary>--window w,h: backbuffer size (default 1024 x a whole multiple of the internal height).</summary>
    public static Point? WindowSize;
    /// <summary>Android: pixels the HUD keeps clear of the camera cutout and system bars (0 on desktop).</summary>
    public static int SafeLeft, SafeTop, SafeRight, SafeBottom;

    bool UseDemoScript => TuneMode || Demo || (_shotPrefix != null && PlayScript == null);
    bool Playing => !UseDemoScript;

    PlayInput _input = null!;
    readonly List<HitBox> _boxes = new();
    readonly List<(int Tick, string Action, string Target)> _script = new();
    (int X, int Y)? _scriptPx;
    int _scriptUpTick = -1;
    float _markX, _markZ; int _markTick = -1000;
    /// <summary>Screenshot clock: world ticks plus the ticks of earlier worlds, so a play script and --ticks keep counting across a restart.</summary>
    int _clockOffset;
    int ShotClock => _world.TickCount + _clockOffset;
    int _heroDeadTick = -1, _chestOpenedTick = -1000;
    int _touchId = -1; int _lastTx, _lastTy;
    readonly List<(string Name, string Line)> _log = new();

    // layout in dp
    const float ButtonDp = 56f, ButtonGapDp = 8f, ButtonBottomDp = 12f, MinHitDp = 48f;

    void InitPlay()
    {
        _input = new PlayInput(ButtonAt, Pick);
        if (_shotPrefix == null) TouchPanel.EnableMouseTouchPoint = true;
        if (PlayScript != null) ParseScript(PlayScript);
    }

    void RestartPlay()
    {
        _clockOffset += _world.TickCount;
        _world = NewWorld(); _anim = new Anim(_sheets); _impacts.Clear(); _prevPos.Clear(); _acc = 0;
        _input = new PlayInput(ButtonAt, Pick);
        _heroDeadTick = -1; _chestOpenedTick = -1000; _markTick = -1000; _touchId = -1;
    }

    (int W, int H) ViewSize()
    {
        if (_shotPrefix != null) return (_w * _scale, TargetH * _scale);
        var pp = GraphicsDevice.PresentationParameters;
        return (pp.BackBufferWidth, pp.BackBufferHeight);
    }

    ViewMap View() { var (w, h) = ViewSize(); return new ViewMap(w, h, _w, TargetH, _shiftX, _shiftY, Margin); }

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
        if (mine is null) { Feed(PointerPhase.Cancel, _lastTx, _lastTy); _touchId = -1; return; } // the finger vanished without a real Up
        var m = mine.Value;
        _lastTx = (int)m.Position.X; _lastTy = (int)m.Position.Y;
        switch (m.State)
        {
            case TouchLocationState.Pressed: Feed(PointerPhase.Down, _lastTx, _lastTy); break;
            case TouchLocationState.Moved: Feed(PointerPhase.Move, _lastTx, _lastTy); break;
            case TouchLocationState.Released: Feed(PointerPhase.Up, _lastTx, _lastTy); _touchId = -1; break;
            default: Feed(PointerPhase.Cancel, _lastTx, _lastTy); _touchId = -1; break; // Invalid: the touch was cancelled
        }
    }

    bool _mouseDown;
    /// <summary>Focus lost (or similar): drop any press in progress without firing anything.</summary>
    void CancelPointer()
    {
        if (_touchId >= 0 || _mouseDown) _input.OnPointer(PointerPhase.Cancel, _lastTx, _lastTy);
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
        if (LogCommands && phase != PointerPhase.Move) { var (vw, vh) = ViewSize(); Console.WriteLine($"PTR {phase} at {x},{y} view {vw}x{vh} density {Density}"); }
        _input.OnPointer(phase, x, y);
    }

    bool HeroDead => !_world.Hero.IsAlive;

    void PlayTick()
    {
        if (StressMode) { foreach (var c in _bot.Next(_world)) _world.Submit(c); return; }
        if (_script.Count > 0 || _scriptUpTick >= 0) RunScript();
        foreach (var c in _input.Process(_world.TickCount, _world.Hero.Weapon))
        {
            var r = _world.Submit(c);
            if (c is MoveTo mt && r.Accepted) { _markX = mt.Target.X; _markZ = mt.Target.Z; _markTick = _world.TickCount; }
            if (_shotPrefix != null || LogCommands) Console.WriteLine($"CMD t={_world.TickCount} {c} -> {(r.Accepted ? "ok" : "rejected: " + r.Reason)}");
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
        var r = ButtonRects(w, h);
        for (int i = 0; i < r.Length; i++) if (r[i].Contains(px, py)) return i == 0 ? WeaponKind.Melee : WeaponKind.Fireball;
        return null;
    }

    PickResult Pick(int px, int py)
    {
        var vm = View();
        var (ix, iy) = vm.ToInternal(px, py);
        var map = _world.Map;
        var (fx, fz, _) = Iso.ToWorldVisible(ix, iy, _ox, _oy, _ppu, (x, z) => map.InBounds(x, z) ? map.HeightAt(x, z) : 0f, 4f);
        var hit = HitTester.Pick(_boxes, ix, iy, MinHitDp * Density / vm.Scale);
        return hit is { } h ? new PickResult(h.Kind, h.Id, fx, fz) : new PickResult(PickKind.Floor, -1, fx, fz);
    }

    /// <summary>Hit boxes in internal pixels for the living banshees and the closed chest, from the scene as just built.</summary>
    void BuildHitBoxes()
    {
        _boxes.Clear();
        float bh = 1.8f * _ppu * Cos30;
        foreach (var e in _world.Entities)
        {
            if (e.Kind == EntityKind.Banshee && e.IsAlive)
            {
                var rp = RenderPos(e);
                var feet = ProjI(rp.X, rp.Y, rp.Z);
                _boxes.Add(new HitBox(PickKind.Enemy, e.Id, feet.X - 0.45f * _ppu, feet.Y - bh, 0.9f * _ppu, bh));
            }
            else if (e.Kind == EntityKind.Chest && !e.Opened)
            {
                var c = ProjI(e.Pos.X, e.Pos.Y, e.Pos.Z);
                float h = 0.8f * _ppu * Cos30;
                _boxes.Add(new HitBox(PickKind.Chest, e.Id, c.X - 0.5f * _ppu, c.Y - h, _ppu, h));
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
        if (_scriptUpTick == t && _scriptPx is { } up) { Feed(PointerPhase.Up, up.X, up.Y); _scriptUpTick = -1; }
        foreach (var (tick, action, target) in _script)
        {
            if (tick != t) continue;
            var px = target.Length > 0 ? TargetToScreen(target) : _scriptPx;
            if (px is null) { Console.WriteLine($"SCRIPT t={t} {action} {target}: target not found"); continue; }
            _scriptPx = px;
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
            var r = ButtonRects(w, h)[target == "btn:sword" ? 0 : 1];
            return (r.Center.X, r.Center.Y);
        }
        Vector2 ip;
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
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        float age = tickF - _markTick;
        if (age >= 0 && age < 15)
        {
            var col = new Color(255, 245, 190) * (1f - age / 15f);
            Ring(_markX, _markZ, 0.3f + 0.35f * age / 15f, col);
        }
        if (_input.Aiming && _world.Hero.IsAlive) DrawAim();
        _sb.End();
    }

    void Dot(int x, int y, int size, Color c) => _sb.Draw(_pixel, new Rectangle(x - size / 2, y - size / 2, size, size), c);

    /// <summary>A ring on the floor: a circle of this radius in world units, seen in the isometric view.</summary>
    void Ring(float wx, float wz, float r, Color c)
    {
        var o = Proj(wx, 0, wz);
        const int n = 32;
        for (int i = 0; i < n; i++)
        {
            float a = i * MathF.Tau / n;
            Dot((int)MathF.Round(o.X + MathF.Cos(a) * r * _ppu), (int)MathF.Round(o.Y + MathF.Sin(a) * r * _ppu * Sin30), 1, c);
        }
    }

    void DrawAim()
    {
        var pick = _input.AimPick;
        Vec3 target = pick.Kind == PickKind.Enemy && _world.Entities.FirstOrDefault(e => e.Id == pick.Id) is { } en
            ? new Vec3(en.Pos.X, en.Pos.Y + GameConfig.BansheeAimHeight, en.Pos.Z)
            : new Vec3(pick.X, 0f, pick.Z);
        var res = _world.PreviewFireball(target);
        var h = _world.Hero.Pos;
        var from = new Vec3(h.X, GameConfig.FireballLaunchHeight, h.Z);
        float d = h.GroundDistanceTo(target);
        float apex = GameConfig.FireballApex(d);
        // dotted arc from the launch point to where it ends (a landing or the wall)
        Point last = new(int.MinValue, int.MinValue);
        const int steps = 80;
        for (int i = 0; i <= steps; i++)
        {
            float s = res.S * i / steps;
            var p = ProjI(from.X + (target.X - from.X) * s, FireballTrace.HeightAt(from, target, apex, s), from.Z + (target.Z - from.Z) * s);
            if (i == 0 || MathF.Abs(p.X - last.X) + MathF.Abs(p.Y - last.Y) >= 6) { Dot(p.X, p.Y, 2, new Color(255, 235, 150)); last = p; }
        }
        if (res.Outcome == FireballOutcome.Landed)
        {
            Ring(res.Impact.X, res.Impact.Z, GameConfig.FireballSplash, new Color(255, 250, 200));
            Ring(res.Impact.X, res.Impact.Z, GameConfig.FireballSplash * 0.5f, new Color(255, 235, 140));
        }
        else
        {
            var c = ProjI(res.Impact.X, res.Impact.Y, res.Impact.Z);
            int arm = 5;
            for (int k = -arm; k <= arm; k++)
            {
                foreach (var (dx, dy) in new[] { (k, k), (k, -k) })
                {
                    Dot(c.X + dx, c.Y + dy, 4, Color.Black);
                }
            }
            for (int k = -arm; k <= arm; k++)
                foreach (var (dx, dy) in new[] { (k, k), (k, -k) })
                    Dot(c.X + dx, c.Y + dy, 2, new Color(255, 40, 40));
        }
    }

    // ---------------- HUD at physical resolution ----------------

    Rectangle[] ButtonRects(int bw, int bh)
    {
        int s = (int)MathF.Round(ButtonDp * Density), gap = (int)MathF.Round(ButtonGapDp * Density), bot = (int)MathF.Round(ButtonBottomDp * Density);
        int total = s * 2 + gap, x0 = (bw - total) / 2, y = bh - SafeBottom - bot - s;
        return new[] { new Rectangle(x0, y, s, s), new Rectangle(x0 + s + gap, y, s, s) };
    }

    static readonly string[] SwordIcon =
    {
        "..........##",
        ".........###",
        "........###.",
        ".......###..",
        "......###...",
        ".....###....",
        ".o..###.....",
        "..o###......",
        "..ooo.......",
        ".oo.oo......",
        "oo...o......",
        "o...........",
    };
    static readonly string[] FireballIcon =
    {
        "........o...",
        ".......##o..",
        "......###...",
        "....#.###o..",
        "...#######..",
        "..###oo####.",
        ".####ooo###.",
        ".###ooooo##.",
        ".###ooooo##.",
        ".####ooo###.",
        "..#########.",
        "....####....",
    };

    void Icon(string[] bmp, Rectangle box, Color main, Color second)
    {
        int sc = Math.Max(1, (box.Width - 8) / 12);
        int x0 = box.X + (box.Width - 12 * sc) / 2, y0 = box.Y + (box.Height - 12 * sc) / 2;
        for (int r = 0; r < 12; r++)
            for (int c = 0; c < 12; c++)
            {
                char ch = bmp[r][c];
                if (ch == '.') continue;
                _sb.Draw(_pixel, new Rectangle(x0 + c * sc, y0 + r * sc, sc, sc), ch == '#' ? main : second);
            }
    }

    void Text(string s, int x, int y, int scale, Color col)
    {
        PixelFont.Draw(_sb, _pixel, s, x + scale, y + scale, scale, Color.Black);
        PixelFont.Draw(_sb, _pixel, s, x, y, scale, col);
    }

    static int TextW(string s, int scale) => s.Length * PixelFont.W * scale;

    void Bar(Rectangle r, float frac, Color fill)
    {
        _sb.Draw(_pixel, new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), new Color(0, 0, 0, 200));
        _sb.Draw(_pixel, r, new Color(50, 20, 20));
        _sb.Draw(_pixel, new Rectangle(r.X, r.Y, (int)MathF.Round(r.Width * Math.Clamp(frac, 0f, 1f)), r.Height), fill);
    }

    /// <summary>Weapon buttons, HP bars and banners, drawn on the target (the backbuffer or a screenshot) at its own size.</summary>
    void DrawHud(int bw, int bh)
    {
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        int fs = Math.Max(2, (int)MathF.Round(Density * 1.3f));
        int pad = (int)MathF.Round(8 * Density), barW = (int)MathF.Round(120 * Density), barH = (int)MathF.Round(10 * Density);
        // weapon buttons
        var rects = ButtonRects(bw, bh);
        for (int i = 0; i < 2; i++)
        {
            bool sel = (_world.Hero.Weapon == WeaponKind.Melee) == (i == 0);
            var r = rects[i];
            _sb.Draw(_pixel, r, new Color(15, 12, 20, 200));
            int bd = Math.Max(2, (int)MathF.Round(2 * Density));
            var bc = sel ? new Color(255, 230, 120) : new Color(110, 100, 110);
            _sb.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, bd), bc); _sb.Draw(_pixel, new Rectangle(r.X, r.Bottom - bd, r.Width, bd), bc);
            _sb.Draw(_pixel, new Rectangle(r.X, r.Y, bd, r.Height), bc); _sb.Draw(_pixel, new Rectangle(r.Right - bd, r.Y, bd, r.Height), bc);
            if (i == 0) Icon(SwordIcon, r, new Color(215, 225, 240), new Color(160, 100, 50));
            else Icon(FireballIcon, r, new Color(255, 140, 30), new Color(255, 235, 150));
            if (!sel) _sb.Draw(_pixel, r, new Color(0, 0, 0, 90));
        }
        // hero HP top left
        var hero = _world.Hero;
        Bar(new Rectangle(pad + SafeLeft, pad + SafeTop, barW, barH), hero.MaxHp > 0 ? (float)hero.Hp / hero.MaxHp : 0, new Color(200, 40, 40));
        Text($"HP {Math.Max(0, hero.Hp)}/{hero.MaxHp}", pad + SafeLeft, pad + SafeTop + barH + pad / 2, fs, Color.White);
        // first living banshee top right
        foreach (var e in _world.Entities)
            if (e.Kind == EntityKind.Banshee && e.IsAlive)
            {
                Bar(new Rectangle(bw - SafeRight - pad - barW, pad + SafeTop, barW, barH), (float)e.Hp / e.MaxHp, new Color(150, 120, 230));
                string t = $"BANSHEE {e.Hp}/{e.MaxHp}";
                Text(t, bw - SafeRight - pad - TextW(t, fs), pad + SafeTop + barH + pad / 2, fs, Color.White);
                break;
            }
        if (_world.TickCount - _chestOpenedTick < 90)
        {
            string t = "CHEST OPENED";
            Text(t, (bw - TextW(t, fs)) / 2, pad, fs, new Color(255, 230, 120));
        }
        if (HeroDead)
        {
            string t = "YOU DIED - TAP TO RESTART";
            int bs = Math.Max(1, Math.Min(fs * 2, (int)(bw * 0.9f) / (t.Length * PixelFont.W)));
            int ty = bh / 3, padB = bs * 4;
            _sb.Draw(_pixel, new Rectangle(0, ty - padB, bw, PixelFont.H * bs + padB * 2), new Color(0, 0, 0, 190));
            Text(t, (bw - TextW(t, bs)) / 2, ty, bs, new Color(255, 90, 70));
        }
        _sb.End();
    }
}
