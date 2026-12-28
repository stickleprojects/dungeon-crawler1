using System.IO;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Audio;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Audio;

[Collection(HeadlessCollection.Name)]
public class AudioFilesTests
{
    [Fact]
    public void A_sound_file_is_read_from_the_folder()
    {
        var files = new MockFileSystem();
        byte[] bytes = [1, 2, 3];
        files.AddFile("audio/effects/a.wav", new MockFileData(bytes));
        Assert.Equal(bytes, new FolderAudioFiles(files, "audio").ReadBytes("effects/a.wav"));
    }

    [Fact]
    public void A_missing_sound_file_is_named()
    {
        var thrown = Assert.Throws<FileNotFoundException>(() => new FolderAudioFiles(new MockFileSystem(), "audio").ReadBytes("effects/none.wav"));
        Assert.EndsWith("none.wav", thrown.FileName);
    }

    // Loads every shipped effect into MonoGame, on a sound driver that plays nothing (silent.runsettings) and at no volume. Breaks if
    // a shipped wav is in a format MonoGame cannot read, or a cue has no effect behind it.
    [Fact]
    public void Every_shipped_effect_loads_and_can_be_played()
    {
        var log = new StringWriter();
        var output = MonoGameSoundOutput.Open(new EmbeddedAudioFiles(), log);
        foreach (var cue in System.Enum.GetValues<SoundCue>()) output.Play(cue, 0f, 0f, 0f);
        Assert.IsType<MonoGameSoundOutput>(output);
        Assert.Empty(log.ToString());
    }
}
