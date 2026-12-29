using System.Collections.Generic;
using System.Collections.Immutable;

namespace BalanceCheck;

/// <summary>The figures of one game, each filed under a section and a measure of the diagnostics report.</summary>
public sealed class GameFigures
{
    // Hashed, and sorted only when read: several figures are added to every tick.
    readonly Dictionary<(string Section, string Measure), double> _figures = new();

    public ImmutableSortedDictionary<(string Section, string Measure), double> SortedFigures => _figures.ToImmutableSortedDictionary();

    public void Increase(string section, string measure, double amount = 1) =>
        _figures[(section, measure)] = _figures.GetValueOrDefault((section, measure)) + amount;

    public void RaiseIfHigher(string section, string measure, double value) =>
        _figures[(section, measure)] = System.Math.Max(_figures.GetValueOrDefault((section, measure)), value);
}
