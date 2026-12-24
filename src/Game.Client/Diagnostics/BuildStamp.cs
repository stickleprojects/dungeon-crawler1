using System.Reflection;

namespace Game.Client.Diagnostics;

/// <summary>Which build produced a result: the commit and the configuration (Debug or Release), as the SDK wrote them into the assembly.</summary>
public readonly record struct BuildStamp(string Commit, string Configuration)
{
    /// <summary>A build made without git, or without the attribute, says so rather than leaving a key out.</summary>
    public const string Unknown = "unknown";

    /// <summary>The SDK writes the informational version as <c>version+commit</c>.</summary>
    const char CommitSeparator = '+';

    public static BuildStamp Of(Assembly assembly) => Parse(
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
        assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration);

    public static BuildStamp Parse(string? informationalVersion, string? configuration)
    {
        var parts = informationalVersion?.Split(CommitSeparator);
        string commit = parts?.Length == 2 && parts[1].Length > 0 ? parts[1] : Unknown;
        return new BuildStamp(commit, string.IsNullOrEmpty(configuration) ? Unknown : configuration);
    }
}
