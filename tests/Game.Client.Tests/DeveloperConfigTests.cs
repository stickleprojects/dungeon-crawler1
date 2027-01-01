using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests;

public sealed class DeveloperConfigTests
{
    const string Key = DeveloperConfig.ReplayOverwritesNextLevelStateKey;

    // Breaks if the value is not read, or a comment or blank line is taken for a setting.
    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void The_setting_is_read(string value, bool expected) =>
        Assert.Equal(new DeveloperConfig(expected), DeveloperConfig.Parse($"# a comment\n\n{Key} = {value}  # why\r\n"));

    // Breaks if the shipped file cannot be read, or stops replacing by default.
    [Fact]
    public void The_shipped_file_replaces() => Assert.True(DeveloperConfig.Load(new EmbeddedLevelFiles()).ReplayOverwritesNextLevelState);

    // Breaks if a slip in the file is dropped silently, or the error blames another name.
    [Theory]
    [InlineData("", Key)]
    [InlineData(Key + " = yes", Key)]
    [InlineData(Key + " true", Key + " true")]
    [InlineData(Key + " = true\n" + Key + " = false", Key)]
    [InlineData("replay_overwrite = true", "replay_overwrite")]
    public void A_wrong_file_is_refused_by_name(string text, string property) =>
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => DeveloperConfig.Parse(text)).Property);
}
