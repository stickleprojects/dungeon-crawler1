using Game.Core.Maps;
using System;
using Microsoft.Xna.Framework;

namespace Game.Client.Launch;

/// <summary>What a launcher asks of the picture: the window, the camera, the size of the HUD and the trial aids for how the scene is drawn.</summary>
public sealed record RenderOptions
{
    public const int DefaultInternalHeightPx = MapLimits.ViewHeightPx;
    /// <summary>The range an internal height from the command line or an intent extra is clamped to (pixels).</summary>
    public const int MinInternalHeightPx = 64, MaxInternalHeightPx = 1080;
    /// <summary>Which of the 8 torch directions faces the room; found by looking at screenshots.</summary>
    public const int DefaultTorchDirOffset = 1;

    /// <summary>Internal render height in pixels: the one place the zoom is set (more pixels = more room, smaller upscale).</summary>
    public int InternalHeightPx { get; init; } = DefaultInternalHeightPx;
    /// <summary>Back buffer size in pixels (--window w,h; on Android the screen). Null = sized from the internal height.</summary>
    public Point? WindowSize { get; init; }
    /// <summary>Pixels per dp (Android: the display's density; desktop --density). Sizes in dp are multiplied by it.</summary>
    public float Density { get; init; } = 1f;
    public int TorchDirOffset { get; init; } = DefaultTorchDirOffset;
    /// <summary>Trial aid, with --jitter-trace: hold the torch flicker at 1 (to compare band edges with and without it).</summary>
    public bool NoFlicker { get; init; }
    /// <summary>Trial aid, with --jitter-trace: measure the old behaviour (midpoint camera, tick positions, flicker before quantisation).</summary>
    public bool LegacyLook { get; init; }
    /// <summary>Trial aid (--no-subpixel, intent extra "nosub"): keep the margin but do not shift the picture by the camera's sub-pixel remainder (the old whole-pixel stepping).</summary>
    public bool NoSubpixel { get; init; }
    /// <summary>Trial aid (--cam-tau s, intent extra camtau): ease the camera towards its target with this time constant (the old behaviour used 0.18); 0 = locked on the hero.</summary>
    public float CamTau { get; init; }
    /// <summary>Camera pull towards a living banshee as a share of the distance (--lean, intent extra "lean"). Default 0: with the camera locked on the hero, any lean makes him drift on screen at that share of his speed while he walks (measured on the phone: up to 30 physical px offset with 0.2).</summary>
    public float EnemyBias { get; init; }
    /// <summary>Trial aid (--focus x,z): look at this map point instead of following the action.</summary>
    public (float X, float Z)? Focus { get; init; }

    public static int ClampInternalHeight(int heightPx) => Math.Clamp(heightPx, MinInternalHeightPx, MaxInternalHeightPx);
}
