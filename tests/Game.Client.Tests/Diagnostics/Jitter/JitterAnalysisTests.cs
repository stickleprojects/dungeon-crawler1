using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Diagnostics.Jitter;
using Game.Client.Rendering.Overlay;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Diagnostics.Jitter;

public class JitterAnalysisTests : IDisposable
{
    const int Width = 40; // wide enough for the compare border on both sides plus the whole-pixel shifts
    const int Height = 60;
    const int MaxShiftPx = 4; // the search range of the scroll measurement
    const int WindowEdge = 8; // a small lit window for the edge tests
    const byte Opaque = 0xFF;
    const byte Dark = 10;
    const byte Bright = 200;

    readonly AnyInput _any;
    readonly Random _random;
    readonly StringWriter _writer = new();
    readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;

    public JitterAnalysisTests(ITestOutputHelper output)
    {
        _any = new AnyInput(output);
        _random = new Random(_any.AnyWorldSeed().GetHashCode());
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; // the rows are written in the current culture; the tests pin one
    }

    public void Dispose() => CultureInfo.CurrentCulture = _previousCulture;

    JitterAnalysis Make(int width = Width, int height = Height) => new(_writer, width, height);

    static uint Pack(byte red, byte green, byte blue) => (uint)(red | green << 8 | blue << 16 | Opaque << 24);

    uint[] RandomStrip(int width = Width) => Enumerable.Range(0, width * JitterAnalysis.StripRows).Select(_ => (uint)_random.NextInt64(uint.MaxValue)).ToArray();

    /// <summary>The strip as it looks after the picture moved by (dx, dy): the pixel at (x, y) is the previous pixel at (x - dx, y - dy).</summary>
    uint[] Shifted(uint[] previous, int dx, int dy, int width = Width)
    {
        var next = RandomStrip(width);
        for (int y = 0; y < JitterAnalysis.StripRows; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int sourceX = x - dx;
                int sourceY = y - dy;
                if (sourceX < 0 || sourceX >= width || sourceY < 0 || sourceY >= JitterAnalysis.StripRows) continue;
                next[y * width + x] = previous[sourceY * width + sourceX];
            }
        }
        return next;
    }

    int AnyNonZeroShift()
    {
        int magnitude = _any.AnyCount(MaxShiftPx);
        return _random.Next(2) == 0 ? magnitude : -magnitude;
    }

    [Fact]
    public void TheHeaderIsWrittenOnceWhenTheAnalysisIsMade()
    {
        var analysis = Make();
        analysis.WriteRow(Row(JitterAnalysis.FirstRowTick));
        analysis.WriteRow(Row(JitterAnalysis.FirstRowTick + 1));
        var lines = _writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(JitterAnalysis.Header, lines[0]);
        Assert.Single(lines, line => line == JitterAnalysis.Header);
        Assert.Equal(3, lines.Length);
    }

    [Fact]
    public void AllRowColumnsMatchTheHeaderColumns()
    {
        Make().WriteRow(Row(JitterAnalysis.FirstRowTick));
        var lines = _writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(lines[0].Split(',').Length, lines[1].Split(',').Length);
    }

    [Fact]
    public void ARowIsWrittenInHeaderOrderWithItsPrecision()
    {
        var row = new JitterRow(Frame: 7, Tick: JitterAnalysis.FirstRowTick, Alpha: 0.5f, OriginX: 12.4f, OriginY: 30.6f, HeroScreenX: 1.234f, HeroScreenY: 5.678f, ScrollDx: -1, ScrollDy: 2, TorchEdgesMoved: 9,
            OriginPhysicalX: 70, OriginPhysicalY: 180, HeroPhysicalX: 33, HeroPhysicalY: 44, LagX: 0.12345f, LagY: -0.5f);
        Make().WriteRow(row);
        string written = _writer.ToString().Split(Environment.NewLine)[1];
        Assert.Equal($"7,{JitterAnalysis.FirstRowTick},0.5,12,31,1.23,5.68,-1,2,9,70,180,33,44,0.123,-0.500", written);
    }

    [Fact]
    public void RowsAreWrittenOnlyForTicksInsideTheRecordedWindow()
    {
        var analysis = Make();
        analysis.WriteRow(Row(JitterAnalysis.FirstRowTick - 1));
        analysis.WriteRow(Row(JitterAnalysis.FirstRowTick));
        analysis.WriteRow(Row(JitterAnalysis.LastRowTick));
        analysis.WriteRow(Row(JitterAnalysis.LastRowTick + 1));
        var lines = _writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length); // header and two rows
    }

    [Fact]
    public void TheTraceIsPastItsLastRowOnlyAfterTheLastTick()
    {
        Assert.False(JitterAnalysis.IsPastLastRow(JitterAnalysis.LastRowTick));
        Assert.True(JitterAnalysis.IsPastLastRow(JitterAnalysis.LastRowTick + 1));
    }

    [Fact]
    public void FinishClosesTheWriter()
    {
        var spy = new DisposeSpy();
        new JitterAnalysis(spy, Width, Height).Finish();
        Assert.True(spy.Disposed);
    }

    sealed class DisposeSpy : StringWriter
    {
        public bool Disposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    JitterRow Row(int tick) => new(_any.AnyCount(100), tick, 0f, 0f, 0f, 0f, 0f, 0, 0, 0, 0, 0, 0, 0, 0f, 0f);

    [Fact]
    public void TheFirstFrameHasNoScrollToMeasure()
    {
        Assert.Equal((0, 0), Make().MeasureWallScroll(RandomStrip()));
    }

    [Fact]
    public void AnUnchangedStripMeasuresNoScroll()
    {
        var analysis = Make();
        var strip = RandomStrip();
        analysis.MeasureWallScroll(strip);
        Assert.Equal((0, 0), analysis.MeasureWallScroll((uint[])strip.Clone()));
    }

    [Fact]
    public void AStripShiftedByAKnownWholePixelShiftIsMeasuredAsThatShift()
    {
        var analysis = Make();
        var before = RandomStrip();
        analysis.MeasureWallScroll(before);
        int dx = AnyNonZeroShift();
        int dy = AnyNonZeroShift();
        Assert.Equal((dx, dy), analysis.MeasureWallScroll(Shifted(before, dx, dy)));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(-MaxShiftPx, 0)]
    [InlineData(0, MaxShiftPx)]
    [InlineData(0, -1)]
    public void TheSearchFindsShiftsOnEachAxisAloneUpToTheSearchRange(int dx, int dy)
    {
        var analysis = Make();
        var before = RandomStrip();
        analysis.MeasureWallScroll(before);
        Assert.Equal((dx, dy), analysis.MeasureWallScroll(Shifted(before, dx, dy)));
    }

    [Fact]
    public void EachMeasurementIsAgainstThePreviousFrameNotTheFirst()
    {
        var analysis = Make();
        var first = RandomStrip();
        analysis.MeasureWallScroll(first);
        var second = Shifted(first, 2, 1);
        analysis.MeasureWallScroll(second);
        Assert.Equal((-1, 3), analysis.MeasureWallScroll(Shifted(second, -1, 3)));
    }

    [Fact]
    public void AStripOfTheWrongSizeIsRejectedByName()
    {
        var thrown = Assert.Throws<ArgumentException>(() => Make().MeasureWallScroll(new uint[Width * JitterAnalysis.StripRows - 1]));
        Assert.Equal("strip", thrown.ParamName);
    }

    [Fact]
    public void TheTorchWindowIsCentredOnTheFlameWhenItFitsInTheTarget()
    {
        int flameX = Width / 2;
        int flameY = Height / 2;
        var window = Make(width: 2 * Width, height: 2 * Height).TorchWindow(2 * flameX, 2 * flameY);
        Assert.Equal(2 * flameX, window.X + window.W / 2);
        Assert.Equal(2 * flameY, window.Y + window.H / 2);
        Assert.True(window.W > 0 && window.H > 0);
    }

    [Fact]
    public void TheTorchWindowIsClippedToTheTargetAtItsTopLeftCorner()
    {
        var window = Make().TorchWindow(0, 0);
        Assert.Equal(0, window.X);
        Assert.Equal(0, window.Y);
        var centred = Make().TorchWindow(Width / 2, Height / 2);
        Assert.True(window.W < centred.W && window.H < centred.H);
    }

    [Fact]
    public void TheTorchWindowIsClippedToTheTargetAtItsBottomRightCorner()
    {
        var window = Make().TorchWindow(Width, Height);
        Assert.Equal(Width, window.Right);
        Assert.Equal(Height, window.Bottom);
    }

    [Fact]
    public void AFlameFarOutsideTheTargetGivesAnEmptyWindow()
    {
        Assert.Equal(PxRect.Empty, Make().TorchWindow(10 * Width, 10 * Height));
    }

    static readonly PxRect _window = new(0, 0, WindowEdge, WindowEdge);

    /// <summary>A window with a bright band whose left edge is at <paramref name="bandStart"/>.</summary>
    static uint[] Band(int bandStart)
    {
        var pixels = new uint[WindowEdge * WindowEdge];
        for (int y = 0; y < WindowEdge; y++)
        {
            for (int x = 0; x < WindowEdge; x++) pixels[y * WindowEdge + x] = x >= bandStart ? Pack(Bright, Bright, Bright) : Pack(Dark, Dark, Dark);
        }
        return pixels;
    }

    [Fact]
    public void TheFirstWindowHasNoPreviousEdgesToCompareWith()
    {
        Assert.Equal(0, Make().CountTorchEdgesMoved(Band(WindowEdge / 2), _window));
    }

    [Fact]
    public void AnUnchangedWindowMovesNoEdges()
    {
        var analysis = Make();
        analysis.CountTorchEdgesMoved(Band(WindowEdge / 2), _window);
        Assert.Equal(0, analysis.CountTorchEdgesMoved(Band(WindowEdge / 2), _window));
    }

    [Fact]
    public void ABandMovedByOnePixelMovesOneEdgePixelAwayAndOneInPerRow()
    {
        var analysis = Make();
        int bandStart = _any.AnyCount(WindowEdge - 3) + 1;
        analysis.CountTorchEdgesMoved(Band(bandStart), _window);
        int rowsExamined = WindowEdge - 1; // the last row has no row below it and is not examined
        Assert.Equal(2 * rowsExamined, analysis.CountTorchEdgesMoved(Band(bandStart + 1), _window));
    }

    [Fact]
    public void AWindowOfAnotherSizeIsNotComparedWithThePreviousOne()
    {
        var analysis = Make();
        analysis.CountTorchEdgesMoved(Band(WindowEdge / 2), _window);
        var smaller = new PxRect(0, 0, WindowEdge - 1, WindowEdge);
        Assert.Equal(0, analysis.CountTorchEdgesMoved(new uint[smaller.W * smaller.H], smaller));
    }

    [Fact]
    public void PixelsThatDoNotFillTheWindowAreRejectedByName()
    {
        var thrown = Assert.Throws<ArgumentException>(() => Make().CountTorchEdgesMoved(new uint[WindowEdge * WindowEdge - 1], _window));
        Assert.Equal("pixels", thrown.ParamName);
    }

    // Byte-order pins. Each pair has nearly the same luma when red is the low byte, green the next and blue the third (MonoGame's
    // Color.PackedValue layout), so no edge appears. If two channels were swapped, the pair would differ by far more than 8% and an edge
    // would appear. A4 checks the other side: that the painter's Color.PackedValue really has this layout.
    const byte RedOfEqualLuma = 30; // 0.3 * 30 + 1 = 10.0
    const byte GreenOfEqualLuma = 15; // 0.59 * 15 + 1 = 9.85
    const byte BlueOfEqualLuma = 82; // 0.11 * 82 + 1 = 10.02

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    public void PixelsOfEqualLumaAreNotAnEdgeWhichProvesWhereEachChannelIsRead(int firstChannel, int secondChannel)
    {
        var analysis = Make();
        var flat = new uint[] { Pack(Dark, Dark, Dark), Pack(Dark, Dark, Dark), Pack(Dark, Dark, Dark), Pack(Dark, Dark, Dark) };
        var window = new PxRect(0, 0, 2, 2);
        analysis.CountTorchEdgesMoved(flat, window);
        uint first = OnlyChannel(firstChannel);
        uint second = OnlyChannel(secondChannel);
        // The examined pixel (0, 0) is compared with the one right of it (1, 0) and the one below it (0, 1).
        var pair = new uint[] { first, second, second, first };
        Assert.Equal(0, analysis.CountTorchEdgesMoved(pair, window));
    }

    static uint OnlyChannel(int channel) => channel switch
    {
        0 => Pack(RedOfEqualLuma, 0, 0),
        1 => Pack(0, GreenOfEqualLuma, 0),
        _ => Pack(0, 0, BlueOfEqualLuma),
    };

    [Fact]
    public void PixelsThatDifferInLumaAreAnEdgeSoTheBytePinsCanFail()
    {
        var analysis = Make();
        var window = new PxRect(0, 0, 2, 2);
        analysis.CountTorchEdgesMoved(new uint[4], window);
        var dark = Pack(0, 0, 0);
        var lit = Pack(Bright, Bright, Bright);
        Assert.Equal(1, analysis.CountTorchEdgesMoved(new[] { dark, lit, dark, dark }, window));
    }
}
