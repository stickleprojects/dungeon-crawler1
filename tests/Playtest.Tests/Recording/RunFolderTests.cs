using System;
using System.IO.Abstractions.TestingHelpers;
using Xunit;
using Playtest.Recording;

namespace Playtest.Tests.Recording;

public class RunFolderTests
{
    const string Root = "/runs";

    sealed class StoppedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    static readonly TimeProvider _clock = new StoppedClock(new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero));

    /// <summary>Breaks if a run's files are not under a folder named for its time.</summary>
    [Fact]
    public void AFolderIsMadeForTheRunWithAPlaceForPictures()
    {
        var fileSystem = new MockFileSystem();

        var folder = RunFolder.Create(fileSystem, Root, _clock);

        Assert.Equal(fileSystem.Path.GetFullPath("/runs/20260304-050607"), folder.Path);
        Assert.True(fileSystem.Directory.Exists(fileSystem.Path.GetDirectoryName(folder.PicturePath(0))));
    }

    /// <summary>Breaks if a second run in the same second writes over the first.</summary>
    [Fact]
    public void ASecondRunInTheSameSecondGetsItsOwnFolder()
    {
        var fileSystem = new MockFileSystem();
        var first = RunFolder.Create(fileSystem, Root, _clock);

        Assert.Equal(first.Path + "-2", RunFolder.Create(fileSystem, Root, _clock).Path);
    }

    /// <summary>Breaks if runs default to somewhere else, such as inside the repository.</summary>
    [Fact]
    public void RunsDefaultToTheUsersDataFolder()
    {
        var fileSystem = new MockFileSystem();

        string root = RunFolder.DefaultRoot(fileSystem);

        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), root);
        Assert.EndsWith(fileSystem.Path.Combine("dungeon-crawler1", "playtests"), root);
    }
}
