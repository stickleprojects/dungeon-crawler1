using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core;
using Game.Client.Maps;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Looks;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Client.Diagnostics.Frames;

namespace Game.Client.Diagnostics.Stress;

// Milestone 5: the stress run. Pure logic only (no MonoGame types, no wall-clock), so it is unit tested in tests/Game.Client.Tests.
// GameShell uses these when started with a stress spec (intent extra stress=<lights>:<enemies>, desktop --stress L:E).

/// <summary>How many moving lights and enemies a stress run uses.</summary>
public readonly record struct StressSpec(int Lights, int Enemies)
{
    /// <summary>The shader's light array size (Lit.fx) and the most enemies the stress room is sized for; a bigger spec is clamped.</summary>
    public const int MaxLights = LightBuffer.Capacity, MaxEnemies = 60;

    /// <summary>The spec a launch option asks for; text that is not one throws, naming the option.</summary>
    public static StressSpec Parse(string property, string text) =>
        TryParse(text, out var spec) ? spec : throw new InputFormatException(property, $"'{text}' is not lights:enemies");

    /// <summary>"8:30" gives 8 lights and 30 enemies. Lights are clamped to the shader's 8, enemies to 60.</summary>
    public static bool TryParse(string? s, out StressSpec spec)
    {
        spec = default;
        var parts = s?.Split(':');
        if (parts == null || parts.Length != 2) return false;
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int lights)) return false;
        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int enemies)) return false;
        spec = new StressSpec(Math.Min(lights, MaxLights), Math.Min(enemies, MaxEnemies));
        return true;
    }
}

/// <summary>
/// The stress room, loaded from `stress-room.tmj` (see <see cref="Rooms.StressMap"/>): the walls, the hero start, the chests and the
/// bot's patrol points (`patrol_point` objects, in file order). The spec supplies the number of enemies and the seeded ring places them.
/// </summary>
public sealed class StressWorld
{
    public const ulong Seed = 11;
    /// <summary>The enemy type a stress run is loaded with.</summary>
    const EntityKind Enemy = EntityKind.Banshee;

    // Enemy ring round the hero, in tiles. A ring that is too small for the count is widened by RingGrowthTiles after every FullRingAttempts tries.
    const float RingInnerTiles = 2.5f;
    const float RingStartOuterTiles = 6.5f;
    const float RingGrowthTiles = 1f;
    const int FullRingAttempts = 400;
    const float MinSpawnDistanceToHeroTiles = 2.4f;
    const int AngleSteps = 3600;      // angle resolution of the seeded ring, so the draw is an integer from the Rng
    const int DistanceSteps = 1000;   // the same for the distance

    /// <param name="level">The loaded stress room.</param>
    public StressWorld(Level level) => Level = level;

    public Level Level { get; }

    /// <summary>The characters a stress run shows: they come from its spec, not from what the room's map allows.</summary>
    public LevelLooks Looks => LevelLooks.For([Enemy], nameof(StressSpec), Level.FileName);

    public TileMap Map => Level.Map;
    public Vec3 HeroStart => Level.PositionOf(MapObjectTypes.HeroStart);
    public IReadOnlyList<Vec3> ChestPositions => Level.ObjectsOfType(MapObjectTypes.Chest).Select(o => o.Pos).ToList();
    /// <summary>Open floor the hero walks round, in the order of the map file.</summary>
    public IReadOnlyList<Vec3> Patrol => Level.ObjectsOfType(MapObjectTypes.PatrolPoint).Select(o => o.Pos).ToList();

    /// <summary>Enemy start points: unique floor tiles in a ring 2.5 to 6.5 tiles round the hero (wider if that is full), repeatable from the seed.</summary>
    public static List<Vec3> Spawns(TileMap map, Vec3 hero, IEnumerable<Vec3> chests, int count, ulong seed)
    {
        var rng = new Rng(seed);
        var usedTiles = chests.Select(chest => (chest.TileX, chest.TileZ)).ToHashSet(); // nobody spawns on a chest
        var result = new List<Vec3>();
        float outerTiles = RingStartOuterTiles;
        int attempts = 0;
        while (result.Count < count)
        {
            if (++attempts % FullRingAttempts == 0) outerTiles += RingGrowthTiles;
            float angle = rng.NextInt(0, AngleSteps) / (float)AngleSteps * MathF.PI * 2f;
            float distance = RingInnerTiles + rng.NextInt(0, DistanceSteps) / (float)DistanceSteps * (outerTiles - RingInnerTiles);
            float x = hero.X + DeterministicMath.Cos(angle) * distance;
            float z = hero.Z + DeterministicMath.Sin(angle) * distance;
            int tileX = (int)MathF.Floor(x);
            int tileZ = (int)MathF.Floor(z);
            if (!map.IsFloor(tileX, tileZ) || map.TerrainAt(tileX, tileZ) != TerrainType.Open || !usedTiles.Add((tileX, tileZ))) continue;
            var spawn = TileMap.CentreOf(tileX, tileZ);
            if (spawn.GroundDistanceTo(hero) < MinSpawnDistanceToHeroTiles)
            {
                usedTiles.Remove((tileX, tileZ));
                continue;
            }
            result.Add(spawn);
        }
        return result;
    }

    /// <summary>Every enemy of the spec, whatever the balance's spawn chance: the spec is the load that is measured.</summary>
    public World Create(StressSpec spec, Balance balance, ulong seed = Seed)
    {
        var setup = Level.Setup(seed, balance);
        var world = new World(setup with { Enemies = Spawns(setup.Map, setup.HeroStart, setup.Chests, spec.Enemies, seed).Select(pos => new EnemyPlacement(Enemy, pos)).ToList() });
        world.Immortal = true;
        return world;
    }
}

/// <summary>Plays the hero in a stress run: a fixed loop (patrol, fireball at the nearest, melee the nearest). Same world, same commands.</summary>
public sealed class StressBot
{
    // One loop of CycleTicks: ticks 0..119 walk, 120..179 fireball, 180..269 melee.
    const int CycleTicks = 270;
    internal const int FireballStartTick = 120;
    internal const int MeleeStartTick = 180;
    /// <summary>The patrol sets a new target at least this often, so a hero who stopped is sent on.</summary>
    const int RepatrolTicks = 60;
    /// <summary>"Long ago": the first patrol command is never held back by the repatrol interval.</summary>
    const int LongAgoTick = -1000;
    int _patrolLeg;
    int _lastPatrolTick = LongAgoTick;
    readonly IReadOnlyList<Vec3> _patrolPoints;

    /// <param name="patrolPoints">Open floor to walk round, in order (<see cref="StressWorld.Patrol"/>); at least one.</param>
    public StressBot(IReadOnlyList<Vec3> patrolPoints)
    {
        if (patrolPoints.Count == 0) throw new ArgumentException("the stress bot needs at least one patrol point", nameof(patrolPoints));
        _patrolPoints = patrolPoints;
    }

    public IEnumerable<Command> Next(World world)
    {
        int tick = world.TickCount;
        int tickInCycle = tick % CycleTicks;
        bool enemiesAlive = world.Entities.Any(e => e.IsEnemy && e.IsAlive);
        if (!enemiesAlive || tickInCycle < FireballStartTick)
        {
            bool dueAgain = tick - _lastPatrolTick >= RepatrolTicks;
            bool cycleStart = tickInCycle == 0 && tick > 0;
            if (dueAgain || cycleStart)
            {
                _lastPatrolTick = tick;
                yield return new MoveTo(_patrolPoints[_patrolLeg++ % _patrolPoints.Count]);
            }
            yield break;
        }
        // One cast is one ball, so the fireball part asks again when the fire staff's wait is over, if that part has not ended.
        int secondCastTick = FireballStartTick + world.Balance.Fireball.CooldownTicks;
        bool secondCast = tickInCycle == secondCastTick && secondCastTick < MeleeStartTick;
        if (tickInCycle == FireballStartTick || secondCast || tickInCycle == MeleeStartTick)
        {
            yield return new SelectWeapon(tickInCycle == MeleeStartTick ? WeaponKind.Melee : WeaponKind.Fireball);
            var target = world.Entities.Where(e => e.IsEnemy && e.IsAlive)
                .OrderBy(e => e.Pos.GroundDistanceTo(world.Hero.Pos)).ThenBy(e => e.Id).First();
            yield return new Attack(target.Id);
            _lastPatrolTick = tick;
        }
    }
}

/// <summary>Moving point lights for the stress run: each circles the centre (the hero) at its own radius, speed and height.</summary>
public static class StressLights
{
    public const float MaxRadius = 4.5f;

    // Orbit shape: radii spread over MinRadius..MinRadius + RadiusSpread (units), speed in rad/s (alternating direction), height in units.
    // RadiusSlots and RadiusStride spread the lights over the radii without two neighbours sharing one.
    const float MinRadius = 1.5f;
    const float RadiusSpread = 3.0f;
    const int RadiusStride = 5;
    const int RadiusSlots = 8;
    const float BaseSpeed = 0.35f;
    const float SpeedStep = 0.06f;
    const float BaseHeight = 1.5f;
    const float HeightSwing = 0.6f;
    const float HeightRate = 0.8f;
    const float HeightPhaseStep = 1.3f;

    /// <summary>Scene-independent world position (x, height, z) of light <paramref name="index"/> of <paramref name="count"/> at <paramref name="seconds"/>.</summary>
    public static (float X, float Y, float Z) Position(int index, int count, float cx, float cz, float seconds)
    {
        float phase = MathF.PI * 2f * index / Math.Max(1, count);
        float radius = MinRadius + RadiusSpread * ((index * RadiusStride) % RadiusSlots) / (RadiusSlots - 1);
        float speed = (index % 2 == 0 ? 1f : -1f) * (BaseSpeed + SpeedStep * index);
        float angle = phase + speed * seconds;
        float height = BaseHeight + HeightSwing * MathF.Sin(seconds * HeightRate + index * HeightPhaseStep);
        return (cx + MathF.Cos(angle) * radius, height, cz + MathF.Sin(angle) * radius);
    }

    // 0.35 x the first stress set: 8 stacked lights whited the hero out; a torch is (3.2, 1.6, 0.65).
    static readonly (float, float, float)[] _colours =
    {
        (1.05f, 0.63f, 0.28f), (0.32f, 0.63f, 1.05f), (1.05f, 0.32f, 0.56f), (0.42f, 1.05f, 0.42f),
        (1.05f, 0.84f, 0.35f), (0.63f, 0.42f, 1.05f), (1.05f, 0.42f, 0.21f), (0.42f, 0.91f, 0.91f),
    };

    public static (float R, float G, float B) Colour(int index) => _colours[index % _colours.Length];
}

/// <summary>Which room and balance a stress run used, as key=value pairs for the summary line, computed from the loaded map so old and new runs are never confused when the room changes.</summary>
public static class StressInfo
{
    /// <summary>`map=FILE mapWidth=W mapDepth=D wallTiles=N objects=type:count,... mapHash=16 hex digits`. No spaces inside a value (tools/phone-stress.sh splits on spaces).</summary>
    public static string MapKeys(string file, LoadedMap map) => string.Format(CultureInfo.InvariantCulture,
        "map={0} mapWidth={1} mapDepth={2} wallTiles={3} objects={4} mapHash={5:x16}",
        file, map.Map.Width, map.Map.Depth, map.WallTileCount,
        string.Join(",", map.ObjectCounts().Select(kv => kv.Key + ":" + kv.Value)), map.ContentHash());

    /// <summary>`balanceHash=16 hex digits`: results with the same value were played with the same numbers.</summary>
    public static string BalanceKey(ulong balanceHash) => string.Format(CultureInfo.InvariantCulture, "balanceHash={0:x16}", balanceHash);

    /// <summary>`balanceHash=... difficulty=medium seed=N`: what, beside the map, a run must share with another to be compared with it.</summary>
    public static string RunKeys(World world) => RunKeys(world.Balance.Hash, world.Balance.Difficulty, world.Seed);

    public static string RunKeys(ulong balanceHash, Difficulty difficulty, ulong seed) => string.Format(CultureInfo.InvariantCulture,
        "{0} difficulty={1} seed={2}", BalanceKey(balanceHash), difficulty.Name(), seed);
}

public sealed record RunResult(int Frames, double AvgMs, double WorstMs, double P50Ms, double P95Ms, double P99Ms,
    int Over16_7, int Over20, int Over33, double DrawCpuAvg, double DrawCpuWorst, double TickAvg, double TickWorst, double SceneAvg)
{
    /// <summary>One log line of key=value pairs, for tools/phone-stress.sh to parse.</summary>
    public string Line(string extra) => string.Format(CultureInfo.InvariantCulture,
        "STRESS_SUMMARY frames={0} avg={1:F2} worst={2:F2} p50={3:F2} p95={4:F2} p99={5:F2} over16_7={6} over20={7} over33={8} drawCpuAvg={9:F2} drawCpuWorst={10:F2} tickAvg={11:F2} tickWorst={12:F2} sceneAvg={13:F2} {14}",
        Frames, AvgMs, WorstMs, P50Ms, P95Ms, P99Ms, Over16_7, Over20, Over33, DrawCpuAvg, DrawCpuWorst, TickAvg, TickWorst, SceneAvg, extra);
}

/// <summary>Collects one run's frames (interval, Draw CPU time, tick CPU time, scene-build CPU time, all in ms) and summarises them.</summary>
public sealed class RunSummary
{
    readonly List<double> _ms = new(), _draw = new(), _tick = new(), _scene = new();

    public int Count => _ms.Count;

    public void Add(double frameMs, double drawCpuMs, double tickMs, double sceneMs)
    {
        _ms.Add(frameMs); _draw.Add(drawCpuMs); _tick.Add(tickMs); _scene.Add(sceneMs);
    }

    const double Median = 0.5, P95 = 0.95, P99 = 0.99;
    /// <summary>A dropped frame at 60 Hz (1000 / 60 = 16.67 ms, rounded down so a frame on time is not counted).</summary>
    const double OverSixtyHertzFrameMs = 16.7;

    /// <summary>Nearest-rank percentile of an ascending list.</summary>
    static double Percentile(List<double> sorted, double fraction) => sorted.Count == 0 ? 0 : sorted[Math.Max(0, (int)Math.Ceiling(fraction * sorted.Count) - 1)];

    public RunResult Compute()
    {
        int frames = _ms.Count;
        if (frames == 0) return new RunResult(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var sorted = _ms.OrderBy(ms => ms).ToList();
        return new RunResult(frames, _ms.Average(), sorted[^1], Percentile(sorted, Median), Percentile(sorted, P95), Percentile(sorted, P99),
            _ms.Count(ms => ms > OverSixtyHertzFrameMs), _ms.Count(ms => ms > FrameStats.SlowFrameMs), _ms.Count(ms => ms > FrameStats.VerySlowFrameMs),
            _draw.Average(), _draw.Max(), _tick.Average(), _tick.Max(), _scene.Average());
    }
}
