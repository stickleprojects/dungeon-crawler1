using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit.Abstractions;

namespace Game.Client.Tests;

/// <summary>
/// Values a parser test does not care about (which tune name, which value, which tick), generated from a seed that is printed with the
/// test output, so a failure can be replayed with TEST_SEED=n. What matters in a test is stated by the test, not by these values.
/// </summary>
sealed class AnyInput
{
    /// <summary>The tune names a test may use as "known"; any of them will do.</summary>
    public static readonly IReadOnlySet<string> KnownNames = new HashSet<string>
    {
        TuneNames.AmbientRed,
        TuneNames.AmbientGreen,
        TuneNames.AmbientBlue,
        TuneNames.TorchesOn,
        TuneNames.HeroGain,
        TuneNames.BansheeGain,
    };

    const int MaxAnyTick = 1000;
    const float MaxAnyMagnitude = 10f;
    const int RoundedDecimals = 3;

    readonly Random _random;

    public AnyInput(ITestOutputHelper output)
    {
        string? fromEnvironment = Environment.GetEnvironmentVariable("TEST_SEED");
        int seed = fromEnvironment != null ? int.Parse(fromEnvironment, CultureInfo.InvariantCulture) : Random.Shared.Next();
        output.WriteLine($"AnyInput seed {seed} (set TEST_SEED={seed} to replay)");
        _random = new Random(seed);
    }

    /// <summary>A tune name the parser knows.</summary>
    public string AnyKnownName() => KnownNames.ElementAt(_random.Next(KnownNames.Count));

    /// <summary>Several different known names, in a random order.</summary>
    public IReadOnlyList<string> AnyDifferentKnownNames(int count) => KnownNames.OrderBy(_ => _random.Next()).Take(count).ToList();

    /// <summary>A float of either sign, with a fraction, that survives a round trip through text.</summary>
    public float AnyFloat() => MathF.Round((float)(_random.NextDouble() * 2 - 1) * MaxAnyMagnitude, RoundedDecimals);

    /// <summary>Any value a tune setting may be given, as the number the parser must return.</summary>
    public float AnyTuneValue() => AnyFloat();

    public static string Text(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>A valid, non-negative script tick.</summary>
    public int AnyTick() => _random.Next(MaxAnyTick);

    /// <summary>A name that no tune setting has.</summary>
    public string AnyUnknownName() => "unknown_" + _random.Next(MaxAnyTick);
}
