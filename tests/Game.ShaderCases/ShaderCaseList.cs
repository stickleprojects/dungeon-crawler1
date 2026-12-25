using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace Game.ShaderCases;

/// <summary>
/// Every shader case. Each public method a case class declares is a case, so none can be left out: it runs once, or once for each
/// <see cref="CaseDataAttribute"/> or each value of its <see cref="CaseSourceAttribute"/>. The class takes a <see cref="ShaderCanvas"/>.
/// </summary>
public static class ShaderCaseList
{
    public static IReadOnlyList<ShaderCase> All { get; } =
    [
        .. Of(typeof(LitShaderCases)),
        .. Of(typeof(LitCharacterLookCases)),
        .. Of(typeof(LitToneCases)),
        .. Of(typeof(SpriteShaderCases)),
    ];

    public static ShaderCase Named(string name) =>
        All.SingleOrDefault(shaderCase => shaderCase.Name == name) ?? throw new ArgumentException($"no shader case is named '{name}'", nameof(name));

    internal static IEnumerable<ShaderCase> Of(Type cases) =>
        cases.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .SelectMany(method => Runs(cases, method).Select(arguments => Case(cases, method, arguments)));

    static IEnumerable<object[]> Runs(Type cases, MethodInfo method)
    {
        var data = method.GetCustomAttributes<CaseDataAttribute>().Select(attribute => attribute.Arguments).ToList();
        var source = method.GetCustomAttribute<CaseSourceAttribute>();
        if (source != null) data.AddRange(SourceValues(cases, source.Property).Select(value => new[] { value }));
        if (data.Count == 0) data.Add([]);
        int wanted = method.GetParameters().Length;
        if (data.Any(arguments => arguments.Length != wanted))
        {
            throw new InvalidOperationException($"shader case '{cases.Name}.{method.Name}' takes {wanted} arguments and its data gives another number");
        }
        return data;
    }

    static IEnumerable<object> SourceValues(Type cases, string property)
    {
        var found = cases.GetProperty(property, BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException($"'{cases.Name}' has no public static property '{property}' to take case values from");
        var values = (found.GetValue(null) as IEnumerable<object>)?.ToList();
        return values != null && values.Count > 0 ? values : throw new InvalidOperationException($"the case source '{cases.Name}.{property}' lists no values");
    }

    static ShaderCase Case(Type cases, MethodInfo method, object[] arguments)
    {
        string name = $"{cases.Name}.{method.Name}";
        if (arguments.Length > 0) name += $"({string.Join(", ", arguments.Select(argument => Convert.ToString(argument, CultureInfo.InvariantCulture)))})";
        return new ShaderCase(name, canvas =>
        {
            var instance = Activator.CreateInstance(cases, canvas);
            method.Invoke(instance, BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);
        });
    }
}
