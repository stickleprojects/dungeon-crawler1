using System;
using System.IO;
using System.IO.Abstractions;
using System.Linq;

namespace Game.Client.Maps;

/// <summary>Levels kept as plain files in one folder (the desktop build copies them to a `levels` folder beside the executable).</summary>
public sealed class FolderLevelFiles : ILevelFiles
{
    /// <summary>The folder the launchers put the level files in. `src/Levels.props` has the same word; change both or no map is found.</summary>
    public const string FolderName = "levels";

    readonly IFileSystem _fileSystem;
    readonly string _folder;

    public FolderLevelFiles(IFileSystem fileSystem, string folder)
    {
        _fileSystem = fileSystem;
        _folder = folder;
    }

    /// <summary>The <see cref="FolderName"/> folder beside the running executable.</summary>
    public static FolderLevelFiles BesideExecutable() => new(new FileSystem(), Path.Combine(AppContext.BaseDirectory, FolderName));

    public string ReadText(string name)
    {
        string path = _fileSystem.Path.Combine(_folder, name);
        if (!ExistsWithExactCase(path)) throw new FileNotFoundException($"level file not found: '{path}'", path);
        return _fileSystem.File.ReadAllText(path);
    }

    // Windows ignores capitals and Android does not: a name that only works on one of them is refused on both.
    bool ExistsWithExactCase(string path) => _fileSystem.File.Exists(path)
        && _fileSystem.Directory.EnumerateFiles(_fileSystem.Path.GetDirectoryName(path)!).Any(file => _fileSystem.Path.GetFileName(file) == _fileSystem.Path.GetFileName(path));
}
