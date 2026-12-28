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

    // Breaks if a player is not asked, or a launch that already names its run, or nobody plays, stops to ask.
    [Theory]
    [InlineData(true, null, null, true)]
    [InlineData(false, null, null, false)]
    [InlineData(true, Difficulty.Hard, null, false)]
    [InlineData(true, null, 55UL, false)]
    public void Only_a_played_game_with_no_difficulty_or_seed_asks_on_the_start_screen(bool playersGame, Difficulty? difficulty, ulong? seed, bool asks) =>
        Assert.Equal(asks, RunChoice.AsksOnStartScreen(new RunOptions { Difficulty = difficulty, Seed = seed }, playersGame));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void What_the_launch_asks_for_wins(bool playersGame) =>
        Assert.Equal(new RunChoice(Asked, Difficulty.Hard), Choose(new RunOptions { Seed = Asked, Difficulty = Difficulty.Hard }, playersGame));

    // Breaks if a driven run counts as played (it would get a fresh seed, sound and saved settings), or a played one does not.
    [Theory]
    [InlineData(true, null, false, true)]
    [InlineData(false, null, false, false)]
    [InlineData(true, "", false, false)]
    [InlineData(true, null, true, false)]
    public void A_person_plays_a_live_run_that_nothing_drives(bool playedMode, string? playScript, bool stressRun, bool personPlays) =>
        Assert.Equal(personPlays, RunChoice.PersonPlays(playedMode, new RunOptions { PlayScript = playScript }, stressRun));
}
