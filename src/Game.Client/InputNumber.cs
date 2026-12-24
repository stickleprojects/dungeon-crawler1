using System;
using System.Globalization;

namespace Game.Client;

/// <summary>Turns the text of a launch option into its number, so that every launcher reads it the same way and reports a bad one the same way.</summary>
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

    /// <summary>A finite number written with a decimal point. No thousands separators, so "2,6" is an error and not 26.</summary>
    public static float Float(string property, string text) =>
        Finite(property, text, Convert(property, text, t => float.Parse(t, NumberStyles.Float, CultureInfo.InvariantCulture)));

    /// <summary>As <see cref="Float"/>, in double precision.</summary>
    public static double Double(string property, string text)
    {
        double value = Convert(property, text, t => double.Parse(t, NumberStyles.Float, CultureInfo.InvariantCulture));
        if (!double.IsFinite(value)) throw new InputFormatException(property, $"'{text}' is not a finite number");
        return value;
    }

    static float Finite(string property, string text, float value)
    {
        if (!float.IsFinite(value)) throw new InputFormatException(property, $"'{text}' is not a finite number");
        return value;
    }
}
