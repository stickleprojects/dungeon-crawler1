using Game.Core.Balancing;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests;

public class BalanceFileTests
{
    const string OtherPath = "mine.cfg";

    readonly EmbeddedLevelFiles _levels = new();

    // Breaks if a run without --balance reads anything but the shipped file, such as one that happens to lie in the working folder.
    [Fact]
    public void WithNoPathTheShippedFileIsReadAndTheWorkingFolderIsNot()
    {
        var files = new MockFileSystem();
        files.File.WriteAllText(BalanceFile.ShippedName, "not a balance file");

        Assert.Equal(TestBalance.Shipped.Hash, BalanceFile.Load(null, files, _levels).Hash);
    }

    [Fact]
    public void AGivenPathIsReadInsteadOfTheShippedFile()
    {
        var files = new MockFileSystem();
        const string hp = "hero.hp = ";
        files.File.WriteAllText(OtherPath, TestBalance.Text.Replace(hp + TestBalance.Shipped.Hero.Hp, hp + (TestBalance.Shipped.Hero.Hp + 1)));

        Assert.Equal(TestBalance.Shipped.Hero.Hp + 1, BalanceFile.Load(OtherPath, files, _levels).Hero.Hp);
    }

    // Breaks if a mistyped path quietly plays the shipped balance.
    [Fact]
    public void APathThatDoesNotExistThrowsNamingIt()
    {
        var error = Assert.Throws<FileNotFoundException>(() => BalanceFile.Load(OtherPath, new MockFileSystem(), _levels));

        Assert.Contains(OtherPath, error.FileName);
    }

    // Breaks if the difficulty asked for at launch is lost on the way to the numbers.
    [Fact]
    public void TheDifficultyAskedForIsPlayed() =>
        Assert.Equal(Difficulty.Easy, BalanceFile.Load(null, new MockFileSystem(), _levels, Difficulty.Easy).Difficulty);
}
