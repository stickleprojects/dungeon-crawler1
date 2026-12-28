using System.IO;
using Game.Client.Maps;

namespace Game.Client.Tests.Support;

/// <summary>The repo's level and balance files, embedded in the test assembly, so tests of the real maps read no disk.</summary>
sealed class EmbeddedLevelFiles : ILevelFiles
{
    public string ReadText(string name)
    {
        string resource = "levels/" + name;
        using var stream = typeof(EmbeddedLevelFiles).Assembly.GetManifestResourceStream(resource)
            ?? throw new FileNotFoundException($"no embedded level '{resource}'", resource);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
