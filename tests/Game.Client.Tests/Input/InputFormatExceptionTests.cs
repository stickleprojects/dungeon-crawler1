using Game.Client.Input;
using Xunit;

namespace Game.Client.Tests.Input;

public class InputFormatExceptionTests
{
    [Fact]
    public void The_message_names_the_wrong_value_so_an_unhandled_exception_shows_it()
    {
        // A run that throws prints only the message; without the property in it the user cannot tell which entry is wrong.
        var exception = new InputFormatException("play-script[3].target", "unknown target 'x'");
        Assert.Contains("play-script[3].target", exception.Message);
    }

    [Fact]
    public void Property_and_reason_are_kept_apart_for_callers_to_inspect()
    {
        var exception = new InputFormatException("tune-set[2].value", "'x' is not a number");
        Assert.Equal("tune-set[2].value", exception.Property);
        Assert.Equal("'x' is not a number", exception.Reason);
    }
}
