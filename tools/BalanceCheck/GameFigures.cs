using System.Collections.Immutable;

namespace BalanceCheck;

/// <summary>The figures of one game, each filed under a section and a measure of the diagnostics report.</summary>
public sealed class GameFigures
{
    readonly ImmutableSortedDictionary<(string Section, string Measure), double>.Builder _figures =
        ImmutableSortedDictionary.CreateBuilder<(string, string), double>();

    public ImmutableSortedDictionary<(string Section, string Measure), double> SortedFigures => _figures.ToImmutable();

    public void Increase(string section, string measure, double amount = 1) =>
        _figures[(section, measure)] = _figures.GetValueOrDefault((section, measure)) + amount;

    public void RaiseIfHigher(string section, string measure, double value) =>
        _figures[(section, measure)] = System.Math.Max(_figures.GetValueOrDefault((section, measure)), value);
}
