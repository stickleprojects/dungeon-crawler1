using System.Collections.Generic;
using Game.Bots;

namespace Playtest.Journey;

/// <summary>
/// One scripted way through the game by touch, made of named steps. One serves one run. <see cref="JourneyCatalog"/> finds every class that
/// implements this; each needs a constructor with no parameters.
/// </summary>
public interface IJourney
{
    /// <summary>What the command line calls it, and its folder in a run.</summary>
    string Id { get; }

    /// <summary>The maps it is played on, in play order, from the journey maps built into the tool; none for the game's shipped levels.</summary>
    IReadOnlyList<string> MapFileNames => [];

    /// <summary>The bot that plays it; null where the steps alone do.</summary>
    BotKind? Bot => null;

    /// <summary>The ticks the bot's level took; 0 where no bot played.</summary>
    int FirstLevelTicks => 0;

    /// <summary>The bot's gestures that did something other than it meant. They do not fail the journey.</summary>
    IReadOnlyList<string> UnintendedTouches => [];

    /// <summary>Carries out its steps in order; a failed one throws <see cref="JourneyStepFailedException"/>.</summary>
    void Play(JourneyRun run);
}
