using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Playtest.Tests.Support;

/// <summary>
/// Finds the enums a record would write to JSON with no word converter of the game's own, so by number or code name. It asks the
/// serialiser what it writes, through nested records, derived types, nullables and collections, so a new property needs no listing.
/// </summary>
static class JsonEnumWordCheck
{
    /// <returns>One line naming the record, property and enum for each.</returns>
    public static IReadOnlyList<string> EnumPropertiesWithoutWordConverter(JsonSerializerOptions options, Type recordType)
    {
        var resolved = new JsonSerializerOptions(options) { TypeInfoResolver = options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver() };
        return
        [
            .. from record in ReachableTypeInfos(resolved, recordType)
               from property in record.Properties
               from held in ContainedTypes(resolved, property.PropertyType)
               where held.IsEnum && !UsesGameEnumConverter(resolved, property, held)
               let member = (property.AttributeProvider as MemberInfo)?.Name ?? property.Name
               select $"{record.Type.Name}.{member}: enum {held.Name} has no word converter",
        ];
    }

    static IEnumerable<JsonTypeInfo> ReachableTypeInfos(JsonSerializerOptions options, Type root)
    {
        var seen = new HashSet<Type>();
        var pending = new Queue<Type>([root]);
        while (pending.TryDequeue(out var type))
        {
            if (!seen.Add(type)) continue;
            var info = options.GetTypeInfo(type);
            yield return info;
            foreach (var derived in info.PolymorphismOptions?.DerivedTypes ?? []) pending.Enqueue(derived.DerivedType);
            foreach (var held in info.Properties.SelectMany(property => ContainedTypes(options, property.PropertyType))) pending.Enqueue(held);
        }
    }

    static IEnumerable<Type> ContainedTypes(JsonSerializerOptions options, Type declared)
    {
        var type = Nullable.GetUnderlyingType(declared) ?? declared;
        var info = options.GetTypeInfo(type);
        return info.Kind switch
        {
            JsonTypeInfoKind.Enumerable => ContainedTypes(options, info.ElementType!),
            JsonTypeInfoKind.Dictionary => ContainedTypes(options, info.KeyType!).Concat(ContainedTypes(options, info.ElementType!)),
            _ => [type],
        };
    }

    // The library's own converters write an enum as its number or its code name; neither is a word the game chose.
    static bool UsesGameEnumConverter(JsonSerializerOptions options, JsonPropertyInfo property, Type enumType) =>
        (property.CustomConverter ?? options.GetConverter(enumType)).GetType().Assembly != typeof(JsonSerializer).Assembly;
}
