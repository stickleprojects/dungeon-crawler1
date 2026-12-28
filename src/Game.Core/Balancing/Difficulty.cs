namespace Game.Core.Balancing;

/// <summary>How hard a game is. <see cref="Medium"/> is the balanced baseline: the balance file's numbers as they are written.</summary>
public enum Difficulty { Easy, Medium, Hard }

/// <summary>The word for each difficulty, in the balance file, on the command line and in results.</summary>
public static class Difficulties
{
    /// <summary>The words there are, as a refusal lists them: "easy, medium or hard".</summary>
    public static string Choices { get; } = Listed(System.Array.ConvertAll(System.Enum.GetValues<Difficulty>(), difficulty => difficulty.Name()));

    static string Listed(string[] words) => string.Join(", ", words[..^1]) + " or " + words[^1];

    public static string Name(this Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => "easy",
        Difficulty.Medium => "medium",
        Difficulty.Hard => "hard",
        _ => throw new System.ArgumentOutOfRangeException(nameof(difficulty), difficulty, "unknown difficulty"),
    };

    public static bool TryParse(string? text, out Difficulty difficulty)
    {
        foreach (var each in System.Enum.GetValues<Difficulty>())
            if (each.Name() == text) { difficulty = each; return true; }
        difficulty = default;
        return false;
    }
}
