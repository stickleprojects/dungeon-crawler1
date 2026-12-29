using Game.Client.Runs;
using Game.Core.Balancing;

namespace Playtest.Session;

/// <summary>Which game to hold. A null seed or difficulty is the fixed one of runs that are compared (<see cref="Game.Client.Launch.RunChoice"/>).</summary>
/// <param name="Map">A level name or a map file's path; null = the first level in the level list.</param>
/// <param name="HeroStartState">The state the hero is to start with, as a run log records it; null = what the map gives him.</param>
public sealed record GameRequest(string? Map, ulong? Seed = null, Difficulty? Difficulty = null, string? HeroStartState = null);

/// <summary>A game held still until asked: the seam between the play session and the real game (tests plant faults here).</summary>
public interface IHeldGame
{
    /// <summary>Carries out one frame.</summary>
    void Frame(HeldStep step);

    HeldFacts Facts { get; }

    /// <summary>The frame saved by the last step that asked for one.</summary>
    HeldPicture Picture { get; }

    /// <summary>What the last looked-at frame drew.</summary>
    DrawnFrame Drawn { get; }

    /// <summary>Writes a picture as a PNG.</summary>
    void SavePicture(string path, HeldPicture picture);

    RunIdentity Identity { get; }

    /// <summary>The numbers the game is played with.</summary>
    Balance Balance { get; }

    /// <summary>The map, its contents, lights and enemies, as a report records them.</summary>
    string RanOn { get; }
}

/// <summary>What must be the same for a run to replay: the game it ran on.</summary>
/// <param name="BalanceHash">The fingerprint of the balance values (<see cref="Balance.Hash"/>).</param>
/// <param name="HeroAtStart">The hero's state when the run began, as <see cref="Game.Core.Heroes.HeroStateJson"/> writes it.</param>
/// <param name="Commit">The commit the game was built from; uncommitted changes do not show.</param>
public sealed record RunIdentity(string Map, ulong MapHash, ulong Seed, int Width, int Height, int InternalHeight, float Density, string Commit, ulong BalanceHash, Difficulty Difficulty, string HeroAtStart);
