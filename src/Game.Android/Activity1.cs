using System;
using Android.App;
using Android.Content.PM;
using Android.OS;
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
        // The lit demo (the fixed command list, as the desktop runs without options). RiskGame is still in Game.Client (desktop --risk).
        // Internal render height from the launch intent, e.g. adb shell am start -n <activity> --es height 264 (default 176).
        var h = Intent?.GetStringExtra("height");
        if (int.TryParse(h, out int ih)) LookGame.InternalHeight = Math.Clamp(ih, 64, 1080);
        LookGame.Density = Resources?.DisplayMetrics?.Density ?? 1f; // pixels per dp, for tap and button sizes
        var game = new LookGame();
        SetContentView((View)game.Services.GetService(typeof(View))!);
        game.Run();
    }
}
