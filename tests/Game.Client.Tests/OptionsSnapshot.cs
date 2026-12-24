using System;
using System.Linq;
using System.Reflection;

namespace Game.Client.Tests;

/// <summary>Remembers every static <see cref="Options"/> field when created and puts them back on dispose, so a test that sets options leaves none behind.</summary>
sealed class OptionsSnapshot : IDisposable
{
    readonly (FieldInfo Field, object? Value)[] _saved = typeof(Options).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => !field.IsLiteral)
        .Select(field => (field, field.GetValue(null)))
        .ToArray();

    public void Dispose()
    {
        foreach (var (field, value) in _saved) field.SetValue(null, value);
    }
}
