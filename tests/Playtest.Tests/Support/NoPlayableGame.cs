using System;
using System.Collections.Generic;
using Playtest.Session;

namespace Playtest.Tests.Support;

/// <summary>For commands that must not start a journey's game.</summary>
static class NoPlayableGame
{
    public static IPlayableGame Make(ulong seed, string saveFolder, IReadOnlyList<string> mapFileNames) => throw new InvalidOperationException($"no journey is wanted, but seed {seed} was asked for");
}
