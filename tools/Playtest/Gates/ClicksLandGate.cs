using System;
using System.Linq;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Core;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Session;

namespace Playtest.Gates;

/// <summary>
/// Fails when taps on something visible (a living enemy, a closed chest, a HUD button) have no effect several times running.
/// Where things are comes from the camera and the HUD layout, not from the game's own hit test, which is what is being checked.
/// Taps on nothing neither count nor forgive; only taps are judged (a held finger can aim for as long as it likes).
/// Where bodies overlap the screen does not say which one a finger is on, so an order for another body under the tap lands too: an
/// enemy for a tap on an enemy or a chest (an enemy beats a chest, as in the game), a chest only for a tap on a chest.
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
        // Once the hero has died or won, a tap restarts the game or does nothing; neither says anything about hit areas.
        if (before.Outcome != WorldOutcome.Playing) return null;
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
        // A weapon he does not carry has no button: a tap there is on whatever is behind.
        foreach (var weapon in HudLayout.ButtonWeapons.Where(facts.Carried.Contains))
        {
            if (HudLayout.ButtonRect(HudLayout.ButtonOf(weapon), picture.Width, picture.Height, density, 0).Contains(x, y))
                return new Target($"the {weapon} button", (_, after) => after.Weapon == weapon);
        }
        if (HudLayout.TorchButtonRect(picture.Width, picture.Height, density, 0).Contains(x, y))
            return new Target("the torch button", (before, after) => after.TorchLit != before.TorchLit);
        // An enemy beats a chest, as it does in the game.
        foreach (var thing in facts.Things.Where(thing => Visible(thing, x, y)).OrderByDescending(thing => TypeTables.IsEnemy(thing.Kind)))
        {
            var others = Overlapping(thing, x, y, facts);
            return new Target($"{thing.Kind} {thing.Id}", (before, after) => Reached(thing, after) || WalkedUp(thing, before, after) || ThrewAt(thing, before, after) || others.Any(other => Ordered(other, after)));
        }
        return null;
    }

    /// <summary>The other bodies under the tap that may rightly have taken it instead of <paramref name="target"/>.</summary>
    static HeldThing[] Overlapping(HeldThing target, int x, int y, HeldFacts facts) =>
        facts.Things.Where(other => other.Id != target.Id && other.Alive && !other.Opened && Covers(other, x, y)
            && (TypeTables.IsEnemy(other.Kind) || !TypeTables.IsEnemy(target.Kind))).ToArray();

    /// <summary>The body is as wide as the tap circle but has its own height.</summary>
    static bool Covers(HeldThing thing, int x, int y) => Math.Abs(x - thing.ScreenX) <= thing.RadiusPx && Math.Abs(y - thing.ScreenY) <= thing.HalfHeightPx;

    static bool Visible(HeldThing thing, int x, int y)
    {
        if (!thing.Alive || thing.Opened) return false;
        float dx = x - thing.ScreenX, dy = y - thing.ScreenY;
        return dx * dx + dy * dy <= thing.RadiusPx * thing.RadiusPx;
    }

    /// <summary>With the fire staff a tap on an enemy does not attack, unless it is over lava: the hero walks to it.</summary>
    static bool WalkedUp(HeldThing thing, HeldFacts before, HeldFacts after) =>
        before.Weapon == WeaponKind.Fireball && TypeTables.IsEnemy(thing.Kind) && after.Order == CommandOrder.Move;

    /// <summary>A cast started at once, the instant one or a tap on an enemy over lava, leaves no order: only the wait it started shows.</summary>
    static bool ThrewAt(HeldThing thing, HeldFacts before, HeldFacts after) =>
        before.Weapon == WeaponKind.Fireball && TypeTables.IsEnemy(thing.Kind) && after.HeroCooldown > before.HeroCooldown;

    /// <summary>The hero was ordered to it, or something already happened to it.</summary>
    static bool Reached(HeldThing thing, HeldFacts after) =>
        Ordered(thing, after) || after.Things.Any(now => now.Id == thing.Id && (now.Hp < thing.Hp || now.Opened));

    static bool Ordered(HeldThing thing, HeldFacts after)
    {
        bool rightOrder = TypeTables.IsEnemy(thing.Kind)
            ? after.Order is CommandOrder.Attack or CommandOrder.InstantCast
            : after.Order == CommandOrder.OpenChest;
        return rightOrder && after.OrderTargetId == thing.Id;
    }
}
