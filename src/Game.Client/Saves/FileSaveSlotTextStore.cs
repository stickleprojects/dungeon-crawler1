using System;
using System.IO.Abstractions;

namespace Game.Client.Saves;

/// <summary>Each slot in its own file, so that a damaged one costs only that slot.</summary>
public sealed class FileSaveSlotTextStore : ISaveSlotTextStore
{
    readonly IFileSystem _fileSystem;
    readonly Func<string, string> _fullPathFor;

    /// <param name="fullPathFor">The full path of a file of this name.</param>
    public FileSaveSlotTextStore(IFileSystem fileSystem, Func<string, string> fullPathFor)
    {
        _fileSystem = fileSystem;
        _fullPathFor = fullPathFor;
    }

    public static FileSaveSlotTextStore InUserData() => new(new FileSystem(), PlayerDataPaths.FullPath);

    public static string FileNameFor(int slotNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slotNumber, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(slotNumber, ISaveSlotTextStore.SlotCount);
        return $"save-slot-{slotNumber}.json";
    }

    public string? ReadSlotText(int slotNumber)
    {
        string path = PathOf(slotNumber);
        return _fileSystem.File.Exists(path) ? _fileSystem.File.ReadAllText(path) : null;
    }

    public void WriteSlotText(int slotNumber, string text) => AtomicFile.ReplaceText(_fileSystem, PathOf(slotNumber), text);

    public void DeleteSlotText(int slotNumber)
    {
        string path = PathOf(slotNumber);
        if (_fileSystem.File.Exists(path)) _fileSystem.File.Delete(path);
    }

    string PathOf(int slotNumber) => _fullPathFor(FileNameFor(slotNumber));
}
