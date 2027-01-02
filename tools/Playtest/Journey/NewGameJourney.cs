using System.Collections.Generic;
using Game.Bots;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Heroes;

namespace Playtest.Journey;

/// <summary>
/// A new game on the shipped levels: the bot wins level 1 on easy; LEVEL CLEARED, a tap, and the next level loads with the hero's state
/// carried. Everything is done by touch.
/// </summary>
public sealed class NewGameJourney(BotKind bot, int maxTicksToWinLevel) : IJourney
{
    public NewGameJourney() : this(BotKind.Expert, MaxTicksToWinLevel)
    {
    }

    public const string WinFirstLevel = "win level 1";

    /// <summary>The game time the bot has for the level, as long as the balance check gives it.</summary>
    public const int MaxTicksToWinLevel = BotGame.TickLimit;

    PlayLevelWithBot? _firstLevelTask;

    public const string CommandLineId = "new-game";

    public string Id => CommandLineId;

    public BotKind? Bot => bot;

    public int FirstLevelTicks { get; private set; }

    public IReadOnlyList<string> UnintendedTouches => _firstLevelTask?.UnintendedTouches ?? [];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Easy);
        string firstMap = game.View.MapName, heroAtStart = game.View.HeroAtStart;
        run.RunStep(WinFirstLevel, () => PlayFirstLevelToWin(run));
        var wonWith = HeroStateJson.Format(game.View.World.HeroState());
        run.LoadNextLevel();
        run.RunStep("carry the hero's state to the next level", () =>
        {
            JourneyRun.Require(wonWith != heroAtStart, "he won as he began, so this shows nothing carried");
            JourneyRun.Require(game.View.MapName != firstMap, $"{firstMap} was loaded again");
            JourneyRun.Require(game.View.HeroAtStart == wonWith, $"he won with {wonWith} and began with {game.View.HeroAtStart}");
        });
    }

    void PlayFirstLevelToWin(JourneyRun run)
    {
        var game = run.Game;
        JourneyRun.Require(game.View.World.Outcome == WorldOutcome.Playing, $"the level is {game.View.World.Outcome} before the bot plays");
        run.Actor.Can(new SimulatedWorldView(game.View.World));
        run.Actor.Can(new FingerDriver(game));
        _firstLevelTask = new PlayLevelWithBot(BotSettings.For(bot), maxTicksToWinLevel);
        run.Actor.AttemptsTo(_firstLevelTask);
        var world = game.View.World;
        FirstLevelTicks = world.TickCount;
        JourneyRun.Require(world.Outcome == WorldOutcome.LevelCleared,
            world.Outcome == WorldOutcome.HeroDead ? "the hero died" : $"not won in {maxTicksToWinLevel} ticks");
    }
}
