using System;
using Game.Client.Rendering.Lighting;
using Xunit;

namespace Game.Client.Tests.Rendering.Lighting;

// Setting the values needs a graphics device; the screenshot comparison covers that.
public class LitShaderParametersTests
{
    // Breaks if a missing shader parameter is only found as a null reference in the middle of a frame.
    [Fact]
    public void A_missing_parameter_is_rejected_by_name()
    {
        var error = Assert.Throws<ArgumentException>(() => new LitShaderParameters(_ => null));
        Assert.Equal("Ppu", error.ParamName);
    }
}
