using System.Linq;
using Game.Client.Tuning;
using Xunit;

namespace Game.Client.Tests;

public sealed class TuneFactoryTests
{
    static float Value(Tune tune, string name) => tune.All.Single(param => param.Name == name).Value;

    // Breaks if --tune-factory stops giving other start values than the tuned look, or if one Tune changes another (it was a static switch).
    [Fact]
    public void Factory_values_differ_from_the_tuned_look_and_do_not_leak_into_the_next_tune()
    {
        float factory = Value(new Tune(factory: true), TuneNames.HeroGamma);
        Assert.NotEqual(factory, Value(new Tune(), TuneNames.HeroGamma));
    }
}
