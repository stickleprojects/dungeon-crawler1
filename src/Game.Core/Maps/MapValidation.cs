using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core.Maps;

/// <summary>A rectangle of tiles, both ends included.</summary>
public readonly record struct TileArea(int MinX, int MinZ, int MaxX, int MaxZ)
{
    /// <summary>The smallest area holding the tile of every position; there must be at least one.</summary>
    public static TileArea Around(IReadOnlyCollection<Vec3> positions) => new(
        positions.Min(p => TileOf(p.X)), positions.Min(p => TileOf(p.Z)), positions.Max(p => TileOf(p.X)), positions.Max(p => TileOf(p.Z)));

    static int TileOf(float units) => (int)MathF.Floor(units);

    public override string ToString() => $"tiles x {MinX}..{MaxX}, z {MinZ}..{MaxZ}";
}

/// <summary>
/// One thing a rule found wrong with a map that loads. <see cref="Property"/> names it as <see cref="MapFormatException.Property"/> does.
/// <see cref="Area"/> is where it is; null when there is no place to point at (something is missing).
/// </summary>
public sealed record MapFinding(string Rule, string Property, string Message, TileArea? Area = null)
{
    public override string ToString() => Area.HasValue ? $"rule={Rule} {Property}: {Message} ({Area.Value})" : $"rule={Rule} {Property}: {Message}";
}

/// <summary>One thing a map is checked for. Add a rule to <see cref="MapValidator.Rules"/> to have it run.</summary>
public interface IMapRule
{
    IEnumerable<MapFinding> Check(LoadedMap map);
}

/// <summary>Checks a loaded map against every rule. A finding does not stop the map loading; whether it stops the launch is the caller's choice.</summary>
public static class MapValidator
{
    public static readonly IReadOnlyList<IMapRule> Rules = new IMapRule[] { new HeroStartRule(), new EnemyCountRule(), new TorchDensityRule() };

    public static IReadOnlyList<MapFinding> Validate(LoadedMap map) => Rules.SelectMany(rule => rule.Check(map)).ToList();
}

/// <summary>A map that loads but was rejected for its findings (strict maps). The message lists them all.</summary>
public sealed class MapValidationException : FormatException
{
    public IReadOnlyList<MapFinding> Findings { get; }

    public MapValidationException(string mapName, IReadOnlyList<MapFinding> findings)
        : base($"map '{mapName}' rejected, {findings.Count} finding(s):{Environment.NewLine}{string.Join(Environment.NewLine, findings)}") => Findings = findings;
}
