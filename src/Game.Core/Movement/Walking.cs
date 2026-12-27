using System.Linq;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Movement;

/// <summary>Takes something along a path: plans it, keeps it up to date and steps along it.</summary>
internal sealed class Walking(WorldState state, Footing footing)
{
    /// <summary>The hero walks towards a moving or fixed target.</summary>
    public void Chase(Entity e, Vec3 target)
    {
        if (Plan(e, target)) Follow(e, state.Balance.Hero.Speed);
    }

    /// <summary>Re-plans the path when due (the target's tile changed, or the interval passed). False if there is no path.</summary>
    public bool Plan(Entity e, Vec3 target)
    {
        int gx = target.TileX, gz = target.TileZ;
        var walker = WorldState.WalkerOf(e);
        if (!walker.IsPlanDue(gx, gz, whileMoving: e.IsEnemy)) return true;
        var p = Pathfinder.FindPath(footing.GroundOf(e.Kind), (e.Pos.TileX, e.Pos.TileZ), (gx, gz));
        walker.WaitToReplan(GameConfig.RepathInterval);
        if (!p.Found)
        {
            walker.FailToReach(gx, gz);
            if (e.Control != null) e.DropOrder();
            return false;
        }
        walker.Follow(p.Waypoints.ToList(), gx, gz);
        return true;
    }

    public void Follow(Entity e, float speed)
    {
        var walker = WorldState.WalkerOf(e);
        float step = footing.StepOf(e, speed);
        while (walker.IsMoving && step > 0f)
        {
            var wp = walker.Next;
            var target = new Vec3(wp.X, e.Pos.Y, wp.Z);
            float d = e.Pos.GroundDistanceTo(target);
            e.Face(target);
            if (d <= step)
            {
                e.PlaceAt(target); step -= d; walker.Advance();
            }
            else
            {
                float k = step / d;
                e.PlaceAt(new Vec3(e.Pos.X + (target.X - e.Pos.X) * k, e.Pos.Y, e.Pos.Z + (target.Z - e.Pos.Z) * k));
                step = 0f;
            }
        }
    }
}
