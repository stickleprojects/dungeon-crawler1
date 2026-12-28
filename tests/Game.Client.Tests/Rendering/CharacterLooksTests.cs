using System;
using System.Linq;
using Game.Client.Rendering;
using Game.Core.Entities;
using Xunit;

namespace Game.Client.Tests.Rendering;

public class CharacterLooksTests
{
    // Breaks if an enemy type is added to Core without a look, so it could not be drawn.
    [Fact]
    public void The_hero_and_every_enemy_type_have_a_look()
    {
        foreach (var type in TypeTables.AllEnemies.Append(TypeTables.Entity(EntityKind.Hero)))
            Assert.Equal(type.Look, CharacterLooks.Of(type.Kind).Id);
    }

    [Fact]
    public void Asking_for_the_look_of_a_chest_throws_and_names_the_look()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => CharacterLooks.Of(EntityKind.Chest));
        Assert.Contains(TypeTables.Entity(EntityKind.Chest).Look, error.Message);
    }

    // Breaks if the last slot's mark runs out of the range Lit.fx takes for a character: above 0 and below 0.75 of full alpha.
    [Fact]
    public void Every_slots_mark_is_a_characters_alpha()
    {
        for (int slot = 0; slot < CharacterLooks.ShaderSlots; slot++)
            Assert.InRange(CharacterLooks.MarkAlphaOf(slot), 1, (int)(0.75f * byte.MaxValue));
    }

    // Breaks if a self-lit look is added without saying which pictures the game draws for it (loading its level would throw), or a lit one asks for drawn ones that are never made.
    [Fact]
    public void Only_the_self_lit_looks_are_drawn_by_the_game()
    {
        Assert.All(CharacterLooks.All.ToArray(), look => Assert.Equal(look.SelfLit, look.Art != CharacterArt.Exported));
    }
}
