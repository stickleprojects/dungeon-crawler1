using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using Game.Core.Balancing;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Items;

namespace Game.Core.Heroes;

/// <summary>
/// The JSON of a <see cref="HeroState"/>, for a save, a log line and a command line argument, so it is one line with no spaces:
/// <c>{"version":1,"hp":30,"fire_staff":true,"in_hand":"sword","torch_lit":false,"weapon":null,"body":null,"head":null,"light":"torch","charm":null}</c>.
/// <see cref="Format"/> writes every property; <see cref="Parse"/> needs only the version and takes the rest from <see cref="HeroState.NewHero(Balance)"/>.
/// The properties and their rules are in <c>docs/adr/132-carried-hero-json.md</c>.
/// </summary>
public static class HeroStateJson
{
    internal const string HpKey = "hp", OwnsFireStaffKey = ItemNames.FireStaff, WieldedWeaponKey = "in_hand", TorchLitKey = "torch_lit";

    const string VersionKey = "version";
    /// <summary>Goes up when a property changes its meaning, not when one is added: older saves must keep loading.</summary>
    const int ShapeVersion = 1;

    internal static string KeyFor(EquipSlot slot) =>
        !Enum.IsDefined(slot) ? throw new ArgumentOutOfRangeException(nameof(slot), slot, "no key for this equipment slot")
        : slot switch
        {
            EquipSlot.Weapon => "weapon",
            EquipSlot.Body => "body",
            EquipSlot.Head => "head",
            EquipSlot.Light => "light",
            EquipSlot.Charm => "charm",
        };

    static string ItemName(WeaponKind weapon) =>
        !Enum.IsDefined(weapon) ? throw new ArgumentOutOfRangeException(nameof(weapon), weapon, "no item name for this weapon")
        : weapon switch
        {
            WeaponKind.Melee => ItemNames.Sword,
            WeaponKind.Fireball => ItemNames.FireStaff,
        };

    public static string Format(HeroState state)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber(VersionKey, ShapeVersion);
            json.WriteNumber(HpKey, state.Hp);
            json.WriteBoolean(OwnsFireStaffKey, state.HasFireStaff);
            json.WriteString(WieldedWeaponKey, ItemName(state.Weapon));
            json.WriteBoolean(TorchLitKey, state.TorchLit);
            foreach (var slot in Enum.GetValues<EquipSlot>())
                json.WriteString(KeyFor(slot), TypeTables.Item(state.Items[(int)slot])?.Name); // null: an empty slot
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>
    /// Reads what <see cref="Format"/> writes, or a part of it: what <paramref name="text"/> leaves out is as the new hero of
    /// <paramref name="balance"/> has it.
    /// Throws <see cref="InvalidHeroStateException"/> naming what is wrong.
    /// </summary>
    public static HeroState Parse(string text, Balance balance)
    {
        var newHero = HeroState.NewHero(balance);
        JsonDocument document;
        try { document = JsonDocument.Parse(text); }
        catch (JsonException e) { throw new InvalidHeroStateException(text, $"not JSON: {e.Message}"); }
        using var parsed = document;
        if (document.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidHeroStateException(text, "not a JSON object");

        var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
            if (!values.TryAdd(property.Name, property.Value)) throw new InvalidHeroStateException(property.Name, "given twice");

        static InvalidHeroStateException Wrong(string key, JsonElement value, string wanted) =>
            new(key, $"{value.GetRawText()} is not {wanted}");
        int Number(string key, JsonElement value) =>
            value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number : throw Wrong(key, value, "a whole number");
        bool TakeBool(string key, bool otherwise) =>
            !values.Remove(key, out var value) ? otherwise
            : value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean()
            : throw Wrong(key, value, "true or false");
        string Word(string key, JsonElement value) =>
            value.ValueKind == JsonValueKind.String ? value.GetString()! : throw Wrong(key, value, "a name");

        // First, so that a later shape is refused for its version and not for a property this one has not heard of.
        if (!values.Remove(VersionKey, out var version)) throw new InvalidHeroStateException(VersionKey, "missing");
        if (Number(VersionKey, version) != ShapeVersion) throw Wrong(VersionKey, version, $"{ShapeVersion}, the only one known");

        int hp = values.Remove(HpKey, out var hpValue) ? Number(HpKey, hpValue) : newHero.Hp;
        bool hasFireStaff = TakeBool(OwnsFireStaffKey, newHero.HasFireStaff);
        var weapon = newHero.Weapon;
        if (values.Remove(WieldedWeaponKey, out var inHand))
        {
            var name = Word(WieldedWeaponKey, inHand);
            var named = Enum.GetValues<WeaponKind>().Where(kind => ItemName(kind) == name).ToArray();
            weapon = named.Length == 1 ? named[0] : throw Wrong(WieldedWeaponKey, inHand, "a weapon he can hold");
        }
        bool torchLit = TakeBool(TorchLitKey, newHero.TorchLit);
        var items = new Dictionary<EquipSlot, ItemId?>();
        foreach (var slot in Enum.GetValues<EquipSlot>())
        {
            var key = KeyFor(slot);
            if (!values.Remove(key, out var value)) items[slot] = newHero.Items[(int)slot];
            else if (value.ValueKind == JsonValueKind.Null) items[slot] = null;
            else
            {
                var name = Word(key, value);
                var item = TypeTables.AllItems.FirstOrDefault(i => i.Name == name) ?? throw Wrong(key, value, "an item");
                items[slot] = item.Id;
            }
        }
        if (values.Count > 0) throw new InvalidHeroStateException(values.Keys.First(), "not a hero state value");
        var state = new HeroState(hp, hasFireStaff, weapon, torchLit, items);
        state.ValidateHealth(balance.MaxHpOf(EntityKind.Hero));
        return state;
    }
}
