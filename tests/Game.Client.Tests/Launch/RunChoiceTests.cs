using Game.Client.Launch;
using Game.Core.Balancing;
using Xunit;

namespace Game.Client.Tests.Launch;

public class RunChoiceTests
{
    const ulong Repeatable = 7, Fresh = 991, Asked = 55;

    static RunChoice Choose(RunOptions run, bool playersGame) => RunChoice.For(run, playersGame, Repeatable, () => Fresh);

    // Breaks if every game somebody plays has the same monsters, or ignores the balance file's difficulty.
    [Fact]
    public void A_played_game_gets_a_fresh_seed_and_the_files_difficulty() =>
        Assert.Equal(new RunChoice(Fresh, null), Choose(new RunOptions(), playersGame: true));

    // Breaks if a baseline run stops repeating, or follows a difficulty edited into the file.
    [Fact]
    public void Any_other_run_gets_the_repeatable_seed_and_medium() =>
        Assert.Equal(new RunChoice(Repeatable, Difficulty.Medium), Choose(new RunOptions(), playersGame: false));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void What_the_launch_asks_for_wins(bool playersGame) =>
        Assert.Equal(new RunChoice(Asked, Difficulty.Hard), Choose(new RunOptions { Seed = Asked, Difficulty = Difficulty.Hard }, playersGame));
}
