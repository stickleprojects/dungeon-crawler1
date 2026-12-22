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
        var game = new RiskGame();
        SetContentView((View)game.Services.GetService(typeof(View))!);
        game.Run();
    }
}
