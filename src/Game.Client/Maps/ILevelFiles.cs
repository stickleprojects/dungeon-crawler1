namespace Game.Client.Maps;

/// <summary>
/// Where level text comes from: the one seam between the level loader and wherever the levels are kept (a folder beside the executable
/// on the desktop, the APK's assets on Android). Core's loader takes text and a function for related files; this is that function.
/// The balance file ships beside the levels and is read through it too.
/// </summary>
public interface ILevelFiles
{
    /// <summary>The text of a level file (a `.tmj` map, a `.tsx` tileset or the balance file) by file name. Throws <see cref="System.IO.FileNotFoundException"/> naming the path when there is none.</summary>
    string ReadText(string name);
}
