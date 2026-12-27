using System;
using System.IO;
using System.IO.Abstractions;

namespace Game.Client.Audio;

/// <summary>Sound files kept as plain files in one folder (the desktop build copies them to an `audio` folder beside the executable).</summary>
public sealed class FolderAudioFiles : IAudioFiles
{
    /// <summary>The folder the launchers put the sound files in. `src/Audio.props` has the same word; change both or no sound is found.</summary>
    public const string FolderName = "audio";

    readonly IFileSystem _fileSystem;
    readonly string _folder;

    public FolderAudioFiles(IFileSystem fileSystem, string folder)
    {
        _fileSystem = fileSystem;
        _folder = folder;
    }

    /// <summary>The <see cref="FolderName"/> folder beside the running executable.</summary>
    public static FolderAudioFiles BesideExecutable() => new(new FileSystem(), Path.Combine(AppContext.BaseDirectory, FolderName));

    public byte[] ReadBytes(string name)
    {
        string path = _fileSystem.Path.Combine(_folder, name);
        if (!_fileSystem.File.Exists(path)) throw new FileNotFoundException($"sound file not found: '{path}'", path);
        return _fileSystem.File.ReadAllBytes(path);
    }
}
