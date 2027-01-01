using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using Xunit;

namespace Game.Client.Tests;

public sealed class AtomicFileTests
{
    const string FilePath = "data/app/file.txt";
    const string BesideIt = FilePath + ".new";

    readonly MockFileSystem _fileSystem = new();

    [Fact]
    public void It_makes_the_folder_and_replaces_the_file()
    {
        AtomicFile.ReplaceText(_fileSystem, FilePath, "old");
        AtomicFile.ReplaceText(_fileSystem, FilePath, "new");
        Assert.Equal("new", _fileSystem.File.ReadAllText(FilePath));
        Assert.False(_fileSystem.File.Exists(BesideIt));
    }

    // Breaks if the file is written in place, so that a write that stops half way damages it. Here the write beside it fails.
    [Fact]
    public void A_write_that_fails_leaves_the_file_as_it_was()
    {
        AtomicFile.ReplaceText(_fileSystem, FilePath, "old");
        _fileSystem.AddFile(BesideIt, new MockFileData("") { Attributes = FileAttributes.ReadOnly });
        Assert.Throws<UnauthorizedAccessException>(() => AtomicFile.ReplaceText(_fileSystem, FilePath, "new"));
        Assert.Equal("old", _fileSystem.File.ReadAllText(FilePath));
    }
}
