using System;
using Game.Client.Audio;
using Game.Client.Diagnostics.Stress;
using Game.Client.Launch;
using Game.Client.Saves;
using Game.Client.Tests.Audio;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests;

/// <summary>Which runs of the real game touch the speakers and the saved choices. Only a game somebody plays may.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class PlayerDevicesRunTests(HeadlessDisplay display)
{
    const string ShotPrefix = "out/shot";

    int _opened;
    int _loaded;

    sealed class CountingStore(Action onLoad) : IAudioSettingsStore
    {
        public AudioSettings Load()
        {
            onLoad();
            return AudioSettings.Default;
        }

        public void Save(AudioSettings settings) { }
    }

    PlayerDevices Devices() => new(() =>
    {
        _opened++;
        return new RecordingSoundOutput();
    }, new CountingStore(() => _loaded++), new MemorySaveSlotTextStore());

    [Fact]
    public void A_played_game_opens_the_sound_and_reads_the_choices()
    {
        using var harness = new GameShellHarness(display) { Devices = Devices() };
        harness.RunFrames(GameShellHarness.LiveFrames);
        Assert.Equal((1, 1), (_opened, _loaded));
    }

    [Fact]
    public void A_screenshot_run_touches_neither()
    {
        using var harness = new GameShellHarness(display) { Devices = Devices() };
        harness.RunToEnd(ShotPrefix);
        Assert.Equal((0, 0), (_opened, _loaded));
    }

    [Fact]
    public void A_play_script_run_touches_neither()
    {
        using var harness = new GameShellHarness(display) { Devices = Devices() };
        harness.Options = new GameOptions { Run = new RunOptions { PlayScript = "1,tap,banshee" } };
        harness.RunFrames(GameShellHarness.LiveFrames);
        Assert.Equal((0, 0), (_opened, _loaded));
    }

    [Fact]
    public void A_stress_run_touches_neither()
    {
        using var harness = new GameShellHarness(display) { Devices = Devices() };
        harness.Options = new GameOptions { Stress = new StressOptions { Spec = new StressSpec(1, 1) } };
        harness.RunFrames(GameShellHarness.LiveFrames);
        Assert.Equal((0, 0), (_opened, _loaded));
    }
}
