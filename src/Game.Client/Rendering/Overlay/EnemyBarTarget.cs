using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Rendering.Overlay;

/// <summary>
/// Which enemy the health bar at the top right names: one the hero is fighting or is near, and no other, so the bar never
/// tells of a monster rooms away. A disguised one is no enemy (<see cref="Entity.IsEnemy"/>), so it is never named.
/// </summary>
internal static class EnemyBarTarget
{
    /// <summary>
    /// "Near": within this many units on the ground with no wall between. It is the longest range at which a type notices the
    /// hero (the Cinder Shade, 7), so none can be attacking him unnamed. Smaller hides an attacker; larger names one not yet met.
    /// </summary>
    internal const float NearRange = 7f;

    /// <summary>
    /// "Fighting": hurt within this many ticks (3 s), however far off it is, so a fireball from long range names its target.
    /// Smaller makes the bar blink between blows; larger keeps naming one the hero has left.
    /// </summary>
    internal const int FightTicks = 3 * GameConfig.TickRate;

    /// <summary>
    /// Of the living enemies he fights or is near: the one hurt last; of those never hurt, the nearest. Null when there is none.
    /// By index, not LINQ or foreach, which would allocate on every frame.
    /// </summary>
    public static Entity? Pick(World world)
    {
        var from = world.Hero.Pos;
        Entity? shown = null;
        float shownDistance = 0f;
        for (int i = 0; i < world.Entities.Count; i++)
        {
            var e = world.Entities[i];
            if (!e.IsEnemy || !e.IsAlive) continue;
            float distance = from.GroundDistanceTo(e.Pos);
            if (!Fighting(world, e) && !Near(world, e, distance)) continue;
            if (shown != null && !Outranks(e, distance, shown, shownDistance)) continue;
            shown = e;
            shownDistance = distance;
        }
        return shown;
    }

    static bool Fighting(World world, Entity e) => e.LastHitTick >= 0 && world.TickCount - e.LastHitTick <= FightTicks;

    static bool Near(World world, Entity e, float distance) =>
        distance <= NearRange && world.Map.LineClear(world.Hero.Pos.X, world.Hero.Pos.Z, e.Pos.X, e.Pos.Z);

    static bool Outranks(Entity e, float distance, Entity shown, float shownDistance) =>
        e.LastHitTick > shown.LastHitTick || (e.LastHitTick == shown.LastHitTick && distance < shownDistance);
}
