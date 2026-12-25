using System;
using Android.Util;

namespace Game.Android.ShaderTests;

/// <summary>
/// The results in the device log, one line per case and a summary at the end. tools/emulator-shader-test.sh reads these lines:
/// change both together.
/// </summary>
sealed class LogcatReport
{
    const string Tag = "SHADERTEST";

    int _passed;
    int _failed;

    public void Passed(string name)
    {
        _passed++;
        Log.Info(Tag, $"PASS {name}");
    }

    public void Failed(string name, Exception error)
    {
        _failed++;
        Log.Error(Tag, $"FAIL {name}: {OneLine(error)}");
    }

    public void Summary() => Log.Info(Tag, $"SUMMARY total={_passed + _failed} passed={_passed} failed={_failed}");

    static string OneLine(Exception error) => $"{error.GetType().Name}: {error.Message}".ReplaceLineEndings(" | ");
}
