using System.IO;
using Game.Core.Balancing;

namespace Game.Core.Tests.Support;

/// <summary>
/// The balance the game ships, embedded in the test assembly, for tests that play a fight. They read its numbers from here rather than
/// repeating them, so that a change to the balance does not fail them by itself.
/// </summary>
public static class TestBalance
{
    const string Resource = "levels/balance.cfg";

    public static string Text { get; } = Read();

    public static Balance Shipped { get; } = Balance.Parse(Text);

    static string Read()
    {
        using var stream = typeof(TestBalance).Assembly.GetManifestResourceStream(Resource)
            ?? throw new FileNotFoundException($"no embedded resource '{Resource}'", Resource);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
