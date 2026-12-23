using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core;

namespace Game.Client;

// Milestone 5: the stress run. Pure logic only (no MonoGame types, no wall-clock), so it is unit tested in tests/Game.Client.Tests.
// LookGame uses these when started with a stress spec (intent extra stress=<lights>:<enemies>, desktop --stress L:E).

/// <summary>How many moving lights and enemies a stress run uses.</summary>
public readonly record struct StressSpec(int Lights, int Enemies)
{
    public const int MaxLights = 8, MaxEnemies = 60;

    /// <summary>"8:30" gives 8 lights and 30 enemies. Lights are clamped to the shader's 8, enemies to 60.</summary>
    public static bool TryParse(string? s, out StressSpec spec)
    {
        spec = default;
        var p = s?.Split(':');
        if (p is not { Length: 2 }) return false;
        if (!int.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out int l)) return false;
        if (!int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out int e)) return false;
        spec = new StressSpec(Math.Min(l, MaxLights), Math.Min(e, MaxEnemies));
        return true;
    }
}

/// <summary>The purpose-made stress room: 30 by 30 tiles, high wall border, pillars every 6 tiles and a few low walls.</summary>
public static class StressWorld
{
    public const int Size = 30;
    public static readonly Vec3 HeroStart = new(14.5f, 0f, 14.5f);
    public const ulong Seed = 11;
    /// <summary>The one chest (Core's WorldSetup takes at most one): 3 tiles north of the hero start, in the enemy ring so it is in view, off the patrol line.</summary>
    public static readonly Vec3 ChestPos = new(14.5f, 0f, 11.5f);

    /// <summary>The room; <paramref name="size"/> (at least 30) only makes it bigger: the start, patrol and chest stay where they are, so a larger map isolates the per-tile cost.</summary>
    public static TileMap CreateMap(int size = Size)
    {
        size = Math.Max(Size, size);
        var h = new float[size * size];
        for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                bool border = x == 0 || z == 0 || x == size - 1 || z == size - 1;
                bool pillar = x % 6 == 3 && z % 6 == 3 && !(Math.Abs(x - 14) <= 1 && Math.Abs(z - 14) <= 1);
                bool low = z == 18 && x >= 10 && x <= 13 || x == 20 && z >= 10 && z <= 12;
                h[z * size + x] = border ? 3f : pillar ? 2f : low ? 1f : 0f;
            }
        return new TileMap(size, size, h);
    }

    /// <summary>Open floor the hero walks round, about 8 to 13 tiles apart.</summary>
    public static readonly Vec3[] Patrol =
    {
        new(7.5f, 0, 7.5f), new(12.5f, 0, 4.5f), new(22.5f, 0, 7.5f), new(25.5f, 0, 14.5f), new(22.5f, 0, 22.5f),
        new(14.5f, 0, 25.5f), new(7.5f, 0, 22.5f), new(4.5f, 0, 14.5f), new(14.5f, 0, 14.5f),
    };

    /// <summary>Enemy start points: unique floor tiles in a ring 2.5 to 6.5 tiles round the hero (wider if that is full), repeatable from the seed.</summary>
    public static List<Vec3> Spawns(TileMap map, Vec3 hero, int count, ulong seed)
    {
        var rng = new Rng(seed);
        var used = new HashSet<(int, int)> { ((int)ChestPos.X, (int)ChestPos.Z) }; // nobody spawns on the chest
        var result = new List<Vec3>();
        float outer = 6.5f;
        int attempts = 0;
        while (result.Count < count)
        {
            if (++attempts % 400 == 0) outer += 1f; // ring full: widen
            float ang = rng.NextInt(0, 3600) / 3600f * MathF.PI * 2f;
            float r = 2.5f + rng.NextInt(0, 1000) / 1000f * (outer - 2.5f);
            float x = hero.X + MathF.Cos(ang) * r, z = hero.Z + MathF.Sin(ang) * r;
            int tx = (int)MathF.Floor(x), tz = (int)MathF.Floor(z);
            if (!map.IsFloor(tx, tz) || !used.Add((tx, tz))) continue;
            var p = new Vec3(tx + 0.5f, 0f, tz + 0.5f);
            if (p.GroundDistanceTo(hero) < 2.4f) { used.Remove((tx, tz)); continue; }
            result.Add(p);
        }
        return result;
    }

    public static World Create(StressSpec spec, int size = Size)
    {
        var map = CreateMap(size);
        var w = new World(new WorldSetup(map, Seed, HeroStart, Spawns(map, HeroStart, spec.Enemies, Seed), ChestPos));
        w.Immortal = true;
        return w;
    }
}

/// <summary>Plays the hero in a stress run: a fixed loop (patrol, fireball at the nearest, melee the nearest). Same world, same commands.</summary>
public sealed class StressBot
{
    const int Cycle = 270, Walk = 120, Fire = 180; // ticks: 0..119 walk, 120..179 fireball, 180..269 melee
    int _leg;
    int _lastPatrolTick = -1000;

    public IEnumerable<Command> Next(World w)
    {
        int t = w.TickCount, phase = t % Cycle;
        bool enemies = w.Entities.Any(e => e.Kind == EntityKind.Banshee && e.IsAlive);
        if (!enemies || phase < Walk)
        {
            if (t - _lastPatrolTick >= 60 || (phase == 0 && t > 0))
            {
                _lastPatrolTick = t;
                yield return new MoveTo(StressWorld.Patrol[_leg++ % StressWorld.Patrol.Length]);
            }
            yield break;
        }
        if (phase == Walk || phase == Fire)
        {
            yield return new SelectWeapon(phase == Walk ? WeaponKind.Fireball : WeaponKind.Melee);
            var target = w.Entities.Where(e => e.Kind == EntityKind.Banshee && e.IsAlive)
                .OrderBy(e => e.Pos.GroundDistanceTo(w.Hero.Pos)).ThenBy(e => e.Id).First();
            yield return new Attack(target.Id);
            _lastPatrolTick = t;
        }
    }
}

/// <summary>Moving point lights for the stress run: each circles the centre (the hero) at its own radius, speed and height.</summary>
public static class StressLights
{
    public const float MaxRadius = 4.5f;

    /// <summary>Scene-independent world position (x, height, z) of light <paramref name="index"/> of <paramref name="count"/> at <paramref name="seconds"/>.</summary>
    public static (float X, float Y, float Z) Position(int index, int count, float cx, float cz, float seconds)
    {
        float phase = MathF.PI * 2f * index / Math.Max(1, count);
        float radius = 1.5f + 3.0f * ((index * 5) % 8) / 7f;           // 1.5 .. 4.5, spread over the lights
        float speed = (index % 2 == 0 ? 1f : -1f) * (0.35f + 0.06f * index); // rad/s, alternate directions
        float a = phase + speed * seconds;
        float y = 1.5f + 0.6f * MathF.Sin(seconds * 0.8f + index * 1.3f);
        return (cx + MathF.Cos(a) * radius, y, cz + MathF.Sin(a) * radius);
    }

    static readonly (float, float, float)[] Cols =
    {
        (1.05f, 0.63f, 0.28f), (0.32f, 0.63f, 1.05f), (1.05f, 0.32f, 0.56f), (0.42f, 1.05f, 0.42f),
        (1.05f, 0.84f, 0.35f), (0.63f, 0.42f, 1.05f), (1.05f, 0.42f, 0.21f), (0.42f, 0.91f, 0.91f), // 0.35 x the first stress set: 8 stacked lights whited the hero out; a torch is (3.2, 1.6, 0.65)
    };
    public static (float R, float G, float B) Colour(int index) => Cols[index % Cols.Length];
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

    static double Pct(List<double> sorted, double p) => sorted.Count == 0 ? 0 : sorted[Math.Max(0, (int)Math.Ceiling(p * sorted.Count) - 1)];

    public RunResult Compute()
    {
        int n = _ms.Count;
        if (n == 0) return new RunResult(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var s = _ms.OrderBy(x => x).ToList();
        return new RunResult(n, _ms.Average(), s[^1], Pct(s, 0.5), Pct(s, 0.95), Pct(s, 0.99),
            _ms.Count(x => x > 16.7), _ms.Count(x => x > 20), _ms.Count(x => x > 33),
            _draw.Average(), _draw.Max(), _tick.Average(), _tick.Max(), _scene.Average());
    }
}
