using System;
using System.IO;

namespace Game.Client;

/// <summary>Where the game keeps files in the player's own data folder (on Android, the app's private files).</summary>
public static class PlayerDataPaths
{
    const string AppFolderName = "dungeon-crawler1";

    public static string FullPath(string fileName) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), AppFolderName, fileName);
}
