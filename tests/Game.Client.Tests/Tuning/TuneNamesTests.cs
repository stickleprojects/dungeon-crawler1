using System.Linq;
using Xunit;
using Game.Client.Tuning;

namespace Game.Client.Tests.Tuning;

public class TuneNamesTests
{
    /// <summary>The settings every character has, in the order the tune log lists them.</summary>
    static readonly string[] CharacterSettings = ["gain", "gamma", "sat", "contrast", "wrap_scale", "wrap_off", "min_self", "rim_on", "rim_gain", "rim_self", "inner_dark"];

    static readonly string[] Characters = ["hero", "banshee", "warden", "shade", "coffer", "crawler"];

    static readonly string[] Others = ["banshee_tint", "rim_hthr", "inner_hthr", "inner_nthr", "amb_r", "amb_g", "amb_b", "torch_mul", "torches_on", "atten", "levels", "knee"];

    // Breaks if a setting is renamed, lost or moved: saved values files and --tune-set name these, and the tune log lists them in this order.
    [Fact]
    public void The_settings_are_each_characters_in_turn_and_then_the_rest()
    {
        var expected = Characters.SelectMany(character => CharacterSettings.Select(setting => $"{character}_{setting}")).Concat(Others);
        Assert.Equal(expected, new Tune().All.Select(param => param.Name));
    }
}
