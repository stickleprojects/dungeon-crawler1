using System;
using Game.Client.Cameras;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;

namespace Game.Client.Rendering;

/// <summary>
/// Which walls are seen through in a frame: those drawn in front of, and overlapping on screen, a living enemy, a closed chest (a
/// disguised enemy is one), an item on the floor, or floor within the fire staff's range of the hero. A tap passes through them, as through
/// the walls faded round the hero, which the draw list adds. Pure: the world goes in, a set of wall tiles comes out; it draws nothing and
/// changes nothing in the world.
/// </summary>
/// <remarks>
/// The test is made on the picture's plane, whatever the zoom: across is x - z and depth is x + z. A wall tile covers across
/// <c>x - z ± 1</c>, and in depth its diamond, stretched back by <see cref="DepthPerHeightUnit"/> for each unit of its height.
/// Only the few tiles that could cover a thing are asked about, so the cost does not grow with the map.
/// </remarks>
public sealed class SeeThroughWalls
{
    /// <summary>How far back over the floor (in x + z) one unit of height reaches in the picture; it follows the camera's projection.</summary>
    public const float DepthPerHeightUnit = Camera.Cos30 / (Camera.Inv2 * Camera.Sin30);

    /// <summary>Half of a tile's width and of its depth on the picture's plane.</summary>
    const float TileHalfSpan = 1f;

    // The box of an item on the floor (a potion flask), in world units; a larger one thins walls that hide nothing of it.
    const float PickupHalfWidthUnits = 0.25f;
    const float PickupHeightUnits = 0.4f;

    readonly WorldSession _session;
    bool[] _hiding = Array.Empty<bool>();
    bool[] _roundHero = Array.Empty<bool>();
    TileMap _map = null!; // set by Choose

    public SeeThroughWalls(WorldSession session) => _session = session;

    /// <summary>Chooses anew for the frame: forgets the last choice, the walls faded round the hero too.</summary>
    /// <param name="alpha">The interpolation alpha, for where things are drawn.</param>
    public void Choose(float alpha)
    {
        var world = _session.World;
        Forget(world.Map);
        var entities = world.Entities;
        for (int i = 0; i < entities.Count; i++) LookFor(entities[i], alpha);
        var pickups = world.Pickups;
        for (int i = 0; i < pickups.Count; i++)
        {
            var at = pickups[i].Pos;
            Uncover(at, PickupHalfWidthUnits, PickupHeightUnits, at.X + at.Z + DrawOrder.Pickup);
        }
        UncoverFloorInReach(alpha);
    }

    /// <summary>True for a wall that hides something: it is drawn faded all over.</summary>
    public bool Hides(int x, int z) => _map != null && _map.InBounds(x, z) && _hiding[IndexOf(x, z)];

    /// <summary>A wall faded round the hero only: a tap passes through it too.</summary>
    public void AddFadedRoundHero(int x, int z) => _roundHero[IndexOf(x, z)] = true;

    /// <summary>True for a wall a tap, a hold or an aim passes through.</summary>
    public bool Contains(int x, int z) => _map != null && _map.InBounds(x, z) && (_hiding[IndexOf(x, z)] || _roundHero[IndexOf(x, z)]);

    int IndexOf(int x, int z) => z * _map.Width + x;

    void Forget(TileMap map)
    {
        _map = map;
        int tiles = map.Width * map.Depth;
        if (_hiding.Length != tiles)
        {
            _hiding = new bool[tiles];
            _roundHero = new bool[tiles];
            return;
        }
        Array.Clear(_hiding);
        Array.Clear(_roundHero);
    }

    void LookFor(Entity entity, float alpha)
    {
        if (entity.LooksLikeClosedChest)
        {
            var at = entity.Pos;
            Uncover(at, ChestShape.HalfWidthUnits, ChestShape.HeightUnits, at.X + at.Z + DrawOrder.Standing);
        }
        else if (entity.IsEnemy && entity.IsAlive)
        {
            var at = _session.RenderPos(entity, alpha);
            var look = CharacterLooks.Of(entity.Kind);
            Uncover(at, look.BodyHalfWidthUnits, look.BodyHeightUnits, at.X + at.Z + DrawOrder.Standing);
        }
    }

    void UncoverFloorInReach(float alpha)
    {
        float reach = _session.World.Balance.Fireball.Range;
        var hero = _session.RenderPos(_session.World.Hero, alpha);
        int firstX = Math.Max(0, (int)MathF.Floor(hero.X - reach));
        int firstZ = Math.Max(0, (int)MathF.Floor(hero.Z - reach));
        int lastX = Math.Min(_map.Width - 1, (int)MathF.Floor(hero.X + reach));
        int lastZ = Math.Min(_map.Depth - 1, (int)MathF.Floor(hero.Z + reach));
        for (int z = firstZ; z <= lastZ; z++)
        {
            for (int x = firstX; x <= lastX; x++)
            {
                var centre = new Vec3(x + SceneMetrics.TileCentreUnits, 0f, z + SceneMetrics.TileCentreUnits);
                // A floor tile is judged by its centre: a sliver of it behind a wall does not thin the wall.
                if (_map.IsFloor(x, z) && hero.GroundDistanceTo(centre) <= reach) Uncover(centre, 0f, 0f, centre.X + centre.Z);
            }
        }
    }

    /// <summary>Marks each wall drawn in front of an upright box that overlaps it in the picture. A box of no size is a point.</summary>
    /// <param name="at">Where it stands; Y lifts it off the floor.</param>
    /// <param name="orderKey">Its draw order: only a wall with a greater key is drawn in front of it.</param>
    void Uncover(Vec3 at, float halfWidthUnits, float heightUnits, float orderKey)
    {
        float across = at.X - at.Z;
        float halfAcross = halfWidthUnits / Camera.Inv2;
        float bottom = at.X + at.Z - DepthPerHeightUnit * at.Y;
        float top = bottom - DepthPerHeightUnit * heightUnits;
        // A wall tile at (x, z) has its centre at across x - z and depth x + z + 1; s is x + z, d is x - z.
        int firstS = (int)MathF.Floor(top - 2f * TileHalfSpan);
        int lastS = (int)MathF.Ceiling(bottom + DepthPerHeightUnit * SceneMetrics.MaxWallHeightUnits);
        int firstD = (int)MathF.Ceiling(across - halfAcross - TileHalfSpan);
        int lastD = (int)MathF.Floor(across + halfAcross + TileHalfSpan);
        for (int s = firstS; s <= lastS; s++)
        {
            if (s + DrawOrder.Wall <= orderKey) continue;
            for (int d = firstD; d <= lastD; d++)
            {
                if (((s + d) & 1) != 0) continue; // no tile there: x + z and x - z are both odd or both even
                int x = (s + d) / 2, z = (s - d) / 2;
                if (!_map.InBounds(x, z) || _map.IsFloor(x, z)) continue;
                // The diamond is deepest straight ahead and a point at its sides; the range of d keeps the box no further aside than that.
                float spread = TileHalfSpan - Math.Max(0f, MathF.Abs(across - d) - halfAcross);
                float centre = s + TileHalfSpan;
                if (bottom > centre - spread - DepthPerHeightUnit * _map.HeightAt(x, z) && top < centre + spread) _hiding[IndexOf(x, z)] = true;
            }
        }
    }
}
