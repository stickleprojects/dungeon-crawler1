using System;

namespace Game.ShaderCases;

/// <summary>Arguments for one run of a shader case that takes parameters, like xunit's InlineData.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
sealed class CaseDataAttribute(params object[] arguments) : Attribute
{
    public object[] Arguments { get; } = arguments;
}

/// <summary>A public static property of the case class that lists the values of a case's one parameter, one run each.</summary>
[AttributeUsage(AttributeTargets.Method)]
sealed class CaseSourceAttribute(string property) : Attribute
{
    public string Property { get; } = property;
}
