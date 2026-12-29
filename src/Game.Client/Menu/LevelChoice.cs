using System.IO;
using System.Linq;
using Game.Client.Maps;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Menu;

/// <summary>A level offered on the start screen: the map it is loaded from and the words on its button.</summary>
public sealed record LevelChoice
{
    /// <summary>The characters of a file name that are spaces on its button.</summary>
    static readonly char[] _wordSeparators = ['-', '_'];

    /// <param name="mapFileName">As the level list names it, such as <c>cinder-halls.tmj</c>.</param>
    /// <param name="lineNumber">The line of the level list that names it, for the error when the font cannot write it.</param>
    public LevelChoice(string mapFileName, int lineNumber)
    {
        MapFileName = mapFileName;
        ButtonText = string.Join(' ', Path.GetFileNameWithoutExtension(mapFileName).Split(_wordSeparators)).ToUpperInvariant();
        if (ButtonText.Length == 0 || !ButtonText.All(PixelFont.Glyphs.ContainsKey))
            throw new LevelListFormatException($"has no button text the pixel font can write ('{ButtonText}')", lineNumber, mapFileName);
    }

    public string MapFileName { get; }

    /// <summary>The file name in words: <c>CINDER HALLS</c>.</summary>
    public string ButtonText { get; }
}
