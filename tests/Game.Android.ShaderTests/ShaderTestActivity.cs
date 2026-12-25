using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace Game.Android.ShaderTests;

[Activity(Name = ActivityName, Label = "Shader tests", MainLauncher = true, LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize)]
public class ShaderTestActivity : Microsoft.Xna.Framework.AndroidGameActivity
{
    /// <summary>The name tools/emulator-shader-test.sh starts: change both together.</summary>
    const string ActivityName = "com.dungeoncrawler.shadertests.ShaderTestActivity";

    protected override void OnCreate(Bundle? bundle)
    {
        base.OnCreate(bundle);
        var game = new ShaderTestGame(new LogcatReport());
        SetContentView((View)game.Services.GetService(typeof(View))!);
        game.Run();
    }
}
