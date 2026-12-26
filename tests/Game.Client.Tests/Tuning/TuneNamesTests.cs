using System.Linq;
using System.Reflection;
using Xunit;
using Game.Client.Tuning;

namespace Game.Client.Tests.Tuning;

public class TuneNamesTests
{
    static string[] AllNames() => typeof(TuneNames)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.IsLiteral && field.FieldType == typeof(string))
        .Select(field => (string)field.GetRawConstantValue()!)
        .ToArray();

    [Fact]
    public void NoTwoTuneNamesAreTheSameText()
    {
        // Two equal names would make --tune-set address one setting through two constants.
        var names = AllNames();
        Assert.Equal(names.Length, names.Distinct().Count());
    }

    [Fact]
    public void BothCharactersHaveTheirOwnNamesForEverySetting()
    {
        var hero = typeof(CharacterTuneNames).GetProperties().Select(p => (string)p.GetValue(TuneNames.Hero)!).ToArray();
        var banshee = typeof(CharacterTuneNames).GetProperties().Select(p => (string)p.GetValue(TuneNames.Banshee)!).ToArray();
        Assert.Empty(hero.Intersect(banshee));
        Assert.All(hero, name => Assert.Contains(name, AllNames()));
        Assert.All(banshee, name => Assert.Contains(name, AllNames()));
    }

    [Fact]
    public void EachBansheeNameIsTheMatchingHeroNameWithTheOtherPrefix()
    {
        // The two records have eleven positional strings each; a swapped pair would still be unique and present in the list.
        foreach (var property in typeof(CharacterTuneNames).GetProperties())
        {
            string hero = (string)property.GetValue(TuneNames.Hero)!;
            string banshee = (string)property.GetValue(TuneNames.Banshee)!;
            Assert.Equal(hero.Replace("hero_", "banshee_"), banshee);
        }
    }

    [Fact]
    public void EachShadeNameIsTheMatchingHeroNameWithTheOtherPrefix()
    {
        foreach (var property in typeof(CharacterTuneNames).GetProperties())
        {
            string hero = (string)property.GetValue(TuneNames.Hero)!;
            Assert.Equal(hero.Replace("hero_", "shade_"), (string)property.GetValue(TuneNames.Shade)!);
        }
    }

    [Fact]
    public void EachWardenNameIsTheMatchingHeroNameWithTheOtherPrefix()
    {
        foreach (var property in typeof(CharacterTuneNames).GetProperties())
        {
            string hero = (string)property.GetValue(TuneNames.Hero)!;
            Assert.Equal(hero.Replace("hero_", "warden_"), (string)property.GetValue(TuneNames.Warden)!);
        }
    }
}
