namespace Game.Core.Balancing;

/// <summary>How hard a game is. <see cref="Medium"/> is the balanced baseline: the balance file's numbers as they are written.</summary>
public enum Difficulty { Easy, Medium, Hard }

/// <summary>Any of the difficulties together, such as those a map allows a monster on. The values are mixed into a map's content hash.</summary>
[System.Flags]
public enum DifficultySet { Easy = 1, Medium = 2, Hard = 4, All = Easy | Medium | Hard }

/// <summary>The word for each difficulty, in the balance file, on the command line and in results.</summary>
public static class Difficulties
{
    /// <summary>The words there are, as a refusal lists them: "easy, medium or hard".</summary>
    public static string Choices { get; } = Listed(System.Array.ConvertAll(System.Enum.GetValues<Difficulty>(), difficulty => difficulty.Name()));

    static string Listed(string[] words) => string.Join(", ", words[..^1]) + " or " + words[^1];

    public static string Name(this Difficulty difficulty) =>
        !System.Enum.IsDefined(difficulty) ? throw new System.ArgumentOutOfRangeException(nameof(difficulty), difficulty, "unknown difficulty")
        : difficulty switch
        {
            Difficulty.Easy => "easy",
            Difficulty.Medium => "medium",
            Difficulty.Hard => "hard",
        };

    public static DifficultySet ToSet(this Difficulty difficulty) =>
        !System.Enum.IsDefined(difficulty) ? throw new System.ArgumentOutOfRangeException(nameof(difficulty), difficulty, "unknown difficulty")
        : difficulty switch
        {
            Difficulty.Easy => DifficultySet.Easy,
            Difficulty.Medium => DifficultySet.Medium,
            Difficulty.Hard => DifficultySet.Hard,
        };

    public static bool Includes(this DifficultySet set, Difficulty difficulty) => (set & difficulty.ToSet()) != 0;

    public static bool TryParse(string? text, out Difficulty difficulty)
    {
        foreach (var each in System.Enum.GetValues<Difficulty>())
            if (each.Name() == text) { difficulty = each; return true; }
        difficulty = default;
        return false;
    }
}
