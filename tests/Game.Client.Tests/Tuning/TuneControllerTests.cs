using Game.Client.Runs;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Tuning;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Tuning;

public class TuneControllerTests
{
    const float AnyStep = 0.05f;
    const float WideMin = -1000f;
    const float WideMax = 1000f;
    const double AnyFrameSeconds = 1.0 / 60;
    const int ParameterCount = 4;
    const float FineStepTolerance = 1e-5f;
    const int DefaultOffset = 1; // how far a test moves a value away from its default
    const int TorchesOn = 1;
    const int TorchesOff = 0;
    const string ValuesLine = "line_of_values"; // what the shell's Tune.Line would give; the controller only passes it on

    readonly AnyInput _any;
    readonly FakeClock _clock;
    readonly MockFileSystem _files = new();
    readonly StringWriter _log = new();
    readonly List<TuneParam> _parameters = new();

    public TuneControllerTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _clock = new FakeClock(_any.AnyUtcTime());
        for (int i = 0; i < ParameterCount; i++) _parameters.Add(Param($"value_{i}", _any.AnyFloat()));
    }

    static TuneParam Param(string name, float value, float step = AnyStep, float min = WideMin, float max = WideMax)
    {
        var param = new TuneParam(name, value, step, min, max);
        return param;
    }

    TuneController Make(int startTick = 0, IReadOnlyList<TuneParam>? parameters = null) =>
        new(parameters ?? _parameters, () => ValuesLine, startTick, _files, _clock, _log);

    static readonly TuneKeys _pressRight = new() { RightPressed = true, RightHeld = true };
    static readonly TuneKeys _holdRight = new() { RightHeld = true };

    int SelectedIndex(TuneController controller) => controller.OverlayText().Rows.Select((row, index) => (row, index)).Single(pair => pair.row.IsSelected).index;

    [Fact]
    public void ARightPressChangesTheSelectedValueByOneStepAndALeftPressTheOtherWay()
    {
        var controller = Make();
        float start = _parameters[0].Value;
        controller.Update(_pressRight, AnyFrameSeconds);
        Assert.Equal(start + AnyStep, _parameters[0].Value, FineStepTolerance);
        controller.Update(new TuneKeys { LeftPressed = true, LeftHeld = true }, AnyFrameSeconds);
        Assert.Equal(start, _parameters[0].Value, FineStepTolerance);
    }

    [Fact]
    public void HoldingRightDoesNotRepeatBeforeTheDelayHasPassed()
    {
        var controller = Make();
        controller.Update(_pressRight, AnyFrameSeconds);
        float afterPress = _parameters[0].Value;
        controller.Update(_holdRight, TuneController.KeyRepeatDelaySeconds * _any.AnyFraction());
        Assert.Equal(afterPress, _parameters[0].Value);
    }

    [Fact]
    public void HoldingRightRepeatsOncePerIntervalAfterTheDelay()
    {
        var controller = Make();
        controller.Update(_pressRight, AnyFrameSeconds);
        float afterPress = _parameters[0].Value;
        controller.Update(_holdRight, TuneController.KeyRepeatDelaySeconds + TuneController.KeyRepeatIntervalSeconds);
        Assert.Equal(afterPress + AnyStep, _parameters[0].Value, FineStepTolerance);
        controller.Update(_holdRight, TuneController.KeyRepeatIntervalSeconds * _any.AnyFraction());
        Assert.Equal(afterPress + AnyStep, _parameters[0].Value, FineStepTolerance); // not due yet
        controller.Update(_holdRight, TuneController.KeyRepeatIntervalSeconds);
        Assert.Equal(afterPress + 2 * AnyStep, _parameters[0].Value, FineStepTolerance);
    }

    [Fact]
    public void ReleasingTheArrowRestartsTheRepeatDelayOnTheNextPress()
    {
        var controller = Make();
        controller.Update(_pressRight, AnyFrameSeconds);
        controller.Update(_holdRight, TuneController.KeyRepeatDelaySeconds);
        controller.Update(default, AnyFrameSeconds);
        controller.Update(_pressRight, AnyFrameSeconds);
        float afterSecondPress = _parameters[0].Value;
        controller.Update(_holdRight, TuneController.KeyRepeatDelaySeconds * _any.AnyFraction());
        Assert.Equal(afterSecondPress, _parameters[0].Value);
    }

    [Fact]
    public void LeftAndRightHeldTogetherChangeNothing()
    {
        var controller = Make();
        float start = _parameters[0].Value;
        controller.Update(new TuneKeys { LeftPressed = true, RightPressed = true, LeftHeld = true, RightHeld = true }, AnyFrameSeconds);
        Assert.Equal(start, _parameters[0].Value);
    }

    [Fact]
    public void ShiftMakesTheStepFineAndCtrlMakesItCoarse()
    {
        var controller = Make();
        float start = _parameters[0].Value;
        controller.Update(_pressRight with { ShiftHeld = true }, AnyFrameSeconds);
        Assert.Equal(start + AnyStep * TuneController.FineStepMultiplier, _parameters[0].Value, FineStepTolerance);
        _parameters[0].Value = start;
        controller.Update(_pressRight with { CtrlHeld = true }, AnyFrameSeconds);
        Assert.Equal(start + AnyStep * TuneController.CoarseStepMultiplier, _parameters[0].Value, FineStepTolerance);
    }

    [Fact]
    public void RepeatedStepsDoNotDriftBecauseValuesAreRoundedToFourDecimals()
    {
        // Ten steps of 0.1 from 0 give 1.0000001 in plain float arithmetic; rounding each result keeps it exact.
        const float step = 0.1f;
        const int steps = 10;
        var drifting = Param("drifting", 0f, step);
        var controller = Make(parameters: new[] { drifting });
        for (int i = 0; i < steps; i++) controller.Update(_pressRight, AnyFrameSeconds);
        Assert.Equal(1f, drifting.Value);
    }

    [Fact]
    public void AValueIsClampedToItsRange()
    {
        var bounded = Param("bounded", 0f, step: 1f, min: -1f, max: 1f);
        var controller = Make(parameters: new[] { bounded });
        for (int i = 0; i < ParameterCount; i++) controller.Update(_pressRight, AnyFrameSeconds);
        Assert.Equal(bounded.Max, bounded.Value);
        for (int i = 0; i < 2 * ParameterCount; i++) controller.Update(new TuneKeys { LeftPressed = true, LeftHeld = true }, AnyFrameSeconds);
        Assert.Equal(bounded.Min, bounded.Value);
    }

    [Fact]
    public void DownMovesTheSelectionOnAndWrapsFromTheLastToTheFirst()
    {
        var controller = Make();
        Assert.Equal(0, SelectedIndex(controller));
        controller.Update(new TuneKeys { DownPressed = true }, AnyFrameSeconds);
        Assert.Equal(1, SelectedIndex(controller));
        for (int i = 1; i < ParameterCount; i++) controller.Update(new TuneKeys { DownPressed = true }, AnyFrameSeconds);
        Assert.Equal(0, SelectedIndex(controller));
    }

    [Fact]
    public void UpWrapsFromTheFirstToTheLast()
    {
        var controller = Make();
        controller.Update(new TuneKeys { UpPressed = true }, AnyFrameSeconds);
        Assert.Equal(ParameterCount - 1, SelectedIndex(controller));
    }

    [Fact]
    public void ARightPressChangesTheSelectedValueAndNoOtherValue()
    {
        var controller = Make();
        controller.Update(new TuneKeys { DownPressed = true }, AnyFrameSeconds);
        var before = _parameters.Select(param => param.Value).ToList();
        controller.Update(_pressRight, AnyFrameSeconds);
        for (int i = 0; i < ParameterCount; i++)
        {
            if (i == 1) Assert.NotEqual(before[i], _parameters[i].Value);
            else Assert.Equal(before[i], _parameters[i].Value);
        }
    }

    [Fact]
    public void RResetsOnlyTheSelectedValueAndShiftRResetsAll()
    {
        var controller = Make();
        foreach (var param in _parameters) param.Value = param.Default + DefaultOffset;
        controller.Update(new TuneKeys { ResetPressed = true }, AnyFrameSeconds);
        Assert.Equal(_parameters[0].Default, _parameters[0].Value);
        Assert.All(_parameters.Skip(1), param => Assert.Equal(param.Default + DefaultOffset, param.Value));
        controller.Update(new TuneKeys { ResetPressed = true, ShiftHeld = true }, AnyFrameSeconds);
        Assert.All(_parameters, param => Assert.Equal(param.Default, param.Value));
    }

    [Theory]
    [InlineData(TorchesOn, TorchesOff)]
    [InlineData(TorchesOff, TorchesOn)]
    public void LTurnsTheTorchesOnWhenOffAndOffWhenOn(int before, int after)
    {
        var torches = Param(TuneNames.TorchesOn, before);
        var controller = Make(parameters: new[] { torches });
        controller.Update(new TuneKeys { TorchesPressed = true }, AnyFrameSeconds);
        Assert.Equal(after, torches.Value);
    }

    [Fact]
    public void TheTorchesCountAsOnAtTheThresholdAndOffJustBelowIt()
    {
        var torches = Param(TuneNames.TorchesOn, TuneController.TorchesOnThreshold);
        var controller = Make(parameters: new[] { torches });
        controller.Update(new TuneKeys { TorchesPressed = true }, AnyFrameSeconds);
        Assert.Equal(TorchesOff, torches.Value); // at the threshold they were on, so L turns them off
        torches.Value = MathF.BitDecrement(TuneController.TorchesOnThreshold);
        controller.Update(new TuneKeys { TorchesPressed = true }, AnyFrameSeconds);
        Assert.Equal(TorchesOn, torches.Value);
    }

    [Fact]
    public void LWithoutATorchesValueFails()
    {
        var controller = Make();
        Assert.Throws<InvalidOperationException>(() => controller.Update(new TuneKeys { TorchesPressed = true }, AnyFrameSeconds));
    }

    [Fact]
    public void FThenTInOneFrameGiveTickSixThenTickZero()
    {
        var controller = Make();
        var update = controller.Update(new TuneKeys { PresetTickPressed = true, StartTickPressed = true }, AnyFrameSeconds);
        Assert.Equal(new[] { TuneController.PresetTick, 0 }, update.RebuildTicks);
        Assert.False(update.Exit);
    }

    [Fact]
    public void FAtTheTickItJumpsToDoesNothing()
    {
        var controller = Make(startTick: TuneController.PresetTick);
        var update = controller.Update(new TuneKeys { PresetTickPressed = true }, AnyFrameSeconds);
        Assert.Empty(update.RebuildTicks);
    }

    [Fact]
    public void ANegativeStartTickCountsAsTickZero()
    {
        var controller = Make(startTick: -_any.AnyCount(ParameterCount));
        Assert.Contains("TICK 0", controller.OverlayText().HelpLines[0]);
        var update = controller.Update(new TuneKeys { StartTickPressed = true }, AnyFrameSeconds);
        Assert.Empty(update.RebuildTicks);
    }

    [Fact]
    public void TAtTickZeroDoesNothing()
    {
        var controller = Make();
        var update = controller.Update(new TuneKeys { StartTickPressed = true }, AnyFrameSeconds);
        Assert.Empty(update.RebuildTicks);
    }

    [Fact]
    public void FTwiceOnlyRebuildsTheFirstTime()
    {
        var controller = Make();
        var first = controller.Update(new TuneKeys { PresetTickPressed = true }, AnyFrameSeconds);
        var second = controller.Update(new TuneKeys { PresetTickPressed = true }, AnyFrameSeconds);
        Assert.Equal(new[] { TuneController.PresetTick }, first.RebuildTicks);
        Assert.Empty(second.RebuildTicks);
    }

    [Fact]
    public void EscapeLeavesAtOnceAndNothingElseInThatFrameHappens()
    {
        var controller = Make();
        foreach (var param in _parameters) param.Value = param.Default + DefaultOffset;
        var update = controller.Update(new TuneKeys { EscapePressed = true, ResetPressed = true, PresetTickPressed = true }, AnyFrameSeconds);
        Assert.True(update.Exit);
        Assert.Empty(update.RebuildTicks);
        Assert.All(_parameters, param => Assert.Equal(param.Default + DefaultOffset, param.Value));
    }

    [Fact]
    public void PPrintsTheValuesLineAndAppendsItToTheLogWithTheLocalTimeAndTheTick()
    {
        var controller = Make(startTick: TuneController.PresetTick);
        controller.Update(new TuneKeys { PrintPressed = true }, AnyFrameSeconds);
        string stamp = _clock.GetLocalNow().DateTime.ToString("s", CultureInfo.InvariantCulture);
        Assert.Equal($"# {stamp} tick={TuneController.PresetTick}\n{ValuesLine}\n", _files.File.ReadAllText(TuneStartSettings.TuneLogPath));
        Assert.Equal("TUNE " + ValuesLine + Environment.NewLine, _log.ToString());
    }

    [Fact]
    public void PAppendsToTheLogAndKeepsEarlierEntries()
    {
        var controller = Make();
        string earlier = "# earlier entry\n";
        _files.AddFile(TuneStartSettings.TuneLogPath, new MockFileData(earlier));
        controller.Update(new TuneKeys { PrintPressed = true }, AnyFrameSeconds);
        controller.Update(new TuneKeys { PrintPressed = true }, AnyFrameSeconds);
        string text = _files.File.ReadAllText(TuneStartSettings.TuneLogPath);
        Assert.StartsWith(earlier, text);
        Assert.Equal(2, text.Split(ValuesLine).Length - 1);
    }

    [Fact]
    public void PUsesTheTickTheControllerIsAtAfterAJump()
    {
        var controller = Make();
        controller.Update(new TuneKeys { PresetTickPressed = true }, AnyFrameSeconds);
        controller.Update(new TuneKeys { PrintPressed = true }, AnyFrameSeconds);
        Assert.Contains($"tick={TuneController.PresetTick}\n", _files.File.ReadAllText(TuneStartSettings.TuneLogPath));
    }

    [Fact]
    public void AShotIsRequestedOnceAfterTheSKey()
    {
        var controller = Make();
        Assert.False(controller.TakeShotRequest());
        controller.Update(new TuneKeys { ShotPressed = true }, AnyFrameSeconds);
        Assert.True(controller.TakeShotRequest());
        Assert.False(controller.TakeShotRequest());
    }

    [Fact]
    public void TheAutoShotIsDueOnTheThirdDrawnFrameOnly()
    {
        var controller = Make();
        var due = Enumerable.Range(1, TuneController.AutoShotFrame + 2).Select(_ => controller.FrameDrawn()).ToList();
        Assert.Equal(TuneController.AutoShotFrame, due.IndexOf(true) + 1);
        Assert.Single(due, true);
    }

    [Fact]
    public void TheNextShotPathCountsUpFromOne()
    {
        var controller = Make();
        string first = controller.NextShotPath();
        string second = controller.NextShotPath();
        Assert.Equal($"{TuneController.ShotDirectory}/tune-1{ShotFiles.PngExtension}", first);
        Assert.Equal($"{TuneController.ShotDirectory}/tune-2{ShotFiles.PngExtension}", second);
    }

    [Fact]
    public void TheNextShotPathSkipsFilesThatExist()
    {
        var controller = Make();
        int existing = _any.AnyCount(ParameterCount);
        for (int i = 1; i <= existing; i++) _files.AddEmptyFile($"{TuneController.ShotDirectory}/tune-{i}{ShotFiles.PngExtension}");
        Assert.Equal($"{TuneController.ShotDirectory}/tune-{existing + 1}{ShotFiles.PngExtension}", controller.NextShotPath());
    }

    [Fact]
    public void TheOverlayMarksTheSelectedRowAndAChangedValueAndPadsNameAndValue()
    {
        var named = Param("name_text", 1.5f);
        var controller = Make(parameters: new[] { named, Param("other", 2f) });
        named.Value = named.Default + DefaultOffset;
        var rows = controller.OverlayText().Rows;
        Assert.True(rows[0].IsSelected);
        Assert.False(rows[1].IsSelected);
        Assert.StartsWith(">name_text", rows[0].Text);
        Assert.EndsWith("2.5*", rows[0].Text);
        Assert.StartsWith(" other", rows[1].Text);
        Assert.EndsWith("2 ", rows[1].Text);
        Assert.Equal(rows[0].Text.Length, rows[1].Text.Length); // fixed columns, so the rows line up
    }

    [Fact]
    public void TheOverlayWritesValuesWithADotWhateverTheCulture()
    {
        var value = Param("v", 0.5f);
        var controller = Make(parameters: new[] { value });
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.EndsWith("0.5 ", controller.OverlayText().Rows[0].Text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void TheHelpLinesShowTheCurrentTick()
    {
        var controller = Make(startTick: TuneController.PresetTick);
        Assert.Contains($"TICK {TuneController.PresetTick}", controller.OverlayText().HelpLines[0]);
        controller.Update(new TuneKeys { StartTickPressed = true }, AnyFrameSeconds);
        Assert.Contains("TICK 0", controller.OverlayText().HelpLines[0]);
    }

    [Fact]
    public void NoValuesToTuneIsRejectedByParameterName()
    {
        var thrown = Assert.Throws<ArgumentException>(() => Make(parameters: Array.Empty<TuneParam>()));
        Assert.Equal("parameters", thrown.ParamName);
    }
}
