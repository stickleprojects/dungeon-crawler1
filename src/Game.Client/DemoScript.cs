using System.Collections.Generic;
using Game.Core;

namespace Game.Client;

/// <summary>The fixed room, and the fixed command list that the demo and the screenshot mode play on the real Core world.</summary>
public static class DemoScript
{
    public const int HeroId = 0, ChestId = 1, BansheeId = 2;

    public static World CreateWorld() => new(new WorldSetup(
        TileMap.FromRows(
            "HHHHHHHHHHHHHH",
            "H............m",
            "H............m",
            "H............m",
            "H............m",
            "H............m",
            "H............m",
            "H...lllll....m",
            "H............m",
            "H............m",
            "mmmmmmmmmmmmmm"),
        Seed: 7,
        HeroStart: new Vec3(5.5f, 0, 4.5f),
        Banshees: new[] { new Vec3(7.4f, 0, 2.9f) },
        Chest: new Vec3(1.8f, 0, 7.0f)));

    /// <summary>Commands to submit when the world is at this tick (before the tick runs).</summary>
    public static IEnumerable<Command> CommandsAt(int tick)
    {
        switch (tick)
        {
            case 0: yield return new SelectWeapon(WeaponKind.Fireball); yield return new Attack(BansheeId); break;
            case 46: yield return new Attack(BansheeId); break;
            case 100: yield return new MoveTo(new Vec3(3.5f, 0, 5.5f)); break;
            case 140: yield return new SelectWeapon(WeaponKind.Melee); yield return new OpenChest(ChestId); break;
        }
    }

    /// <summary>Ticks at which the screenshot mode saves an image.</summary>
    public static readonly int[] ShotTicks = { 0, 8, 14, 18, 22, 30, 46, 54, 62, 70, 100, 115, 150, 200 };
}
