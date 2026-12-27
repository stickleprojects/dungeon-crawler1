using System.IO.Abstractions;
using Game.Client.Maps;
using Game.Core.Balancing;

namespace Game.Client;

/// <summary>Reads the balance a run plays with: the file the game ships among its level files, or one named at launch.</summary>
public static class BalanceFile
{
    /// <summary>The shipped file's name. `src/Levels.props` has the same word; change both or the game does not start.</summary>
    public const string ShippedName = "balance.cfg";

    /// <param name="path">A balance file to read instead of the shipped one; null = the shipped one. The working directory is never searched unasked.</param>
    public static Balance Load(string? path, IFileSystem fileSystem, ILevelFiles levels) =>
        Balance.Parse(path == null ? levels.ReadText(ShippedName) : fileSystem.File.ReadAllText(path));
}
