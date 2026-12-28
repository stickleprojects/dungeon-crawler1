using System;
using Game.Core.Balancing;

namespace Game.Client.Launch;

/// <summary>The seed and difficulty a run is played with. A null difficulty is the one the balance file asks for.</summary>
public readonly record struct RunChoice(ulong Seed, Difficulty? Difficulty)
{
    /// <summary>Whether somebody plays this run: a live game that no play script or stress bot drives.</summary>
    /// <param name="playedMode">The kind of run is one a person plays (<see cref="Runs.RunMode.IsPlayed"/>).</param>
    public static bool PersonPlays(bool playedMode, RunOptions run, bool stressRun) => playedMode && run.PlayScript == null && !stressRun;

    /// <summary>
    /// What the launch asks for wins. Otherwise a game somebody plays gets a new seed and the balance file's difficulty, and a run
    /// whose results are compared with earlier ones (screenshots, tuning, traces, play scripts, stress runs, the playtester) gets
    /// <paramref name="repeatableSeed"/> and medium.
    /// </summary>
    /// <param name="playersGame">A live run that no script or bot drives.</param>
    /// <param name="freshSeed">A seed no earlier run is likely to have had.</param>
    public static RunChoice For(RunOptions run, bool playersGame, ulong repeatableSeed, Func<ulong> freshSeed) => new(
        run.Seed ?? (playersGame ? freshSeed() : repeatableSeed),
        run.Difficulty ?? (playersGame ? null : Core.Balancing.Difficulty.Medium));

    /// <summary>
    /// Whether the player is asked for a difficulty on the start screen: only in a game somebody plays, and not when the launch already
    /// names a difficulty, or a seed (a run being played again, or compared with another).
    /// </summary>
    public static bool AsksOnStartScreen(RunOptions run, bool playersGame) => playersGame && run.Difficulty == null && run.Seed == null;
}
