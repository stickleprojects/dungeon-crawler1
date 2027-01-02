using System.Text.Json;
using Game.Core.Entities;
using Game.Core.Items;
using Xunit;

namespace Game.Core.Tests;

/// <summary>The id types must read as the numbers they replaced wherever one is written out: a log line or JSON.</summary>
public class IdFormatTests
{
    static readonly int _roundTripNumber = new System.Random(176).Next(1, 1000);

    // Breaks if an id is written as a type name or an object, which would change what a log line or an error says.
    [Fact]
    public void An_id_in_text_is_its_bare_number()
    {
        Assert.Equal($"{_roundTripNumber}", $"{EntityId.From(_roundTripNumber)}");
        Assert.Equal($"{_roundTripNumber}", $"{ItemId.From(_roundTripNumber)}");
        Assert.Equal($"{_roundTripNumber}", $"{PickupId.From(_roundTripNumber)}");
    }

    // Breaks if the JSON converters are switched off, which would write {"Value":n} without any error.
    [Fact]
    public void An_id_in_json_is_its_bare_number()
    {
        Assert.Equal($"{_roundTripNumber}", JsonSerializer.Serialize(EntityId.From(_roundTripNumber)));
        Assert.Equal($"{_roundTripNumber}", JsonSerializer.Serialize(ItemId.From(_roundTripNumber)));
        Assert.Equal($"{_roundTripNumber}", JsonSerializer.Serialize(PickupId.From(_roundTripNumber)));
    }
}
