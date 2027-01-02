using Game.Core.Entities;
using System;
using System.Linq;
using Game.Client.Rendering.Overlay;
using Game.Core;
using Playtest.Session;

namespace Playtest.Journey;

/// <summary>Which screen pixel a finger must touch for a command.</summary>
public static class TouchPoints
{
    /// <summary>A finger does not land nearer the screen's edge than this; less and a point is hard to hit on a real screen.</summary>
    const int EdgeMarginPixels = 8;
    /// <summary>The share of the way from the hero that is given up at each try to bring a point into reach.</summary>
    const float ReachRetryStepFraction = 0.05f;

    public static (int X, int Y) PixelFor(Command command, IPlayableGame game) => command switch
    {
        MoveTo move => NearestUsableTowardHero(game.FloorPointScreenPixel(move.Target), game, at => IsPixelOnStandableFloor(at, game)),
        Attack { TargetId: EntityId id } => NearestUsableTowardHero(EnemyOrChestCentre(id.Value, game), game),
        Attack { TargetPoint: Vec3 point } => NearestUsableTowardHero(game.FloorPointScreenPixel(point), game),
        InstantCast cast => NearestUsableTowardHero(EnemyOrChestCentre(cast.TargetId.Value, game), game),
        OpenChest open => NearestUsableTowardHero(EnemyOrChestCentre(open.ChestId.Value, game), game),
        SelectWeapon select => CentreOf(WeaponButtonRectangle(HudLayout.ButtonOf(select.Weapon), game)),
        ToggleTorch => CentreOf(HudLayout.TorchButtonRect(game.ScreenSize.Width, game.ScreenSize.Height, game.Density, safeBottom: 0)),
        _ => throw new ArgumentOutOfRangeException(nameof(command), command, "no touch gives this command"),
    };

    static (int X, int Y) EnemyOrChestCentre(int id, IPlayableGame game)
    {
        var thing = game.Facts.Things.FirstOrDefault(candidate => candidate.Id == id);
        if (thing.Id != id) throw new ArgumentOutOfRangeException(nameof(id), id, "no such enemy or chest");
        return ((int)thing.ScreenX, (int)thing.ScreenY);
    }

    /// <summary>A point off the screen, or under a HUD button, is brought towards the hero until a finger can touch the scene there.</summary>
    /// <param name="isWanted">What more the point must be, besides one a finger can touch.</param>
    static (int X, int Y) NearestUsableTowardHero((int X, int Y) point, IPlayableGame game, Func<(int X, int Y), bool>? isWanted = null)
    {
        var hero = game.FloorPointScreenPixel(game.World.Hero.Pos);
        for (float share = 1f; share > 0f; share -= ReachRetryStepFraction)
        {
            var at = (X: hero.X + (int)((point.X - hero.X) * share), Y: hero.Y + (int)((point.Y - hero.Y) * share));
            if (IsUsable(at, game) && (isWanted == null || isWanted(at))) return at;
        }
        return hero;
    }

    /// <summary>A tap there picks floor the hero can stand on, not a wall in front of it.</summary>
    static bool IsPixelOnStandableFloor((int X, int Y) at, IPlayableGame game) =>
        game.FloorPointAtPixel(at.X, at.Y) is Vec3 picked && game.World.HeroCanEnter(picked);

    static bool IsUsable((int X, int Y) at, IPlayableGame game)
    {
        var (width, height) = game.ScreenSize;
        if (at.X < EdgeMarginPixels || at.Y < EdgeMarginPixels || at.X >= width - EdgeMarginPixels || at.Y >= height - EdgeMarginPixels) return false;
        for (int button = 0; button < HudLayout.ButtonCount; button++)
        {
            if (game.World.HeroControl.Carries(HudLayout.ButtonWeapons[button]) && WeaponButtonRectangle(button, game).Contains(at.X, at.Y)) return false;
        }
        return !HudLayout.TorchButtonRect(width, height, game.Density, safeBottom: 0).Contains(at.X, at.Y);
    }

    static PxRect WeaponButtonRectangle(int button, IPlayableGame game) => HudLayout.ButtonRect(button, game.ScreenSize.Width, game.ScreenSize.Height, game.Density, safeBottom: 0);

    static (int X, int Y) CentreOf(PxRect rect) => (rect.CenterX, rect.CenterY);
}
