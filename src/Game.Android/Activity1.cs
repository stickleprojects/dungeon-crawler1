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
        // LookGame in play mode (tap controls; no scripted demo here). RiskGame is still in Game.Client (desktop --risk).
        // Internal render height from the launch intent, e.g. adb shell am start -n <activity> --es height 264 (default 176).
        var h = Intent?.GetStringExtra("height");
        if (int.TryParse(h, out int ih)) LookGame.InternalHeight = Math.Clamp(ih, 64, 1080);
        LookGame.Density = Resources?.DisplayMetrics?.Density ?? 1f; // pixels per dp, for tap and button sizes
        if (Intent?.GetStringExtra("log") != null) LookGame.LogCommands = true;
        if (float.TryParse(Intent?.GetStringExtra("camtau"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ct)) LookGame.CamTau = ct;
        if (float.TryParse(Intent?.GetStringExtra("lean"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ln)) LookGame.EnemyBias = ln;
        if (Intent?.GetStringExtra("camlog") != null) LookGame.CamLog = true;
        if (Intent?.GetStringExtra("fps") != null) LookGame.ShowFps = true;
        // Milestone 5 stress run: --es stress 8:30 (lights:enemies); optional --es load N (extra light passes), --es stressdur 60 (seconds measured), --es stresswarm 5.
        if (StressSpec.TryParse(Intent?.GetStringExtra("stress"), out var sp)) LookGame.Stress = sp;
        LookGame.LoadAdditive = Intent?.GetStringExtra("loadadd") == "1";
        if (int.TryParse(Intent?.GetStringExtra("load"), out int ld)) LookGame.StressLoad = Math.Clamp(ld, 1, 64);
        if (double.TryParse(Intent?.GetStringExtra("stressdur"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double sd)) LookGame.StressSeconds = Math.Max(1, sd);
        if (double.TryParse(Intent?.GetStringExtra("stresswarm"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double sw)) LookGame.StressWarmup = Math.Max(0, sw);
        if (Intent?.GetStringExtra("nosub") != null) LookGame.NoSubpixel = true; // trial aid: the old whole-pixel camera, for comparing
        // The back buffer must be the real screen. MonoGame Android keeps the aspect of PreferredBackBuffer (1024x704 on desktop)
        // and fits it to the screen height (1570x1080 on a 2340x1080 phone): the picture then fills 2/3 of the width and the
        // touch positions are scaled into that buffer, so taps land far from what is drawn. Landscape, so long edge is the width.
        var real = new DisplayMetrics();
        WindowManager?.DefaultDisplay?.GetRealMetrics(real);
        if (real.WidthPixels > 0 && real.HeightPixels > 0)
            LookGame.WindowSize = new Microsoft.Xna.Framework.Point(Math.Max(real.WidthPixels, real.HeightPixels), Math.Min(real.WidthPixels, real.HeightPixels));
        var game = new LookGame();
        SetContentView((View)game.Services.GetService(typeof(View))!);
        game.Run();
    }

    /// <summary>The camera cutout and system bars sit on top of the full-screen view: keep the HUD clear of them.</summary>
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        var ins = Window?.DecorView?.RootWindowInsets?.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
        if (ins != null) { LookGame.SafeLeft = ins.Left; LookGame.SafeTop = ins.Top; LookGame.SafeRight = ins.Right; LookGame.SafeBottom = ins.Bottom; }
        if (LookGame.LogCommands) Console.WriteLine($"INSETS l{LookGame.SafeLeft} t{LookGame.SafeTop} r{LookGame.SafeRight} b{LookGame.SafeBottom} window {LookGame.WindowSize}");
    }
}
