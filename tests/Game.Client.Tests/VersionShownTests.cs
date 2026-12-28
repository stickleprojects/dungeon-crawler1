using Game.Client.Diagnostics.Stress;
using Game.Client.Launch;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests;

/// <summary>Which runs of the shell draw the version label. Saved pictures must not: they are compared byte for byte.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class VersionShownTests(HeadlessDisplay display)
{
    // Breaks if a normal live run loses the label.
    [Fact]
    public void A_live_run_shows_the_version()
    {
        using var harness = new GameShellHarness(display);
        Assert.True(harness.ShowsVersionAfterOneFrame());
    }

    // Breaks if the label gets into a logged run, which is measured (tools/perf-desktop.sh case E).
    [Fact]
    public void A_logged_live_run_does_not_show_the_version()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Diagnostics = new DiagnosticsOptions { LogCommands = true } };
        Assert.False(harness.ShowsVersionAfterOneFrame());
    }

    // Breaks if the label gets into a measured stress run and changes its draw counts.
    [Fact]
    public void A_stress_run_does_not_show_the_version()
    {
        using var harness = new GameShellHarness(display);
        harness.Options = new GameOptions { Stress = new StressOptions { Spec = new StressSpec(1, 0) } };
        Assert.False(harness.ShowsVersionAfterOneFrame());
    }
}
