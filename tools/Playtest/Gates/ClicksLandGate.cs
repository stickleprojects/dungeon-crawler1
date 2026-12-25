using System;
using System.Linq;
using Game.Client.Input;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Playtest.Gates;

/// <summary>
/// Fails when taps on something visible (a living enemy, a closed chest, a HUD button) have no effect several times running.
/// Where things are comes from the camera and the HUD layout, not from the game's own hit test, which is what is being checked.
/// Taps on nothing neither count nor forgive; only taps are judged (a held finger can aim for as long as it likes).
/// </summary>
/// <param name="density">Pixels per dp, for the HUD buttons.</param>
public sealed class ClicksLandGate(float density) : IGate
{
    public const string Name = "clicksLand";
    /// <summary>Taps running that may miss before the run stops: one miss can be honest (no path to the enemy), three are not.</summary>
    public const int MissLimit = 3;

    int _misses;

    public GateFailure? Check(Turn turn)
    {
        if (turn.Input is not PlayerInput.Pointer { Action: ScriptAction.Tap } tap) return null;
        var before = turn.AtPress ?? throw new InvalidOperationException("a tap without the facts of its press");
        // A dead hero's tap restarts the game or does nothing; neither says anything about hit areas.
        if (!before.HeroAlive) return null;
        var target = TargetAt(tap.X, tap.Y, before, turn.Picture);
        if (target == null) return null;
        _misses = target.Value.Landed(before, turn.After) ? 0 : _misses + 1;
        return _misses < MissLimit
            ? null
            : new GateFailure(Name, "clicks on visible things are doing nothing", $"{_misses} taps running had no effect, the last at {tap.X},{tap.Y} on {target.Value.What} at tick {before.Tick}");
    }

    readonly record struct Target(string What, Func<HeldFacts, HeldFacts, bool> Landed);

    Target? TargetAt(int x, int y, HeldFacts facts, HeldPicture picture)
    {
        foreach (var weapon in HudLayout.ButtonWeapons)
        {
            if (HudLayout.ButtonRect(HudLayout.ButtonOf(weapon), picture.Width, picture.Height, density, 0).Contains(x, y))
                return new Target($"the {weapon} button", (_, after) => after.Weapon == weapon);
        }
        if (HudLayout.TorchButtonRect(picture.Width, picture.Height, density, 0).Contains(x, y))
            return new Target("the torch button", (before, after) => after.TorchLit != before.TorchLit);
        // An enemy beats a chest, as it does in the game.
        foreach (var thing in facts.Things.Where(thing => Visible(thing, x, y)).OrderByDescending(thing => thing.Kind == EntityKind.Banshee))
        {
            return new Target($"{thing.Kind} {thing.Id}", (_, after) => Reached(thing, after));
        }
        return null;
    }

    static bool Visible(HeldThing thing, int x, int y)
    {
        if (!thing.Alive || thing.Opened) return false;
        float dx = x - thing.ScreenX, dy = y - thing.ScreenY;
        return dx * dx + dy * dy <= thing.RadiusPx * thing.RadiusPx;
    }

    /// <summary>The hero was ordered to it, or something already happened to it.</summary>
    static bool Reached(HeldThing thing, HeldFacts after)
    {
        var order = thing.Kind == EntityKind.Banshee ? Game.Core.Entities.CommandOrder.Attack : Game.Core.Entities.CommandOrder.OpenChest;
        if (after.Order == order && after.OrderTargetId == thing.Id) return true;
        return after.Things.Any(now => now.Id == thing.Id && (now.Hp < thing.Hp || now.Opened));
    }
}
