using Game.Core.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit.Abstractions;
using Game.Client.Tuning;

namespace Game.Client.Tests.Support;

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
        TuneNames.Hero.Gain,
        TuneNames.Banshee.Gain,
    };

    const int MaxAnyTick = 1000;
    const float MaxAnyMagnitude = 10f;
    const int RoundedDecimals = 3;
    const float TileCentre = 0.5f;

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

    /// <summary>A valid, non-negative entity id.</summary>
    public EntityId AnyEntityId() => EntityId.From(_random.Next(MaxAnyTick));

    /// <summary>A valid, non-negative script tick.</summary>
    public int AnyTick() => _random.Next(MaxAnyTick);

    /// <summary>A seed for a world; any value gives a valid world.</summary>
    public ulong AnyWorldSeed() => (ulong)_random.Next(1, MaxAnyTick);

    /// <summary>The centre of a random tile of an open room that is <paramref name="size"/> tiles on a side, at least <paramref name="margin"/> tiles from every wall.</summary>
    public Game.Core.Vec3 AnyFloorPosition(int size, int margin)
    {
        int tileX = _random.Next(margin, size - margin);
        int tileZ = _random.Next(margin, size - margin);
        return new Game.Core.Vec3(tileX + TileCentre, 0f, tileZ + TileCentre);
    }

    /// <summary>A whole number of milliseconds a step may take, from 1 up to <paramref name="maxMs"/>.</summary>
    public int AnyMilliseconds(int maxMs) => _random.Next(1, maxMs + 1);

    /// <summary>A count from 1 up to <paramref name="max"/>.</summary>
    public int AnyCount(int max) => _random.Next(1, max + 1);

    /// <summary>A fraction strictly between 0 and 1, away from both ends so rounding cannot move it to a neighbouring tick.</summary>
    public double AnyFraction() => 0.1 + _random.NextDouble() * 0.8;

    /// <summary>A date and time; any will do.</summary>
    public DateTimeOffset AnyUtcTime() => new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddSeconds(_random.Next(int.MaxValue / 2));

    /// <summary>A name that no tune setting has.</summary>
    public string AnyUnknownName() => "unknown_" + _random.Next(MaxAnyTick);
}
