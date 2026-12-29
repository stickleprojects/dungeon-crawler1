using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Items;

namespace Game.Core.Heroes;

/// <summary>
/// The one line of text of a <see cref="LevelCarryOver"/>, for a save, a log line and a command line argument, so it has no spaces:
/// <c>hp:30,fire_staff:yes,in_hand:sword,torch_lit:no,weapon:none,body:none,head:none,light:torch,charm:none</c>.
/// Every key must be there exactly once; the order does not matter when reading.
/// </summary>
public static class LevelCarryOverTextCodec
{
    internal const string HpKey = "hp", OwnsFireStaffKey = ItemNames.FireStaff, WieldedWeaponKey = "in_hand", TorchLitKey = "torch_lit";

    const string EmptySlotWord = "none", TrueWord = "yes", FalseWord = "no";
    const char PartSeparator = ',', KeyValueSeparator = ':';

    internal static string KeyFor(EquipSlot slot) => slot switch
    {
        EquipSlot.Weapon => "weapon",
        EquipSlot.Body => "body",
        EquipSlot.Head => "head",
        EquipSlot.Light => "light",
        EquipSlot.Charm => "charm",
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "no key for this equipment slot"),
    };

    public static string Format(LevelCarryOver carried)
    {
        static string YesNo(bool value) => value ? TrueWord : FalseWord;
        var parts = new List<(string Key, string Value)>
        {
            (HpKey, carried.Hp.ToString(CultureInfo.InvariantCulture)),
            (OwnsFireStaffKey, YesNo(carried.HasFireStaff)),
            (WieldedWeaponKey, carried.Weapon == WeaponKind.Melee ? ItemNames.Sword : ItemNames.FireStaff),
            (TorchLitKey, YesNo(carried.TorchLit)),
        };
        foreach (var slot in Enum.GetValues<EquipSlot>())
            parts.Add((KeyFor(slot), TypeTables.Item(carried.Items[(int)slot])?.Name ?? EmptySlotWord));
        return string.Join(PartSeparator, parts.Select(p => $"{p.Key}{KeyValueSeparator}{p.Value}"));
    }

    /// <summary>Reads what <see cref="Format"/> writes; throws <see cref="InvalidLevelCarryOverException"/> naming what is wrong.</summary>
    public static LevelCarryOver Parse(string text)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in text.Split(PartSeparator))
        {
            var pair = part.Split(KeyValueSeparator);
            if (pair.Length != 2) throw new InvalidLevelCarryOverException(part, $"not a key{KeyValueSeparator}value");
            if (!values.TryAdd(pair[0], pair[1])) throw new InvalidLevelCarryOverException(pair[0], "given twice");
        }

        string Take(string key) =>
            values.Remove(key, out var value) ? value : throw new InvalidLevelCarryOverException(key, "missing");
        bool TakeYesNo(string key) => Take(key) switch
        {
            TrueWord => true,
            FalseWord => false,
            var word => throw new InvalidLevelCarryOverException(key, $"'{word}' is not {TrueWord} or {FalseWord}"),
        };

        var hpText = Take(HpKey);
        if (!int.TryParse(hpText, NumberStyles.None, CultureInfo.InvariantCulture, out int hp))
            throw new InvalidLevelCarryOverException(HpKey, $"'{hpText}' is not a whole number");
        bool hasFireStaff = TakeYesNo(OwnsFireStaffKey);
        var weapon = Take(WieldedWeaponKey) switch
        {
            ItemNames.Sword => WeaponKind.Melee,
            ItemNames.FireStaff => WeaponKind.Fireball,
            var word => throw new InvalidLevelCarryOverException(WieldedWeaponKey, $"'{word}' is not {ItemNames.Sword} or {ItemNames.FireStaff}"),
        };
        bool torchLit = TakeYesNo(TorchLitKey);
        var items = new Dictionary<EquipSlot, int>();
        foreach (var slot in Enum.GetValues<EquipSlot>())
        {
            var name = Take(KeyFor(slot));
            if (name == EmptySlotWord) continue;
            var item = TypeTables.AllItems.FirstOrDefault(i => i.Name == name)
                ?? throw new InvalidLevelCarryOverException(KeyFor(slot), $"'{name}' is no item");
            items[slot] = item.Id;
        }
        if (values.Count > 0) throw new InvalidLevelCarryOverException(values.Keys.First(), "not a carried value");
        return new LevelCarryOver(hp, hasFireStaff, weapon, torchLit, items);
    }
}
