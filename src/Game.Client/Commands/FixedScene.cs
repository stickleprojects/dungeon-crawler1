using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Client.Commands;

/// <summary>The command list that --screenshot and --tune play on the real Core world (the reference look is judged on it).</summary>
public static class FixedScene
{
    /// <summary>
    /// Commands to submit when the world is at this tick (before the tick runs). The script acts on the first enemy and the first
    /// chest of the world, however many the map has; a command for a kind the map has none of is left out.
    /// </summary>
    public static IEnumerable<Command> CommandsAt(int tick, World world)
    {
        switch (tick)
        {
            case 0:
                yield return new SelectWeapon(WeaponKind.Fireball);
                if (FirstEnemyId(world) is EntityId firstTarget) yield return new Attack(firstTarget);
                break;
            case 46:
                if (FirstEnemyId(world) is EntityId secondTarget) yield return new Attack(secondTarget);
                break;
            default:
                var (walkTicks, chestTick) = Schedule(world.Balance.Hero.Speed);
                for (int i = 0; i < walkTicks.Length; i++)
                    if (walkTicks[i] == tick) yield return new MoveTo(WalkRoute[i]);
                if (tick == chestTick)
                {
                    yield return new SelectWeapon(WeaponKind.Melee);
                    if (FirstId(world, EntityKind.Chest) is EntityId chest) yield return new OpenChest(chest);
                }
                break;
        }
    }

    static EntityId? FirstId(World world, EntityKind kind) => world.Entities.FirstOrDefault(entity => entity.Kind == kind)?.Id;

    static EntityId? FirstEnemyId(World world) => world.Entities.FirstOrDefault(entity => entity.IsEnemy)?.Id;

    // After the enemy is dead the hero walks a loop of open floor tiles (about 8 s), then goes to the chest.
    // Tick 100 is the first leg and is unchanged from before. Each next leg starts when the straight walk
    // (the hero's speed) plus a short margin has finished; the route stays clear of the low wall (z 7..8, x 4..9).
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

    /// <summary>The tick each leg of the walk starts, and the tick the hero goes to the chest, for a hero of this speed.</summary>
    static (int[] WalkTicks, int ChestTick) Schedule(float heroSpeed)
    {
        var ticks = new int[WalkRoute.Length];
        var from = new Vec3(5.5f, 0, 4.5f);
        int t = 100;
        for (int i = 0; i < ticks.Length; i++)
        {
            ticks[i] = t;
            float dx = WalkRoute[i].X - from.X, dz = WalkRoute[i].Z - from.Z;
            t += (int)System.MathF.Ceiling(System.MathF.Sqrt(dx * dx + dz * dz) / heroSpeed * GameConfig.TickRate) + 3;
            from = WalkRoute[i];
        }
        return (ticks, t);
    }

    /// <summary>Ticks at which the screenshot mode saves an image.</summary>
    public static readonly int[] ShotTicks = { 0, 8, 14, 18, 22, 30, 46, 54, 62, 70, 100, 115, 130, 150, 170, 190, 210, 230, 250, 275, 300, 330, 370 };
}
