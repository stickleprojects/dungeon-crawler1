using Xunit;
using Game.Client.Diagnostics;

namespace Game.Client.Tests.Diagnostics;

public class BuildStampTests
{
    [Fact]
    public void The_commit_is_what_follows_the_plus_and_the_configuration_is_passed_on()
    {
        Assert.Equal(new BuildStamp("1.0.0", "abc123", "Release"), BuildStamp.Parse("1.0.0+abc123", "Release"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1.0.0")]
    [InlineData("1.0.0+")]
    public void A_version_without_a_commit_says_unknown(string? version)
    {
        Assert.Equal(BuildStamp.Unknown, BuildStamp.Parse(version, "Debug").Commit);
    }

    // Breaks if the version is taken from the wrong side of the plus: the screen would show the hash as the version.
    [Theory]
    [InlineData("1.2.3+abc123", "1.2.3")]
    [InlineData("0.0.0-alpha.0.7", "0.0.0-alpha.0.7")]
    [InlineData("", BuildStamp.Unknown)]
    [InlineData(null, BuildStamp.Unknown)]
    public void The_version_is_what_comes_before_the_plus(string? informationalVersion, string version)
    {
        Assert.Equal(version, BuildStamp.Parse(informationalVersion, "Debug").Version);
    }

    // Each breaks if the label shown in the game loses the version, shows the whole hash, or fails on a short or missing one.
    [Theory]
    [InlineData("1.2.3+0123456789abcdef", "v1.2.3 0123456")]
    [InlineData("1.2.3+abc", "v1.2.3 abc")]
    [InlineData("1.2.3", "v1.2.3")]
    [InlineData(null, BuildStamp.Unknown)]
    public void The_label_is_the_version_and_the_short_commit(string? informationalVersion, string label)
    {
        Assert.Equal(label, BuildStamp.Parse(informationalVersion, "Debug").DisplayLabel);
    }

    [Fact]
    public void A_missing_configuration_says_unknown()
    {
        Assert.Equal(BuildStamp.Unknown, BuildStamp.Parse("1.0.0+abc123", null).Configuration);
    }

    [Fact]
    public void The_built_client_assembly_carries_its_configuration()
    {
        Assert.NotEqual(BuildStamp.Unknown, BuildStamp.Of(typeof(GameShell).Assembly).Configuration);
    }

    [Fact]
    public void The_built_client_assembly_carries_the_commit_of_this_git_checkout()
    {
        Assert.NotEqual(BuildStamp.Unknown, BuildStamp.Of(typeof(GameShell).Assembly).Commit);
    }
}
