using System;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Util;
using Android.Views;
using Game.Client;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Launch;
using Game.Client.Rendering;
using Game.Client.Runs;

namespace Game.Android;

[Activity(Label = "Dungeon Crawler", MainLauncher = true,
    AlwaysRetainTaskState = true, LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize)]
public class Activity1 : Microsoft.Xna.Framework.AndroidGameActivity
{
    readonly SafeArea _safeArea = new();
    GameOptions _options = new(); // until OnCreate has read the intent

    protected override void OnCreate(Bundle? bundle)
    {
        base.OnCreate(bundle);
        // GameShell in play mode (tap controls; no scripted demo here).
        // Intent extras (adb shell am start -n <activity> --es height 264 ...): see IntentOptions for the names.
        // The back buffer must be the real screen (see IntentOptions.Read).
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
        float density = Resources?.DisplayMetrics?.Density ?? 1f; // pixels per dp, for tap and button sizes
        _options = IntentOptions.Read(name => Intent?.GetStringExtra(name), density, realW, realH);
        var displaySettings = DisplaySettingsFactory.Create(_options.Render.InternalHeightPx, isScreenshot: false, _options.Render.WindowSize);
        var game = new GameShell(displaySettings, CameraSettingsFactory.FromOptions(_options.Render, _options.Run, isScreenshot: false),
            RunModeFactory.FromOptions(_options.Run, _options.Diagnostics, screenshotSettings: null), _options, _safeArea,
            levelFiles: new AssetLevelFiles(Assets ?? throw new InvalidOperationException("the activity has no asset manager")),
            devices: PlayerDevices.Real(new AssetAudioFiles(Assets), Console.Out));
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
                if (ins != null) _safeArea.Set(ins.Left, ins.Top, ins.Right, ins.Bottom);
            }
            else
            {
                // Before API 30 the system window insets already include the bars; the cutout is separate (API 28+).
                _safeArea.Set(rootInsets.SystemWindowInsetLeft, rootInsets.SystemWindowInsetTop, rootInsets.SystemWindowInsetRight, rootInsets.SystemWindowInsetBottom);
            }
        }
        if (_options.Diagnostics.LogCommands) Console.WriteLine($"INSETS l{_safeArea.Left} t{_safeArea.Top} r{_safeArea.Right} b{_safeArea.Bottom} window {_options.Render.WindowSize}");
    }
}
