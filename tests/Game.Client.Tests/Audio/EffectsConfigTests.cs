using System;
using System.Linq;
using System.Text;
using Game.Client.Audio;
using Xunit;

namespace Game.Client.Tests.Audio;

public class EffectsConfigTests
{
    static string Shipped() => Encoding.UTF8.GetString(new EmbeddedAudioFiles().ReadBytes(EffectsConfig.FileName));

    // Breaks if a cue is added without a file, or the file names one that is not shipped: the game would not start.
    [Fact]
    public void The_shipped_file_gives_every_cue_a_shipped_sound()
    {
        var files = new EmbeddedAudioFiles();
        var config = EffectsConfig.Parse(Shipped());
        Assert.Equal(Enum.GetValues<SoundCue>().Order(), config.Keys.Order());
        Assert.All(config.Values, name => Assert.NotEmpty(files.ReadBytes(name)));
    }

    [Theory]
    [InlineData("sword_swing effects/a.wav")]
    [InlineData("sword_swing =")]
    [InlineData("sword_swish = effects/a.wav")]
    public void A_bad_line_names_its_number(string line)
    {
        var thrown = Assert.Throws<InputFormatException>(() => EffectsConfig.Parse("# comment\n" + line));
        Assert.Equal($"{EffectsConfig.FileName}[2]", thrown.Property);
    }

    [Fact]
    public void A_cue_listed_twice_names_the_second_line()
    {
        var thrown = Assert.Throws<InputFormatException>(() => EffectsConfig.Parse("sword_swing = a.wav\nsword_swing = b.wav"));
        Assert.Equal($"{EffectsConfig.FileName}[2]", thrown.Property);
    }

    [Fact]
    public void A_missing_cue_is_named()
    {
        string without = string.Join('\n', Shipped().Split('\n').Where(line => !line.StartsWith("warden_warning", StringComparison.Ordinal)));
        var thrown = Assert.Throws<InputFormatException>(() => EffectsConfig.Parse(without));
        Assert.Equal($"{EffectsConfig.FileName}.warden_warning", thrown.Property);
    }
}
