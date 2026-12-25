using System;
using System.Reflection;

namespace Game.Client.Diagnostics;

/// <summary>Which build this is: the version (from the git tags), the commit and the configuration (Debug or Release), as the build wrote them into the assembly.</summary>
public readonly record struct BuildStamp(string Version, string Commit, string Configuration)
{
    /// <summary>A build made without git, or without the attribute, says so rather than leaving a key out.</summary>
    public const string Unknown = "unknown";

    /// <summary>The SDK writes the informational version as <c>version+commit</c>.</summary>
    const char CommitSeparator = '+';

    /// <summary>Put before the version on screen, as in the git tags.</summary>
    const string VersionPrefix = "v";

    /// <summary>Characters of the commit shown on screen: git's usual short hash.</summary>
    const int ShortCommitLength = 7;

    /// <summary>The version and short commit, as shown in the game.</summary>
    public string DisplayLabel
    {
        get
        {
            string version = Version == Unknown ? Unknown : VersionPrefix + Version;
            if (Commit == Unknown) return version;
            return $"{version} {Commit[..Math.Min(ShortCommitLength, Commit.Length)]}";
        }
    }

    public static BuildStamp Of(Assembly assembly) => Parse(
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
        assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration);

    public static BuildStamp Parse(string? informationalVersion, string? configuration)
    {
        var parts = informationalVersion?.Split(CommitSeparator);
        string commit = parts?.Length == 2 && parts[1].Length > 0 ? parts[1] : Unknown;
        string version = string.IsNullOrEmpty(parts?[0]) ? Unknown : parts[0];
        return new BuildStamp(version, commit, string.IsNullOrEmpty(configuration) ? Unknown : configuration);
    }
}
