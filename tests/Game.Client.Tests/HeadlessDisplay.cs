using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Xunit;

namespace Game.Client.Tests;

/// <summary>
/// A private Xvfb for the tests that create a real MonoGame window. It sets DISPLAY for the native SDL library (the .NET environment
/// call does not reach native getenv, which is how a window once opened on the real desktop) and refuses to run on anything else.
/// </summary>
public sealed class HeadlessDisplay : IDisposable
{
    const string XvfbProgram = "Xvfb";
    const string XvfbScreen = "1920x1080x24"; // wide enough for the tune window (1560 px)
    const string DisplayVariable = "DISPLAY";
    const string WaylandVariable = "WAYLAND_DISPLAY"; // SDL prefers Wayland when it is set, ignoring DISPLAY
    const string VideoDriverVariable = "SDL_VIDEODRIVER";
    const string X11Driver = "x11";
    const int StartupTimeoutMs = 20000;

    readonly Process _xvfb;
    public string Display { get; }

    [DllImport("libc", EntryPoint = "setenv")] static extern int NativeSetEnv(string name, string value, int overwrite);
    [DllImport("libc", EntryPoint = "unsetenv")] static extern int NativeUnsetEnv(string name);
    [DllImport("libc", EntryPoint = "getenv")] static extern IntPtr NativeGetEnv(string name);

    public HeadlessDisplay()
    {
        var start = new ProcessStartInfo(XvfbProgram, $"-displayfd 1 -screen 0 {XvfbScreen} -nolisten tcp")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        _xvfb = Process.Start(start) ?? throw new InvalidOperationException($"could not start {XvfbProgram}; install it (package xvfb) to run the rendering tests");
        var readTask = _xvfb.StandardOutput.ReadLineAsync();
        if (!readTask.Wait(StartupTimeoutMs) || string.IsNullOrWhiteSpace(readTask.Result))
        {
            _xvfb.Kill();
            throw new InvalidOperationException($"{XvfbProgram} did not report a display within {StartupTimeoutMs} ms");
        }
        Display = ":" + readTask.Result.Trim();
        NativeSetEnv(DisplayVariable, Display, 1);
        NativeUnsetEnv(WaylandVariable);
        NativeSetEnv(VideoDriverVariable, X11Driver, 1);
        RequireOwnDisplay();
    }

    /// <summary>Fails when the native DISPLAY is not ours: a test must never open a window on the user's screen.</summary>
    void RequireOwnDisplay()
    {
        string? native = Marshal.PtrToStringUTF8(NativeGetEnv(DisplayVariable));
        if (native != Display) throw new InvalidOperationException($"native DISPLAY is '{native}', expected the private Xvfb '{Display}': refusing to open a window");
        if (NativeGetEnv(WaylandVariable) != IntPtr.Zero) throw new InvalidOperationException($"{WaylandVariable} is still set: refusing to open a window");
    }

    public void Dispose()
    {
        if (!_xvfb.HasExited) _xvfb.Kill();
        _xvfb.Dispose();
    }
}

[CollectionDefinition(Name)]
public sealed class HeadlessCollection : ICollectionFixture<HeadlessDisplay>
{
    /// <summary>Every test that sets the static Options or runs GameShell is in this collection, so they run one at a time (Options and Console are static); GameShell tests share its one display.</summary>
    public const string Name = "headless";
}
