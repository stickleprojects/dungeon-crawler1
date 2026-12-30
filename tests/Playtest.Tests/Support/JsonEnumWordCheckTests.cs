using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Game.Core.Balancing;
using Playtest.Recording;
using Xunit;

namespace Playtest.Tests.Support;

public class JsonEnumWordCheckTests
{
    sealed record WrappedEnums(Difficulty? NullableEnum, Difficulty[] EnumArray, Dictionary<Difficulty, string> EnumKeyedDictionary);

    static readonly string[] _allWrappedEnums =
    [
        "WrappedEnums.NullableEnum: enum Difficulty has no word converter",
        "WrappedEnums.EnumArray: enum Difficulty has no word converter",
        "WrappedEnums.EnumKeyedDictionary: enum Difficulty has no word converter",
    ];

    /// <summary>Breaks if an enum slips through by being nullable, in an array or a dictionary's key.</summary>
    [Fact]
    public void AnEnumWithNoConverterIsNamedHoweverItIsHeld()
    {
        Assert.Equal(_allWrappedEnums, JsonEnumWordCheck.EnumPropertiesWithoutWordConverter(new JsonSerializerOptions(), typeof(WrappedEnums)));
    }

    /// <summary>Breaks if writing code names passes for writing chosen words, so a rename would change a log.</summary>
    [Fact]
    public void AConverterThatWritesCodeNamesDoesNotCount()
    {
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };

        Assert.Equal(_allWrappedEnums, JsonEnumWordCheck.EnumPropertiesWithoutWordConverter(options, typeof(WrappedEnums)));
    }

    /// <summary>Breaks if an enum that does have its words is reported all the same.</summary>
    [Fact]
    public void AnEnumWithItsOwnConverterIsNotReported()
    {
        Assert.Empty(JsonEnumWordCheck.EnumPropertiesWithoutWordConverter(RunLog.Json, typeof(WrappedEnums)));
    }

    /// <summary>Breaks if the check stops at a base record, and so passes a log whose enums are all in its derived lines.</summary>
    [Fact]
    public void AnEnumInARecordNestedInADerivedRecordIsFound()
    {
        var options = new JsonSerializerOptions(RunLog.Json);
        options.Converters.Clear();

        var missing = JsonEnumWordCheck.EnumPropertiesWithoutWordConverter(options, typeof(LogEntry));

        Assert.Contains("RunIdentity.Difficulty: enum Difficulty has no word converter", missing);
    }
}
