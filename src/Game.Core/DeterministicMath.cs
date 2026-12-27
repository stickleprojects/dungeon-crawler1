using System;

namespace Game.Core;

/// <summary>
/// The trigonometry the simulation uses, with the same result to the last bit on every platform. The C library's atan2, sin and cos
/// differ by an ulp between libraries, which changes the state hash and in time the game. These use only + - * /, square root and
/// exact rounding, which IEEE 754 fixes; they work in double and round to float once, at the end. Do not "simplify" an expression or
/// reorder a sum: that changes bits, and so every replay.
/// </summary>
public static class DeterministicMath
{
    /// <summary>The largest angle taken either side of zero, in radians: far above any the game makes, and small enough that the reduction stays exact to a float.</summary>
    public const float MaxAngle = 1 << 20;

    const double QuarterTurn = Math.PI / 2;

    /// <summary>Terms of the sine and cosine series beyond the first; on an eighth turn the next would be far below a float's last bit.</summary>
    const int SeriesTerms = 8;

    /// <summary>Times atan's argument is halved in angle before its series: from 1 down to tan(pi / 16), about 0.2.</summary>
    const int AtanHalvings = 2;

    /// <summary>The highest power in atan's series; at 0.2 the next term is below 1e-15.</summary>
    const int AtanHighestPower = 21;

    public static float Sin(float radians)
    {
        var (quarter, rest) = Reduce(radians);
        return (float)(quarter switch
        {
            0 => SinSeries(rest),
            1 => CosSeries(rest),
            2 => -SinSeries(rest),
            _ => -CosSeries(rest),
        });
    }

    public static float Cos(float radians)
    {
        var (quarter, rest) = Reduce(radians);
        return (float)(quarter switch
        {
            0 => CosSeries(rest),
            1 => -SinSeries(rest),
            2 => -CosSeries(rest),
            _ => SinSeries(rest),
        });
    }

    /// <summary>The angle of the direction (<paramref name="x"/>, <paramref name="y"/>) from the x axis, -pi to pi, signed zeros as IEEE's atan2.</summary>
    public static float Atan2(float y, float x)
    {
        RequireFinite(y, nameof(y));
        RequireFinite(x, nameof(x));
        double across = Math.Abs((double)x), up = Math.Abs((double)y);
        double angle;
        if (up > across) angle = QuarterTurn - AtanUpToOne(across / up);
        else angle = across == 0 ? 0 : AtanUpToOne(up / across);
        if (float.IsNegative(x)) angle = Math.PI - angle;
        return (float)Math.CopySign(angle, y);
    }

    /// <summary>The nearest quarter turn (0 to 3) and what is left, within an eighth turn either side.</summary>
    static (int Quarter, double Remainder) Reduce(float radians)
    {
        RequireFinite(radians, nameof(radians));
        if (Math.Abs(radians) > MaxAngle) throw new ArgumentOutOfRangeException(nameof(radians), radians, $"an angle is at most {MaxAngle} radians either way");
        double turns = Math.Round(radians / QuarterTurn);
        return ((int)turns & 3, radians - turns * QuarterTurn);
    }

    /// <summary>x - x^3/3! + x^5/5! - ..., summed from the smallest term.</summary>
    static double SinSeries(double x)
    {
        double square = x * x, sum = 1;
        for (int term = SeriesTerms; term > 0; term--) sum = 1 - square * sum / (2 * term * (2 * term + 1));
        return x * sum;
    }

    /// <summary>1 - x^2/2! + x^4/4! - ..., summed from the smallest term.</summary>
    static double CosSeries(double x)
    {
        double square = x * x, sum = 1;
        for (int term = SeriesTerms; term > 0; term--) sum = 1 - square * sum / ((2 * term - 1) * 2 * term);
        return sum;
    }

    static double AtanUpToOne(double tangent)
    {
        for (int i = 0; i < AtanHalvings; i++) tangent /= 1 + Math.Sqrt(1 + tangent * tangent);
        // t - t^3/3 + t^5/5 - ..., summed from the smallest term.
        double square = tangent * tangent, sum = 0;
        for (int power = AtanHighestPower; power > 0; power -= 2) sum = 1.0 / power - square * sum;
        return tangent * sum * (1 << AtanHalvings);
    }

    static void RequireFinite(float value, string name)
    {
        if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(name, value, $"{name} must be a finite number");
    }
}
