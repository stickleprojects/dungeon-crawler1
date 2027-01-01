using Game.Client.Maps;

namespace Game.Client;

/// <summary>
/// The settings for whoever develops the game, with no control in it: one <c>name = value</c> a line, <c>#</c> starts a comment.
/// Every setting must be there once; a missing, unknown, repeated or bad one is an <see cref="InputFormatException"/> naming it.
/// </summary>
/// <param name="ReplayOverwritesNextLevelState">
/// Whether winning a level again replaces the hero state the slot has saved for the next one; else he starts it with the older state.
/// </param>
public sealed record DeveloperConfig(bool ReplayOverwritesNextLevelState)
{
    /// <summary>The shipped file's name. `src/Levels.props` has the same word; change both or the game does not start.</summary>
    public const string ShippedName = "developer.cfg";

    public const string ReplayOverwritesNextLevelStateKey = "replay_overwrites_next_level_state";

    const char CommentMark = '#';
    const char ValueMark = '=';

    public static DeveloperConfig Load(ILevelFiles levels) => Parse(levels.ReadText(ShippedName));

    public static DeveloperConfig Parse(string text)
    {
        bool? replayOverwrites = null;
        foreach (var raw in text.Split('\n'))
        {
            string line = raw.Split(CommentMark)[0].Trim();
            if (line.Length == 0) continue;
            var parts = line.Split(ValueMark, 2);
            string key = parts[0].Trim();
            if (parts.Length != 2) throw new InputFormatException(key, $"'{line}' is not 'name {ValueMark} value'");
            if (key != ReplayOverwritesNextLevelStateKey) throw new InputFormatException(key, "is no developer setting");
            if (replayOverwrites != null) throw new InputFormatException(key, "is set twice");
            string value = parts[1].Trim();
            replayOverwrites = bool.TryParse(value, out bool parsed) ? parsed
                : throw new InputFormatException(key, $"'{value}' is not true or false");
        }
        return new DeveloperConfig(replayOverwrites
            ?? throw new InputFormatException(ReplayOverwritesNextLevelStateKey, $"is missing from {ShippedName}"));
    }
}
