using System.Globalization;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Tests.Support;

namespace Game.Client.Tests;

public sealed class InputNumberTests(ITestOutputHelper output)
{
    readonly AnyInput _any = new(output);

    [Fact]
    public void Text_is_converted_by_the_given_parse()
    {
        int number = _any.AnyTick();
        Assert.Equal(number, InputNumber.Convert(_any.AnyUnknownName(), number.ToString(CultureInfo.InvariantCulture), int.Parse));
    }

    // Both break if a framework parse error reaches the user without saying which option was wrong.
    [Theory]
    [InlineData("words")]
    [InlineData("99999999999")]
    public void A_parse_that_fails_names_the_property(string text)
    {
        string property = _any.AnyUnknownName();
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => InputNumber.Convert(property, text, int.Parse)).Property);
    }
}
