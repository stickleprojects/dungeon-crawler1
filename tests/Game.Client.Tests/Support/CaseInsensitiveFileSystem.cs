using System;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;

namespace Game.Client.Tests.Support;

/// <summary>A mock file system that finds a file whatever the capitals of its name, as Windows does.</summary>
sealed class CaseInsensitiveFileSystem(MockFileSystem files) : IFileSystem
{
    public IFile File => new CaseInsensitiveFile(files);
    public IDirectory Directory => files.Directory;
    public IDirectoryInfoFactory DirectoryInfo => files.DirectoryInfo;
    public IDriveInfoFactory DriveInfo => files.DriveInfo;
    public IFileInfoFactory FileInfo => files.FileInfo;
    public IFileStreamFactory FileStream => files.FileStream;
    public IFileSystemWatcherFactory FileSystemWatcher => files.FileSystemWatcher;
    public IFileVersionInfoFactory FileVersionInfo => files.FileVersionInfo;
    public IPath Path => files.Path;
    public IRandomAccess RandomAccess => files.RandomAccess;
}

sealed class CaseInsensitiveFile(MockFileSystem files) : MockFile(files)
{
    public override bool Exists(string? path) => files.AllFiles.Any(file => string.Equals(file, files.Path.GetFullPath(path!), StringComparison.OrdinalIgnoreCase));

    public override string ReadAllText(string path) =>
        base.ReadAllText(files.AllFiles.Single(file => string.Equals(file, files.Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)));
}
