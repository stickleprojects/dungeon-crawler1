using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using Game.Bots;
using Game.Client;
using Game.Core.Balancing;

namespace BalanceCheck;

/// <summary>The share of games a bot should win at a difficulty, in percent; "at least X" runs to 100 and "at most X" from 0.</summary>
public sealed record WinRateTarget(BotKind Bot, Difficulty Difficulty, float LowestPercent, float HighestPercent);

/// <summary>One room of a map: its number in the level's plan, and the floor tiles it covers (x and z in tiles).</summary>
public sealed record Room(int PlanNumber, Rectangle FloorTiles);

/// <summary>
/// A level's goals file: the map, the win rates wanted and the rooms results are counted by. One thing a line, <c>#</c> starts a comment:
/// <c>map FILE</c>, <c>target BOT DIFFICULTY LOWEST HIGHEST</c> (percent) and <c>room NUMBER X Z WIDTH DEPTH</c> (tiles).
/// A bot and difficulty with no target are only reported.
/// </summary>
public sealed record LevelGoals(string MapPath, IReadOnlyList<WinRateTarget> WinRateTargets, IReadOnlyList<Room> Rooms)
{
    /// <summary>The word for each bot, on the command line, in the data files and in reports.</summary>
    public static readonly IReadOnlyDictionary<string, BotKind> BotKindWords = new Dictionary<string, BotKind>(StringComparer.Ordinal)
    {
        ["beginner"] = BotKind.Beginner,
        ["regular"] = BotKind.Regular,
        ["expert"] = BotKind.Expert,
        ["sword_only"] = BotKind.SwordOnly,
        ["fireball_only"] = BotKind.FireballOnly,
    };

    /// <summary>The lines of a data file that say something, as words, keyed by line number (from 1).</summary>
    public static IEnumerable<KeyValuePair<int, string[]>> SplitMeaningfulLines(string text)
    {
        const char commentMark = '#';
        return text.Split('\n')
            .Select((line, index) => KeyValuePair.Create(index + 1, line.Split(commentMark)[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .Where(line => line.Value.Length > 0);
    }

    public static LevelGoals Parse(string text)
    {
        const string mapWord = "map", targetWord = "target", roomWord = "room";
        const int mapWords = 2, targetWords = 5, roomWords = 6;
        const float wholePercent = 100f;
        string? map = null;
        var targets = new List<WinRateTarget>();
        var rooms = new List<Room>();
        foreach (var (number, words) in SplitMeaningfulLines(text))
        {
            InputFormatException Bad(string part, string why) => new($"line {number}.{part}", why);
            void Expect(int count)
            {
                if (words.Length != count) throw Bad(words[0], $"needs {count - 1} values, not {words.Length - 1}");
            }
            int Whole(int at, string part, int least)
            {
                int value = InputNumber.Convert($"line {number}.{part}", words[at], word => int.Parse(word, CultureInfo.InvariantCulture));
                return value >= least ? value : throw Bad(part, $"{value} is less than {least}");
            }
            float Percent(int at, string part)
            {
                float value = InputNumber.Float($"line {number}.{part}", words[at]);
                return value is >= 0f and <= wholePercent ? value : throw Bad(part, $"{words[at]} is not from 0 to 100");
            }

            switch (words[0])
            {
                case mapWord:
                    Expect(mapWords);
                    map = map == null ? words[1] : throw Bad(mapWord, "given twice");
                    break;
                case targetWord:
                    Expect(targetWords);
                    if (!BotKindWords.TryGetValue(words[1], out var bot)) throw Bad("bot", $"'{words[1]}' is not a bot");
                    if (!Difficulties.TryParse(words[2], out var difficulty)) throw Bad("difficulty", $"'{words[2]}' is not {Difficulties.Choices}");
                    var target = new WinRateTarget(bot, difficulty, Percent(3, "lowest"), Percent(4, "highest"));
                    if (target.LowestPercent > target.HighestPercent) throw Bad("highest", "is below the lowest");
                    if (targets.Any(other => other.Bot == bot && other.Difficulty == difficulty)) throw Bad(targetWord, "given twice for this bot and difficulty");
                    targets.Add(target);
                    break;
                case roomWord:
                    Expect(roomWords);
                    var room = new Room(Whole(1, "number", 1), new Rectangle(Whole(2, "x", 0), Whole(3, "z", 0), Whole(4, "width", 1), Whole(5, "depth", 1)));
                    if (rooms.Any(other => other.PlanNumber == room.PlanNumber)) throw Bad("number", $"room {room.PlanNumber} is given twice");
                    if (rooms.Any(other => other.FloorTiles.IntersectsWith(room.FloorTiles))) throw Bad(roomWord, "overlaps another room");
                    rooms.Add(room);
                    break;
                default:
                    throw Bad("word", $"'{words[0]}' is not {mapWord}, {targetWord} or {roomWord}");
            }
        }
        if (rooms.Count == 0) throw new InputFormatException(roomWord, "the file names no room");
        return new LevelGoals(map ?? throw new InputFormatException(mapWord, "is missing"), targets, rooms);
    }
}
