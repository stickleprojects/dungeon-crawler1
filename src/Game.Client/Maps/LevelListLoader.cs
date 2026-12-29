using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core.Balancing;
using Game.Core.Maps;

namespace Game.Client.Maps;

/// <summary>
/// Reads the level list and loads every level it names, so that a mistake in a later level stops the launch and does not wait until
/// somebody has won the ones before. Every refusal is a <see cref="LevelListFormatException"/>. No sprites are loaded.
/// </summary>
public static class LevelListLoader
{
    public static LevelOrder Read(ILevelFiles levels)
    {
        try
        {
            return LevelOrder.Parse(levels.ReadText(LevelOrder.ListFileName));
        }
        catch (FileNotFoundException cause)
        {
            throw new LevelListFormatException(cause.Message, cause: cause);
        }
    }

    /// <summary>The listed levels in order, each able to be played and won at this balance.</summary>
    /// <param name="mapCheck">Warns of each map's findings, or with strict maps refuses it.</param>
    /// <param name="seed">A world is set up with it, to find what only that finds; which seed does not matter.</param>
    public static IReadOnlyList<Level> LoadInOrder(LevelOrder order, ILevelFiles levels, MapCheck mapCheck, Balance balance, ulong seed)
    {
        var loaded = new List<Level>();
        foreach (var mapFileName in order.MapFileNames)
        {
            Level level;
            try
            {
                level = LoadLevel(mapFileName, levels, mapCheck, balance, seed);
            }
            catch (Exception cause) // whatever is wrong with the map, say which line asked for it
            {
                throw new LevelListFormatException(cause.Message, order.LineNumberOf(mapFileName), mapFileName, cause);
            }
            if (!level.ObjectsOfType(MapObjectTypes.Chest).Any(chest => chest.Goal))
                throw new LevelListFormatException("has no goal chest, so it could never be won", order.LineNumberOf(mapFileName), mapFileName);
            loaded.Add(level);
        }
        return loaded;
    }

    // By name from the level files only: a file of the same name in the working folder is not the level that was listed.
    static Level LoadLevel(string mapFileName, ILevelFiles levels, MapCheck mapCheck, Balance balance, ulong seed)
    {
        var level = mapCheck.Check(new Level(mapFileName, Rooms.Load(mapFileName, levels)));
        level.Setup(seed, balance);
        return level;
    }
}
