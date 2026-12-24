using Game.Client.Maps;
using System;
using Microsoft.Xna.Framework;
using Game.Client.Diagnostics;

namespace Game.Client;

/// <summary>
/// Run options set before the game is created: desktop Program.cs (command line) and Android Activity1.cs (intent extras).
/// Static on purpose, so both launchers set them with one line each; the game classes only read them.
/// </summary>
public static class Options
{
    public const int DefaultInternalHeight = 176;
    /// <summary>The range an internal height from the command line or an intent extra is clamped to (pixels). Both launchers use it, so they cannot disagree.</summary>
    public const int MinInternalHeight = 64, MaxInternalHeight = 1080;
    /// <summary>The range of extra light passes (--load, intent extra "load"), clamped by both launchers.</summary>
    public const int MinStressLoad = 1, MaxStressLoad = 64;
    /// <summary>Internal render height in pixels: the one place the zoom is set (more pixels = more room, smaller upscale).</summary>
    public static int InternalHeight = DefaultInternalHeight;

    /// <summary>The name of the option as typed (--jitter-trace), the Property of errors about it.</summary>
    public const string JitterTraceOption = "jitter-trace";
    /// <summary>Trial aid (--jitter-trace &lt;csv&gt;, screenshot mode): replay the demo at 60 Hz display frames (two per tick) from tick 100 to 340 and write per-frame camera and scroll measurements.</summary>
    public static string? JitterTrace;
    /// <summary>Trial aid, with --jitter-trace: hold the torch flicker at 1 (to compare band edges with and without it).</summary>
    public static bool NoFlicker;
    /// <summary>Trial aid, with --jitter-trace: measure the old behaviour (midpoint camera, tick positions, flicker before quantisation).</summary>
    public static bool LegacyLook;
    /// <summary>Trial aid (--no-subpixel, intent extra "nosub"): keep the margin but do not shift the picture by the camera's sub-pixel remainder (the old whole-pixel stepping), to compare.</summary>
    public static bool NoSubpixel;
    /// <summary>Trial aid (intent extra camlog, desktop --camlog): one CAM line per displayed frame with the camera origin and the hero in physical px.</summary>
    public static bool CamLog;
    /// <summary>--fps / intent extra "fps": show average and worst frame time of the last second at the top centre.</summary>
    public static bool ShowFps;
    /// <summary>Trial aid (--cam-tau s, intent extra camtau): ease the camera towards its target with this time constant (the old behaviour used 0.18); 0 = locked on the hero (default).</summary>
    public static float CamTau;
    /// <summary>Camera pull towards a living banshee as a share of the distance (--lean, intent extra "lean"). Default 0: with the camera locked on the hero, any lean makes him drift on screen at that share of his speed while he walks (measured on the phone: up to 30 physical px offset with 0.2).</summary>
    public static float EnemyBias = 0f;

    /// <summary>Milestone 5: stress mode (intent extra stress=L:E, desktop --stress L:E). Null = the normal game.</summary>
    public static StressSpec? Stress;
    /// <summary>The Tiled map file (a name in the levels the launcher ships, from `data/levels`, or on the desktop a path) a run plays on; `--map FILE` sets it. Without it, screenshots and tuning use <see cref="Rooms.ScreenshotMap"/> and live play uses <see cref="Rooms.LiveMap"/>.</summary>
    public static string? MapFile;
    /// <summary>Stress mode: how many times the light pass is drawn (extra load=N, --load N); 1 = normal. Extra passes show how much spare GPU time there is.</summary>
    public static int StressLoad = 1;
    /// <summary>Stress probe: draw the extra lit passes additively so no pass is fully overdrawn (a driver could drop an opaque pass that is overwritten and never read). The picture saturates; use for timing only.</summary>
    public static bool LoadAdditive;
    /// <summary>Stress mode: seconds measured (after the warm-up) before the summary line.</summary>
    public static double StressSeconds = 60, StressWarmup = 5;

    /// <summary>Which of the 8 torch directions faces the room; found by looking at screenshots.</summary>
    public static int TorchDirOffset = 1;

    /// <summary>Live tuning mode (--tune): frozen scene, parameter overlay, keyboard control.</summary>
    public static bool TuneMode;
    /// <summary>Trial aid for checking tune mode headless: save the final image here on the third frame and exit.</summary>
    public static string? TuneAutoShot;
    public static int TuneStartTick;
    /// <summary>Trial aid: start values, e.g. "hero_rim_gain=2,banshee_inner_dark=0.5".</summary>
    public static string? TuneSet;
    /// <summary>--tune-values &lt;path&gt;: start from the last key=value line of that file (as written by the P key).</summary>
    public static string? TuneValues;

    /// <summary>Trial aids: look at this map point instead of following the action; stop after these ticks.</summary>
    public static Vector2? FocusOverride;
    public static int[]? ShotTickOverride;

    /// <summary>Trial aid: print commands and touch events, and in normal live play STRESS_START and STRESS_SUMMARY (desktop DC_LOG=1; Android: intent extra --es log 1, read with adb logcat -s mono-stdout).</summary>
    public static bool LogCommands = Environment.GetEnvironmentVariable("DC_LOG") == "1";
    /// <summary>Pixels per dp (Android: Resources.DisplayMetrics.Density; desktop --density). Sizes in dp are multiplied by it.</summary>
    public static float Density = 1f;
    /// <summary>--play-script "tick,action,target;...": drives the pointer from a list in screenshot mode (see Program.cs).</summary>
    public static string? PlayScript;
    /// <summary>--window w,h: backbuffer size (default 1024 x a whole multiple of the internal height).</summary>
    public static Point? WindowSize;
    /// <summary>Android: pixels the HUD keeps clear of the camera cutout and system bars (0 on desktop).</summary>
    public static int SafeLeft, SafeTop, SafeRight, SafeBottom;

    public static bool StressMode => Stress != null;
}
