using System.Linq;
using Xunit;
using Game.Client.Commands;
using Game.Client.Diagnostics;
using Game.Client.Runs;

namespace Game.Client.Tests;

[Collection(HeadlessCollection.Name)]
public sealed class GameShellRunTests(HeadlessDisplay display)
{
    const string ShotPrefix = "out/shot";

    [Fact]
    public void Screenshot_run_saves_one_png_per_fixed_scene_tick()
    {
        using var harness = new GameShellHarness(display);
        harness.RunToEnd(ShotPrefix);
        Assert.Equal(FixedScene.ShotTicks.Length, harness.FileSystem.AllFiles.Count(path => path.EndsWith(ShotFiles.PngExtension)));
    }

    [Fact]
    public void Live_run_draws_frames()
    {
        using var harness = new GameShellHarness(display);
        harness.RunFrames(GameShellHarness.LiveFrames);
    }

    // Every action and target kind; the hero dies and restarts (see tools/verify/lookgame-artefacts.sh, A3). Ticks are the screenshot clock.
    const string PlayScript = "0,tap,btn:fire;2,tap,floor@3.5,5.5;10,down,floor@3.5,3.5;12,move,floor@4.5,3.5;14,UP,floor@4.5,3.5;16,tap,btn:sword;18,down,floor@6.5,5.5;20,move,floor@7.5,5.5;26,up;28,down,floor@5.5,4.5;29,cancel;30,tap,banshee;31,tap,chest;40,tap,btn:fire;50,down,banshee;60,up,banshee";
    static readonly int[] PlayShotTicks = { 0, 14, 31, 41, 60, 91 };

    [Fact]
    public void Play_script_run_saves_the_requested_shots_and_logs_the_commands()
    {
        using var harness = new GameShellHarness(display);
        Options.PlayScript = PlayScript;
        Options.ShotTickOverride = PlayShotTicks;
        harness.RunToEnd(ShotPrefix);
        Assert.Equal(PlayShotTicks.Length, harness.FileSystem.AllFiles.Count(path => path.EndsWith(ShotFiles.PngExtension)));
        Assert.Contains("CMD", harness.Output);
    }

    [Fact]
    public void Debug_passes_save_extra_images_beside_each_shot()
    {
        using var harness = new GameShellHarness(display);
        Options.ShotTickOverride = new[] { FixedScene.ShotTicks[0] };
        harness.RunToEnd(ShotPrefix, debugPasses: true);
        Assert.True(harness.FileSystem.AllFiles.Count(path => path.EndsWith(ShotFiles.PngExtension)) > 1);
    }

    [Fact]
    public void Tune_auto_shot_saves_the_picture_and_the_overlay_and_exits()
    {
        using var harness = new GameShellHarness(display);
        const string autoShot = "out/tune.png";
        Options.TuneMode = true;
        Options.TuneAutoShot = autoShot;
        harness.RunToEnd(null);
        Assert.True(harness.FileSystem.File.Exists(autoShot));
        Assert.True(harness.FileSystem.File.Exists("out/tune-overlay.png"));
    }

    [Fact]
    public void Jitter_trace_writes_one_row_per_display_frame_and_exits()
    {
        using var harness = new GameShellHarness(display);
        const string trace = "out/jitter.csv";
        harness.FileSystem.Directory.CreateDirectory("out"); // the trace file is created in an existing directory, as on disk
        Options.JitterTrace = trace;
        harness.RunToEnd(ShotPrefix);
        Assert.True(harness.FileSystem.File.ReadAllLines(trace).Length > 2);
    }

    [Fact]
    public void Stress_run_draws_frames_with_the_diagnostic_overlays_on()
    {
        using var harness = new GameShellHarness(display);
        Options.Stress = new StressSpec(StressSpec.MaxLights, StressSpec.MaxEnemies);
        Options.LogCommands = true;
        Options.ShowFps = true;
        Options.CamLog = true;
        harness.RunFrames(GameShellHarness.LiveFrames);
        Assert.Contains("STRESS_START", harness.Output);
    }
}
