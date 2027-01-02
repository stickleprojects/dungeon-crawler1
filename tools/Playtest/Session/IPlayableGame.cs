using System.Collections.Generic;
using Game.Client.Menu;
using Game.Client.Runs;
using Game.Core;

namespace Playtest.Session;

/// <summary>A held game run as a player's game, from its start screen through its levels (tests plant faults here).</summary>
public interface IPlayableGame : IHeldGame
{
    /// <summary>The buttons of the start screen now up; none when a level is running.</summary>
    IReadOnlyList<StartButton> VisibleStartButtons { get; }

    /// <summary>How many levels have begun, a reload of the same one included.</summary>
    int LevelsStarted { get; }

    /// <summary>The commands the last frame's pointer gave the world, each with its answer.</summary>
    IReadOnlyList<PointerOutcome> PointerOutcomes { get; }

    /// <summary>The world being played, to be read only. There is none before the first level.</summary>
    World World { get; }

    /// <summary>What happened in the world on the last frame's tick; none where the frame stepped no tick.</summary>
    IReadOnlyList<WorldEvent> LastTickEvents { get; }

    string MapName { get; }

    /// <summary>The hero's state when the running level began.</summary>
    string HeroAtStart { get; }

    (int Width, int Height) ScreenSize { get; }

    float Density { get; }

    /// <summary>The screen pixel where a point of the floor is drawn in the last frame.</summary>
    (int X, int Y) FloorPointScreenPixel(Vec3 point);

    /// <summary>The floor under a screen pixel as a tap there would pick it in the last frame; null where it picks a wall instead.</summary>
    Vec3? FloorPointAtPixel(int x, int y);
}
