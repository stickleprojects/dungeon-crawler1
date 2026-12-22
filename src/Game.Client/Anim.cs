using System;
using System.Collections.Generic;
using Game.Core;
using Microsoft.Xna.Framework;

namespace Game.Client;

/// <summary>Chooses the sprite frame for each entity from Core state and events. Time is in ticks, so screenshots are deterministic.</summary>
public sealed class Anim
{
    float TicksPerFrame => GameConfig.TickRate / _sheets.Fps;
    readonly Sheets _sheets;
    readonly Dictionary<int, (string Name, int Start)> _action = new();
    readonly Dictionary<int, int> _died = new();

    public Anim(Sheets sheets) { _sheets = sheets; }

    public void OnEvent(WorldEvent e, World w)
    {
        switch (e.Kind)
        {
            case EventKind.MeleeSwing: _action[e.EntityId] = ("attack", e.Tick); break;
            case EventKind.FireballLaunched: _action[e.EntityId] = ("cast", e.Tick); break;
            case EventKind.BansheeAttack: _action[e.EntityId] = ("cast", e.Tick); break;
            case EventKind.EntityDied: _died[e.EntityId] = e.Tick; break;
        }
    }

    /// <summary>The scene direction (0..7, 45 degrees each, 0 faces the viewer) for a map-space direction.</summary>
    public static int DirIndex(float mapDx, float mapDz)
    {
        float sx = (mapDx - mapDz) * 0.70710678f, sz = (mapDx + mapDz) * 0.70710678f;
        float a = MathF.Atan2(sx, sz) * 180f / MathF.PI;
        if (a < 0) a += 360f;
        return (int)MathF.Round(a / 45f) % 8;
    }

    public (Sheet, Rectangle) Frame(Entity e, World w, float tickF)
    {
        int dir = DirIndex(MathF.Sin(e.Facing), MathF.Cos(e.Facing));
        var set = e.Kind == EntityKind.Hero ? _sheets.Hero : _sheets.Banshee;
        string baseName = e.Kind == EntityKind.Hero ? (e.IsMoving ? "walk" : "idle") : "float";
        string name = baseName; float start = 0;

        bool dead = !e.IsAlive;
        if (dead)
        {
            name = "die"; start = _died.TryGetValue(e.Id, out var d) ? d : e.LastHitTick;
        }
        else if (e.LastHitTick >= 0 && tickF - e.LastHitTick < set["hit"].Frames * TicksPerFrame)
        {
            name = "hit"; start = e.LastHitTick;
        }
        else if (_action.TryGetValue(e.Id, out var a) && set.TryGetValue(a.Name, out var sh) && tickF - a.Start < sh.Frames * TicksPerFrame)
        {
            name = a.Name; start = a.Start;
        }
        var sheet = set[name];
        int fi = (int)MathF.Floor((tickF - start) / TicksPerFrame);
        if (_sheets.Loops[name]) fi = ((fi % sheet.Frames) + sheet.Frames) % sheet.Frames;
        else fi = Math.Clamp(fi, 0, sheet.Frames - 1);
        return (sheet, sheet.Frame(dir, fi));
    }
}
