using System.Collections.Generic;
using System.IO;
using Game.Client.Maps;

namespace Playtest.Journey;

/// <summary>
/// The level files of a journey on its own maps: a level list of them and the maps, which are built into the tool; everything else
/// (balance, tile sets, settings) is the shipped one. With no maps named, all of it is the shipped one.
/// </summary>
public sealed class JourneyLevelFiles(ILevelFiles shipped, IReadOnlyList<string> mapFileNames) : ILevelFiles
{
    /// <summary>Playtest.csproj embeds the journey maps under this.</summary>
    const string ResourcePrefix = "journey-levels/";

    public string ReadText(string name)
    {
        if (mapFileNames.Count == 0) return shipped.ReadText(name);
        if (name == LevelOrder.ListFileName) return string.Join('\n', mapFileNames);
        using var stream = typeof(JourneyLevelFiles).Assembly.GetManifestResourceStream(ResourcePrefix + name);
        if (stream == null) return shipped.ReadText(name);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
