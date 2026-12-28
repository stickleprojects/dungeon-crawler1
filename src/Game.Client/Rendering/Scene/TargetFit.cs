using System;

namespace Game.Client.Rendering.Scene;

/// <summary>The whole-number upscale and the internal target width that fit a back buffer. Pure maths, so the targets are made and checked by one rule.</summary>
public readonly record struct TargetFit(int Scale, int InternalWidth)
{
    /// <summary>A window narrower than this many internal px still gets a usable target.</summary>
    public const int MinInternalWidthPx = 64;

    /// <summary>The largest upscale that fits <paramref name="internalHeightPx"/> into the back buffer, at least 1, and the width that then fills it.</summary>
    public static TargetFit For(int backBufferWidthPx, int backBufferHeightPx, int internalHeightPx)
    {
        if (internalHeightPx <= 0) throw new ArgumentOutOfRangeException(nameof(internalHeightPx), internalHeightPx, "the internal height must be positive");
        int scale = Math.Max(1, backBufferHeightPx / internalHeightPx);
        return new TargetFit(scale, Math.Max(MinInternalWidthPx, backBufferWidthPx / scale));
    }
}
