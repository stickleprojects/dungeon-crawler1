using System;
using System.Collections.Generic;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Core.Saves;
using Game.Core.Tests.Support;

namespace Game.Client.Tests.Support;

/// <summary>Made-up saved games for tests.</summary>
static class SampleSaves
{
    /// <summary>A date a screen or a file can be checked for.</summary>
    public static readonly DateTimeOffset Date = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A hero who is not the new hero: hurt and with the fire staff.</summary>
    public static HeroState Veteran => HeroStateJson.Parse("""{"version":1,"hp":3,"fire_staff":true}""", TestBalance.Shipped);

    /// <summary>A save that last reached <paramref name="level"/>, with <see cref="Veteran"/> kept for that level only.</summary>
    public static SaveSlot SampleSaveSlot(string level, string name = "SECOND", Difficulty difficulty = Difficulty.Hard, int loopCount = 0,
        ulong seed = 41) =>
        new(level, name, difficulty, loopCount, seed, Date, new Dictionary<string, HeroState> { [level] = Veteran });
}
