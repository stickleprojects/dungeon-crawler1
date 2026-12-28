using Game.Desktop;
using Game.Client.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Desktop;

public sealed class ArgumentLineTests(ITestOutputHelper output)
{
    const string Flag = "--flag", OtherFlag = "--other", Name = "--name";

    static ArgumentLine Read(params string[] args) => new(args, [Flag, OtherFlag], [Name]);

    readonly AnyInput _any = new(output);

    // Breaks if a flag is not seen, or if one flag switches on another.
    [Fact]
    public void A_flag_on_the_line_is_there_and_the_others_are_not()
    {
        var line = Read(Flag);
        Assert.Equal((true, false), (line.Has(Flag), line.Has(OtherFlag)));
    }

    // Breaks if an absent option reads as some value instead of as absent.
    [Fact]
    public void An_option_not_on_the_line_has_no_value() => Assert.Null(Read().Value(Name));

    // Breaks if values are changed on the way in: these are the shapes real values take.
    [Theory]
    [InlineData("")]
    [InlineData("-0.5")]
    [InlineData("0,tap,floor@3.5,5.5;2,tap,btn:sword")]
    [InlineData("@file")]
    [InlineData("[x]")]
    public void A_value_is_taken_as_typed(string value) => Assert.Equal(value, Read(Name, value).Value(Name));

    // Breaks if a script that sets an option twice stops getting the later value.
    [Fact]
    public void The_last_of_a_repeated_option_wins()
    {
        string first = _any.AnyUnknownName(), last = first + "_last";
        Assert.Equal(last, Read(Name, first, Name, last).Value(Name));
    }

    // Each breaks if that kind of mistake is silently ignored again. The property is the wrong word without its dashes.
    [Theory]
    [InlineData("nosuch", "--nosuch")]
    [InlineData("help", "--help")]
    [InlineData("stray", "stray")]
    [InlineData("false", "--flag", "false")]
    [InlineData("second", "--name", "first", "second")]
    [InlineData("[diagram]", "[diagram]")]
    [InlineData("--", "--")]
    [InlineData("--", "--flag", "--")]
    [InlineData("name", "--name")]
    [InlineData("name", "--name", "a", "--name")]
    [InlineData("name", "--name", "--flag")]
    public void What_cannot_be_placed_is_rejected_by_name(string property, params string[] args) =>
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => Read(args)).Property);
}
