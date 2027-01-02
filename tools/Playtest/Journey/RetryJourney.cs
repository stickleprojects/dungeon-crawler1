using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Balancing;

namespace Playtest.Journey;

/// <summary>The monsters kill a hero who stands still, the player taps, and the same level starts again with him whole.</summary>
public sealed class RetryJourney : IJourney
{
    public const string LetMonstersKillHero = "let the monsters kill the hero";
    public const string Restart = "tap to try again";

    public const string CommandLineId = "die-and-retry";

    public string Id => CommandLineId;

    public IReadOnlyList<string> MapFileNames => ["journey-arena.tmj"];

    public void Play(JourneyRun run)
    {
        var game = run.Game;
        run.StartNewGame(Difficulty.Hard); // every monster is there, and he dies soonest
        string map = game.View.MapName, heroAtStart = game.View.HeroAtStart;
        run.RunStep(LetMonstersKillHero, () =>
        {
            var world = game.View.World;
            JourneyRun.Require(world.Hero.Hp == world.Hero.MaxHp, $"he starts with {world.Hero.Hp} hit points, not whole");
            JourneyRun.Require(world.Entities.Any(entity => entity.IsEnemy && entity.IsAlive), "no monster is there to kill him");
            int health = world.Hero.Hp, eventsBefore = game.WorldHistory.Count;
            run.RunFramesUntil(() => world.Outcome == WorldOutcome.HeroDead, "he is still alive", JourneyRun.MaxWorldEventFrames);
            run.RequireHealthLossOnlyFromMonsters(health, eventsBefore);
        });
        run.RunStep(Restart, () =>
        {
            JourneyRun.Require(game.View.World.Outcome == WorldOutcome.HeroDead, "he is not dead");
            JourneyRun.Require(game.View.LevelsStarted == 1, $"{game.View.LevelsStarted} levels have started, not 1");
            run.AdvancePastEndedLevel();
            run.RunFramesUntil(() => game.View.LevelsStarted == 2, "no level started again");
        });
        run.RunStep("start the same level with the hero whole", () =>
        {
            var world = game.View.World;
            JourneyRun.Require(game.View.MapName == map, $"{game.View.MapName} was loaded, not {map}");
            JourneyRun.Require(world.Outcome == WorldOutcome.Playing, $"the game is {world.Outcome}");
            JourneyRun.Require(world.Hero.Hp == world.Hero.MaxHp, $"he has {world.Hero.Hp} hit points, not {world.Hero.MaxHp}");
            JourneyRun.Require(game.View.HeroAtStart == heroAtStart, $"he began with {heroAtStart} and now with {game.View.HeroAtStart}");
        });
    }
}
