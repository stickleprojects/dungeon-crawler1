using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Overlay;
using Game.Client.Runs;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Session;

namespace Playtest.Gates;

/// <summary>A living enemy that should be on screen, and how many pixels of the picture are different because it is there.</summary>
public readonly record struct Sighting(int Id, EntityKind Kind, float ScreenX, float ScreenY, int ChangedPixels);

/// <summary>
/// Finds what each enemy adds to the picture: the held game is drawn without it and with it, with no time passing, and the two are
/// compared. Both are drawn without the walls: the question is whether the enemy is drawn, not whether a wall covers it. It takes one
/// frame for each enemy on screen and two more, and leaves the whole frame, walls and all, as the last drawn.
/// </summary>
public static class Sightings
{
    /// <summary>A channel (of 255) must differ by more than this for a pixel to count: less cannot be seen.</summary>
    public const int ChannelStep = 8;

    /// <param name="density">Pixels per dp, for the HUD buttons.</param>
    public static IReadOnlyList<Sighting> Take(IHeldGame game, float density)
    {
        var (width, height) = (game.Picture.Width, game.Picture.Height);
        var facts = game.Facts;
        var expected = facts.Things.Where(thing => ShouldShow(thing, facts.Carried, width, height, density)).ToArray();
        if (expected.Length == 0) return [];
        var without = new List<HeldPicture>();
        foreach (var thing in expected)
        {
            without.Add(Draw(game, new HeldStep(OmitWalls: true, Omit: thing.Id)));
        }
        var whole = Draw(game, new HeldStep(OmitWalls: true));
        Draw(game, new HeldStep()); // the walls go back
        return expected.Select((thing, index) => new Sighting(thing.Id, thing.Kind, thing.ScreenX, thing.ScreenY, Changed(whole, without[index]))).ToArray();
    }

    static HeldPicture Draw(IHeldGame game, HeldStep step)
    {
        game.Frame(step with { Look = true, Still = true });
        return game.Picture;
    }

    /// <summary>A living enemy whose whole tap circle is inside the picture and whose middle is not under a HUD button.</summary>
    static bool ShouldShow(HeldThing thing, IReadOnlyList<WeaponKind> carried, int width, int height, float density)
    {
        if (!TypeTables.IsEnemy(thing.Kind) || !thing.Alive) return false;
        float x = thing.ScreenX, y = thing.ScreenY, r = thing.RadiusPx;
        if (x < r || y < r || x > width - r || y > height - r) return false;
        var buttons = HudLayout.ButtonWeapons.Where(carried.Contains).Select(weapon => HudLayout.ButtonRect(HudLayout.ButtonOf(weapon), width, height, density, 0))
            .Append(HudLayout.TorchButtonRect(width, height, density, 0));
        return !buttons.Any(button => button.Contains((int)x, (int)y));
    }

    static int Changed(HeldPicture whole, HeldPicture without)
    {
        int changed = 0;
        for (int i = 0; i < whole.Pixels.Length; i++)
        {
            if (Differs(whole.Pixels[i], without.Pixels[i])) changed++;
        }
        return changed;
    }

    static bool Differs(uint one, uint other) =>
        Math.Abs(PackedPixel.Red(one) - PackedPixel.Red(other)) > ChannelStep
        || Math.Abs(PackedPixel.Green(one) - PackedPixel.Green(other)) > ChannelStep
        || Math.Abs(PackedPixel.Blue(one) - PackedPixel.Blue(other)) > ChannelStep;
}
