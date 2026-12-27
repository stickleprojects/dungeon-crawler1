using System.IO;
using Game.Client.Audio;

namespace Game.Client.Tests.Audio;

/// <summary>The repo's sound files, embedded in the test assembly, so tests of the shipped ones read no disk.</summary>
sealed class EmbeddedAudioFiles : IAudioFiles
{
    public byte[] ReadBytes(string name)
    {
        string resource = "audio/" + name;
        using var stream = typeof(EmbeddedAudioFiles).Assembly.GetManifestResourceStream(resource)
            ?? throw new FileNotFoundException($"no embedded sound file '{resource}'", resource);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }
}
