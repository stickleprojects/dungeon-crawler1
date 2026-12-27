using System.IO.Abstractions.TestingHelpers;
using Game.Client.Audio;
using Xunit;

namespace Game.Client.Tests.Audio;

public class FileAudioSettingsStoreTests
{
    const string Path = "data/app/settings.cfg";

    readonly MockFileSystem _files = new();

    FileAudioSettingsStore Store() => new(_files, Path);

    [Fact]
    public void Nothing_saved_gives_the_defaults() => Assert.Equal(AudioSettings.Default, Store().Load());

    // Breaks if a choice is lost, or crosses channels, between one launch and the next.
    [Fact]
    public void What_is_saved_is_loaded_by_the_next_launch()
    {
        var chosen = new AudioSettings(new ChannelSettings(2, true), new ChannelSettings(9, false));
        Store().Save(chosen);
        Store().Save(chosen); // over an existing file, as every later change is
        Assert.Equal(chosen, Store().Load());
    }

    [Theory]
    [InlineData("music_level = 11", "music_level")]
    [InlineData("sound_level = loud", "sound_level")]
    [InlineData("sound_muted = yes", "sound_muted")]
    [InlineData("volume = 3", "volume")]
    public void A_bad_setting_is_named(string line, string name)
    {
        _files.AddFile(Path, new MockFileData(line));
        var thrown = Assert.Throws<InputFormatException>(() => Store().Load());
        Assert.Equal($"{FileAudioSettingsStore.FileName}.{name}", thrown.Property);
    }

    [Fact]
    public void A_setting_twice_is_named()
    {
        _files.AddFile(Path, new MockFileData("music_level = 1\nmusic_level = 2"));
        Assert.Equal($"{FileAudioSettingsStore.FileName}.music_level", Assert.Throws<InputFormatException>(() => Store().Load()).Property);
    }

    [Fact]
    public void A_line_that_is_not_a_setting_is_refused()
    {
        _files.AddFile(Path, new MockFileData("louder please"));
        Assert.Equal(FileAudioSettingsStore.FileName, Assert.Throws<InputFormatException>(() => Store().Load()).Property);
    }
}
