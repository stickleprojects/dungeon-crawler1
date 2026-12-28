using System.IO;
using Game.Client.Tests.Support;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Maps;
using Xunit;

namespace Game.Client.Tests.Maps;

public class FolderLevelFilesTests
{
    const string Folder = "levels";
    const string FileName = "a.tmj";

    // Breaks if the name is not looked up inside the given folder.
    [Fact]
    public void A_file_is_read_by_name_from_the_folder()
    {
        const string text = "level text";
        var fs = new MockFileSystem();
        fs.AddFile(fs.Path.Combine(Folder, FileName), new MockFileData(text));
        Assert.Equal(text, new FolderLevelFiles(fs, Folder).ReadText(FileName));
    }

    // Breaks if a missing level stops naming where it looked, leaving the reader to guess the folder.
    [Fact]
    public void A_missing_file_throws_and_names_the_path()
    {
        var fs = new MockFileSystem();
        var ex = Assert.Throws<FileNotFoundException>(() => new FolderLevelFiles(fs, Folder).ReadText(FileName));
        Assert.Equal(fs.Path.Combine(Folder, FileName), ex.FileName);
    }

    // Breaks if Windows, which ignores capitals, plays a level list that Android could not.
    [Fact]
    public void A_name_with_other_capitals_is_not_found_even_where_the_system_would_find_it()
    {
        var fs = new MockFileSystem();
        fs.AddFile(fs.Path.Combine(Folder, FileName), new MockFileData("level text"));
        var files = new FolderLevelFiles(new CaseInsensitiveFileSystem(fs), Folder);

        var ex = Assert.Throws<FileNotFoundException>(() => files.ReadText(FileName.ToUpperInvariant()));

        Assert.Equal(fs.Path.Combine(Folder, FileName.ToUpperInvariant()), ex.FileName);
    }
}
