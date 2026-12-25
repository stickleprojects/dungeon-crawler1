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

    // Breaks if two characters share a slot of the light shader, or a slot is outside its arrays.
    [Fact]
    public void Every_look_has_a_shader_slot_of_its_own()
    {
        var slots = CharacterLooks.All.ToArray().Select(look => look.ShaderSlot).ToList();

        Assert.Equal(slots.Count, slots.Distinct().Count());
        Assert.All(slots, slot => Assert.InRange(slot, 0, CharacterLooks.ShaderSlots - 1));
    }

    // Breaks if the last slot's mark runs out of the range Lit.fx takes for a character: above 0 and below 0.75 of full alpha.
    [Fact]
    public void Every_slots_mark_is_a_characters_alpha()
    {
        for (int slot = 0; slot < CharacterLooks.ShaderSlots; slot++)
            Assert.InRange(CharacterLooks.MarkAlphaOf(slot), 1, (int)(0.75f * byte.MaxValue));
    }
}
