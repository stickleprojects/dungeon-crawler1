using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Heroes;
using Game.Core.Items;
using Xunit;

namespace Game.Core.Tests.Heroes;

/// <summary>The one line of text a save, a log and <c>--hero</c> say the carry-over in.</summary>
public class LevelCarryOverTextCodecTests
{
    const string ValidCarriedStateLine = "hp:7,fire_staff:yes,in_hand:fire_staff,torch_lit:yes,weapon:sword,body:none,head:none,light:torch,charm:instant_cast";

    // Breaks if the text changes: saved games and logged lines would no longer be read.
    [Fact]
    public void It_writes_every_value_by_name()
    {
        var carried = new LevelCarryOver(7, true, WeaponKind.Fireball, true, new Dictionary<EquipSlot, int>
        {
            [EquipSlot.Weapon] = TypeTables.AllItems.Single(item => item.Name == ItemNames.Sword).Id,
            [EquipSlot.Light] = TypeTables.TorchItem,
            [EquipSlot.Charm] = TypeTables.InstantCastItem,
        });

        Assert.Equal(ValidCarriedStateLine, LevelCarryOverTextCodec.Format(carried));
    }

    // Breaks if a value is read as another, or not at all.
    [Theory]
    [InlineData(ValidCarriedStateLine)]
    [InlineData("hp:30,fire_staff:no,in_hand:sword,torch_lit:no,weapon:none,body:none,head:none,light:none,charm:none")]
    public void What_it_reads_it_writes_back(string line) =>
        Assert.Equal(line, LevelCarryOverTextCodec.Format(LevelCarryOverTextCodec.Parse(line)));

    // Each breaks if bad text is read as something, or blames the wrong value.
    [Theory]
    [InlineData("hp:7", "hp:seven", "hp")]
    [InlineData("hp:7", "hp:-7", "hp")]
    [InlineData("hp:7", "hp:0", "hp")]
    [InlineData("hp:7", "hp: 7", "hp")]
    [InlineData("fire_staff:yes", "fire_staff:true", "fire_staff")]
    [InlineData("in_hand:fire_staff", "in_hand:torch", "in_hand")]
    [InlineData("torch_lit:yes", "torch_lit:", "torch_lit")]
    [InlineData("weapon:sword", "weapon:axe", "weapon")]
    [InlineData("weapon:sword", "weapon:torch", "weapon")]
    [InlineData("body:none", "body:none,tail:none", "tail")]
    [InlineData("body:none", "body", "body")]
    [InlineData("body:none", "body:none:none", "body:none:none")]
    [InlineData("body:none,", "", "body")]
    [InlineData("body:none", "body:none,body:none", "body")]
    [InlineData("charm:instant_cast", "charm:instant_cast,", "")]
    public void Bad_text_is_refused_naming_the_wrong_value(string good, string bad, string property) =>
        Assert.Equal(property, Assert.Throws<InvalidLevelCarryOverException>(
            () => LevelCarryOverTextCodec.Parse(ValidCarriedStateLine.Replace(good, bad))).Property);
}
