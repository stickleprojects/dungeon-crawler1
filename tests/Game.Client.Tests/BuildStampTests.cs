using Xunit;
using Game.Client.Diagnostics;

namespace Game.Client.Tests;

public class BuildStampTests
{
    [Fact]
    public void The_commit_is_what_follows_the_plus_and_the_configuration_is_passed_on()
    {
        Assert.Equal(new BuildStamp("abc123", "Release"), BuildStamp.Parse("1.0.0+abc123", "Release"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1.0.0")]
    [InlineData("1.0.0+")]
    public void A_version_without_a_commit_says_unknown(string? version)
    {
        Assert.Equal(BuildStamp.Unknown, BuildStamp.Parse(version, "Debug").Commit);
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
