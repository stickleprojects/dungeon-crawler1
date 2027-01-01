using System.IO;
using Xunit;

namespace Game.Client.Tests;

public sealed class PlayerDataPathsTests
{
    // Breaks if a file lands outside the game's own folder, where another program's file of the same name could be.
    [Fact]
    public void A_file_is_in_the_games_own_folder()
    {
        string path = PlayerDataPaths.FullPath("some.file");
        Assert.Equal(("dungeon-crawler1", "some.file"), (Path.GetFileName(Path.GetDirectoryName(path)), Path.GetFileName(path)));
        Assert.True(Path.IsPathRooted(path));
    }
}
