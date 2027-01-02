using System;
using System.IO.Abstractions.TestingHelpers;
using Playtest.Journey;
using Xunit;

namespace Playtest.Tests.Journey;

public sealed class StepRecorderTests
{
    const string FolderPath = "/record";

    /// <summary>Breaks if a folder that is already there, with no steps in it, is refused.</summary>
    [Fact]
    public void AFolderThatExistsIsUsed()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.Directory.CreateDirectory(fileSystem.Path.Combine(FolderPath, StepRecorder.PicturesFolderName));

        _ = new StepRecorder(fileSystem, FolderPath);
        _ = new StepRecorder(fileSystem, FolderPath);

        Assert.True(fileSystem.Directory.Exists(FolderPath));
    }

    /// <summary>Breaks if a second run's steps are added to an earlier run's log.</summary>
    [Fact]
    public void AFolderThatHoldsStepsIsRefused()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(fileSystem.Path.Combine(FolderPath, StepRecorder.LogFileName), new MockFileData("{}"));

        var error = Assert.Throws<ArgumentException>(() => new StepRecorder(fileSystem, FolderPath));

        Assert.Equal("folder", error.ParamName);
    }
}
