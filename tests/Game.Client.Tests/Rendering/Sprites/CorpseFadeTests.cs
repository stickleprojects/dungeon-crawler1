using Game.Client.Rendering.Sprites;
using Game.Core.Balancing;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

public class CorpseFadeTests
{
    const int Linger = 60, Fade = 20;
    static readonly CorpseBalance _corpse = new(Linger, Fade);

    // Breaks if a body starts to fade before its time is up: it goes while it is still falling.
    [Theory]
    [InlineData(0)]
    [InlineData(Linger)]
    public void A_body_is_whole_while_it_lingers(float ticksSinceDeath) =>
        Assert.Equal(CorpseFade.Whole, CorpseFade.GoneShare(ticksSinceDeath, _corpse));

    // Breaks if the fade is a sudden disappearance, or is timed from the death instead of the end of the linger.
    [Fact]
    public void A_body_is_half_gone_half_way_through_the_fade() =>
        Assert.Equal(0.5f, CorpseFade.GoneShare(Linger + Fade / 2f, _corpse));

    // Breaks if the share runs past all of it: the list would compare it with a value it has passed.
    [Theory]
    [InlineData(Linger + Fade)]
    [InlineData(Linger + 10 * Fade)]
    public void A_body_is_gone_from_the_end_of_the_fade(float ticksSinceDeath) =>
        Assert.Equal(CorpseFade.Gone, CorpseFade.GoneShare(ticksSinceDeath, _corpse));
}
