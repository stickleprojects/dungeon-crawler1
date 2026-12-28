using System.Linq;
using Game.Client.Tuning;
using Xunit;

namespace Game.Client.Tests.Tuning;

public sealed class TuneFactoryTests
{
    static float Value(Tune tune, string name) => tune.All.Single(param => param.Name == name).Value;

    // Breaks if --tune-factory stops giving other start values than the tuned look.
    [Fact]
    public void Factory_values_differ_from_the_tuned_look() =>
        Assert.NotEqual(Value(new Tune(), TuneNames.Hero.Gamma), Value(new Tune(factory: true), TuneNames.Hero.Gamma));

    // Breaks if asking for factory values changes later tunes (it was a static switch).
    [Fact]
    public void A_factory_tune_does_not_change_the_next_one()
    {
        float tuned = Value(new Tune(), TuneNames.Hero.Gamma);
        _ = new Tune(factory: true);
        Assert.Equal(tuned, Value(new Tune(), TuneNames.Hero.Gamma));
    }
}
