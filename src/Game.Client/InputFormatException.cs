using System;

namespace Game.Client;

/// <summary>
/// Bad text from the command line or a values file (a tune setting, a play-script step, a trace option),
/// or a picture drawn as text in code (<see cref="Rendering.Overlay.PixelMask"/>).
/// <see cref="Property"/> names the wrong value (<c>play-script[3].target</c>, <c>tune-set[2].value</c>), so the caller can tell
/// which one is wrong; the message repeats it, as <c>MapFormatException</c> does for maps.
/// </summary>
public sealed class InputFormatException : FormatException
{
    /// <summary>The option and, for a list, the zero-based entry and part that is wrong.</summary>
    public string Property { get; }

    /// <summary>What is wrong with it, without the property.</summary>
    public string Reason { get; }

    public InputFormatException(string property, string reason)
        : base($"{property}: {reason}")
    {
        Property = property;
        Reason = reason;
    }
}
