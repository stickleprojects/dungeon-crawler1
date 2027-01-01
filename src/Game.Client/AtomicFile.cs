using System;
using System.IO.Abstractions;

namespace Game.Client;

/// <summary>Writes text files so that a game stopped half way does not leave half a file.</summary>
public static class AtomicFile
{
    const string TemporarySuffix = ".new";

    /// <summary>Writes beside the file and then moves over it, making its folder first.</summary>
    public static void ReplaceText(IFileSystem fileSystem, string path, string text)
    {
        string folder = fileSystem.Path.GetDirectoryName(path) ?? throw new InvalidOperationException($"'{path}' is in no folder");
        if (folder.Length > 0) fileSystem.Directory.CreateDirectory(folder);
        string written = path + TemporarySuffix;
        fileSystem.File.WriteAllText(written, text);
        fileSystem.File.Move(written, path, overwrite: true);
    }
}
