using System;
using System.IO.Abstractions.TestingHelpers;
using Playtest.Gates;
using Playtest.Recording;
using Playtest.Session;

namespace Playtest.Tests.Support;

/// <summary>A play session on a fake game, logging to a mock file system.</summary>
sealed class SessionRig
{
    public const int DelayTicks = 8, HashInterval = 30;
    const string Root = "/runs";

    public readonly MockFileSystem FileSystem = new();
    public readonly FakeGame Game = new();
    public readonly RunFolder Folder;
    public readonly PlaySession Session;
    readonly RunLog _log;

    public SessionRig(int delayTicks = DelayTicks)
    {
        Folder = RunFolder.Create(FileSystem, Root, TimeProvider.System);
        _log = new RunLog(FileSystem, Folder.LogPath);
        Session = new PlaySession(Game, _log, Referee.Standard(1f), Folder, delayTicks, HashInterval);
    }

    /// <summary>Closes the log and reads it: nothing more can be written after.</summary>
    public string CloseAndReadLog()
    {
        _log.Dispose();
        return FileSystem.File.ReadAllText(Folder.LogPath);
    }
}
