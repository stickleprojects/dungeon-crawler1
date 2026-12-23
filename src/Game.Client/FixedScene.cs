using System.Collections.Generic;
using Game.Core;

namespace Game.Client;

/// <summary>The fixed scene: the room, and the fixed command list that --screenshot and --tune play on the real Core world (the reference look is judged on it).</summary>
public static class FixedScene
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
            default:
                for (int i = 0; i < WalkTicks.Length; i++)
                    if (WalkTicks[i] == tick) yield return new MoveTo(WalkRoute[i]);
                if (tick == ChestTick) { yield return new SelectWeapon(WeaponKind.Melee); yield return new OpenChest(ChestId); }
                break;
        }
    }

    // After the banshee is dead the hero walks a loop of open floor tiles (about 8 s), then goes to the chest.
    // Tick 100 is the first leg and is unchanged from before. Each next leg starts when the straight walk
    // (HeroSpeed tiles per second) plus a short margin has finished; the route stays clear of the low wall (z 7..8, x 4..9).
    static readonly Vec3[] WalkRoute =
    {
        new(3.5f, 0, 5.5f),   // as before
        new(3.5f, 0, 2.5f),   // north, away from the camera
        new(7.5f, 0, 2.5f),   // east
        new(10.5f, 0, 5.5f),  // diagonal south-east, towards the camera
        new(10.5f, 0, 8.5f),  // south, towards the camera
        new(2.5f, 0, 8.5f),   // west along the front
        new(5.5f, 0, 5.5f),   // diagonal north-east
    };
    static readonly int[] WalkTicks = BuildSchedule(out ChestTick);
    static int ChestTick;

    static int[] BuildSchedule(out int chestTick)
    {
        var ticks = new int[WalkRoute.Length];
        var from = new Vec3(5.5f, 0, 4.5f);
        int t = 100;
        for (int i = 0; i < ticks.Length; i++)
        {
            ticks[i] = t;
            float dx = WalkRoute[i].X - from.X, dz = WalkRoute[i].Z - from.Z;
            t += (int)System.MathF.Ceiling(System.MathF.Sqrt(dx * dx + dz * dz) / GameConfig.HeroSpeed * GameConfig.TickRate) + 3;
            from = WalkRoute[i];
        }
        chestTick = t;
        return ticks;
    }

    /// <summary>Ticks at which the screenshot mode saves an image.</summary>
    public static readonly int[] ShotTicks = { 0, 8, 14, 18, 22, 30, 46, 54, 62, 70, 100, 115, 130, 150, 170, 190, 210, 230, 250, 275, 300, 330, 370 };
}
