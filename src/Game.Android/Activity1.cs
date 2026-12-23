using System;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Util;
using Android.Views;
using Game.Client;

namespace Game.Android;

[Activity(Label = "Dungeon Crawler", MainLauncher = true,
    AlwaysRetainTaskState = true, LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize)]
public class Activity1 : Microsoft.Xna.Framework.AndroidGameActivity
{
    protected override void OnCreate(Bundle? bundle)
    {
        base.OnCreate(bundle);
        // LookGame in play mode (tap controls; no scripted demo here).
        // Internal render height from the launch intent, e.g. adb shell am start -n <activity> --es height 264 (default 176).
        var h = Intent?.GetStringExtra("height");
        if (int.TryParse(h, out int ih)) Options.InternalHeight = Math.Clamp(ih, Options.MinInternalHeight, Options.MaxInternalHeight);
        Options.Density = Resources?.DisplayMetrics?.Density ?? 1f; // pixels per dp, for tap and button sizes
        if (Intent?.GetStringExtra("log") != null) Options.LogCommands = true;
        if (float.TryParse(Intent?.GetStringExtra("camtau"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ct)) Options.CamTau = ct;
        if (float.TryParse(Intent?.GetStringExtra("lean"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ln)) Options.EnemyBias = ln;
        if (Intent?.GetStringExtra("camlog") != null) Options.CamLog = true;
        if (Intent?.GetStringExtra("fps") != null) Options.ShowFps = true;
        // Milestone 5 stress run: --es stress 8:30 (lights:enemies); optional --es load N (extra light passes), --es stressdur 60 (seconds measured), --es stresswarm 5.
        if (StressSpec.TryParse(Intent?.GetStringExtra("stress"), out var sp)) Options.Stress = sp;
        Options.LoadAdditive = Intent?.GetStringExtra("loadadd") == "1";
        if (int.TryParse(Intent?.GetStringExtra("load"), out int ld)) Options.StressLoad = Math.Clamp(ld, Options.MinStressLoad, Options.MaxStressLoad);
        if (double.TryParse(Intent?.GetStringExtra("stressdur"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double sd)) Options.StressSeconds = Math.Max(1, sd);
        if (double.TryParse(Intent?.GetStringExtra("stresswarm"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double sw)) Options.StressWarmup = Math.Max(0, sw);
        if (Intent?.GetStringExtra("nosub") != null) Options.NoSubpixel = true; // trial aid: the old whole-pixel camera, for comparing
        // The back buffer must be the real screen. MonoGame Android keeps the aspect of PreferredBackBuffer (1024x704 on desktop)
        // and fits it to the screen height (1570x1080 on a 2340x1080 phone): the picture then fills 2/3 of the width and the
        // touch positions are scaled into that buffer, so taps land far from what is drawn. Landscape, so long edge is the width.
        int realW = 0, realH = 0;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            var bounds = WindowManager?.CurrentWindowMetrics.Bounds; // API 30+: GetRealMetrics is obsolete there
            if (bounds != null) { realW = bounds.Width(); realH = bounds.Height(); }
        }
        else
        {
            var real = new DisplayMetrics();
            WindowManager?.DefaultDisplay?.GetRealMetrics(real);
            realW = real.WidthPixels; realH = real.HeightPixels;
        }
        if (realW > 0 && realH > 0)
            Options.WindowSize = new Microsoft.Xna.Framework.Point(Math.Max(realW, realH), Math.Min(realW, realH));
        var game = new LookGame();
        SetContentView((View)game.Services.GetService(typeof(View))!);
        game.Run();
    }

    /// <summary>The camera cutout and system bars sit on top of the full-screen view: keep the HUD clear of them.</summary>
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        var rootInsets = Window?.DecorView?.RootWindowInsets;
        if (rootInsets != null)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var ins = rootInsets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
                if (ins != null) { Options.SafeLeft = ins.Left; Options.SafeTop = ins.Top; Options.SafeRight = ins.Right; Options.SafeBottom = ins.Bottom; }
            }
            else
            {
                // Before API 30 the system window insets already include the bars; the cutout is separate (API 28+).
                Options.SafeLeft = rootInsets.SystemWindowInsetLeft; Options.SafeTop = rootInsets.SystemWindowInsetTop;
                Options.SafeRight = rootInsets.SystemWindowInsetRight; Options.SafeBottom = rootInsets.SystemWindowInsetBottom;
            }
        }
        if (Options.LogCommands) Console.WriteLine($"INSETS l{Options.SafeLeft} t{Options.SafeTop} r{Options.SafeRight} b{Options.SafeBottom} window {Options.WindowSize}");
    }
}
