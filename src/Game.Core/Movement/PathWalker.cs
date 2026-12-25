using System.Collections.Generic;

namespace Game.Core.Movement;

/// <summary>The path something walks: its waypoints, how far along it is, the tile it leads to and when to plan it again.</summary>
public sealed class PathWalker
{
    /// <summary>A goal no tile has, so that the next plan is always due.</summary>
    const int NoGoal = int.MinValue;

    List<Vec3> _path = new();
    int _goalX = NoGoal, _goalZ = NoGoal;
    int _replanIn;

    /// <summary>How many waypoints it has passed.</summary>
    public int Index { get; private set; }
    public int Count => _path.Count;
    public bool IsMoving => Index < _path.Count;
    /// <summary>The waypoint it is walking to; only while <see cref="IsMoving"/>.</summary>
    public Vec3 Next => _path[Index];

    /// <summary>Walks these waypoints from the first; they lead to the goal tile.</summary>
    public void Follow(List<Vec3> waypoints, int goalX, int goalZ)
    {
        _path = waypoints;
        Index = 0;
        (_goalX, _goalZ) = (goalX, goalZ);
    }

    /// <summary>No path leads to this goal tile: stand, and remember the goal so as not to search again at once.</summary>
    public void FailToReach(int goalX, int goalZ) => Follow(new List<Vec3>(), goalX, goalZ);

    /// <summary>Stand where it is, with no goal.</summary>
    public void Stop() => Follow(new List<Vec3>(), NoGoal, NoGoal);

    public void Advance() => Index++;

    /// <summary>Goes back to an earlier waypoint, for a step that is taken back.</summary>
    public void RewindTo(int index) => Index = index;

    /// <summary>
    /// Call once for each tick that needs a path: counts the wait down and says whether to plan one now. It is due when the goal tile has
    /// changed, or the wait is over and it has stopped (or, with <paramref name="whileMoving"/>, even if it has not).
    /// </summary>
    public bool IsPlanDue(int goalX, int goalZ, bool whileMoving)
    {
        bool newGoal = _goalX != goalX || _goalZ != goalZ;
        if (_replanIn > 0) _replanIn--;
        return newGoal || (_replanIn == 0 && (whileMoving || !IsMoving));
    }

    /// <summary>Starts the wait before the next regular plan.</summary>
    public void WaitToReplan(int ticks) => _replanIn = ticks;

    /// <summary>Makes a regular plan due at once.</summary>
    public void ReplanNow() => _replanIn = 0;

    /// <summary>How far it is from <paramref name="from"/> along the waypoints it has left.</summary>
    public float LengthLeft(Vec3 from)
    {
        float length = 0f;
        for (int i = Index; i < _path.Count; i++)
        {
            length += from.GroundDistanceTo(_path[i]);
            from = _path[i];
        }
        return length;
    }
}
