using System;

namespace Game.Client;

/// <summary>Turns the text of a launch option into its value, so that every launcher reports a bad one the same way.</summary>
public static class InputNumber
{
    /// <param name="property">The option's name, for the error.</param>
    /// <param name="convert">A framework parse, which throws on text it cannot read.</param>
    public static T Convert<T>(string property, string text, Func<string, T> convert)
    {
        try
        {
            return convert(text);
        }
        catch (Exception error) when (error is FormatException or OverflowException)
        {
            throw new InputFormatException(property, $"'{text}' is not a number in range");
        }
    }
}
