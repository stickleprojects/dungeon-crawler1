using System;
using System.Diagnostics;

namespace Game.Client.Diagnostics;

/// <summary>When this process started, as the operating system records it (desktop and Android).</summary>
internal static class ProcessStart
{
    public static DateTimeOffset Utc()
    {
        using var process = Process.GetCurrentProcess();
        return process.StartTime.ToUniversalTime();
    }
}
