using System.Collections.Generic;
using System.IO;
using Game.Client.Maps;

namespace Game.Client.Tests.Support;

/// <summary>The repo's level files, except for the names a test gives its own text, or marks as absent with null.</summary>
sealed class OverlayLevelFiles(Dictionary<string, string?> replaced) : ILevelFiles
{
    public string ReadText(string name) => replaced.TryGetValue(name, out var text)
        ? text ?? throw new FileNotFoundException("absent in this test", name)
        : new EmbeddedLevelFiles().ReadText(name);
}
