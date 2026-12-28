using System;
using System.IO;
using System.Linq;
using Game.Client.Maps;
using Game.Client.Rendering.Lighting;
using Game.Client.Cameras;
using Game.Client.Launch;
using Game.Core;
using Game.Core.Maps;
using Xunit;

namespace Game.Client.Tests.Maps;

public sealed class MapCheckTests
{
    const string FileName = "some-room.tmj";

    readonly StringWriter _log = new();

    static Level LevelWith(params string[] types) => new(FileName, new LoadedMap(TileMap.FromRows("..."),
        types.Select(type => new MapObject(type, new Vec3(0.5f, 0f, 0.5f), Facing.South)).ToArray()));

    /// <summary>No hero start and more torches than can be lit: two findings.</summary>
    static Level BadLevel() => LevelWith(Enumerable.Repeat(MapObjectTypes.Torch, MapLimits.MaxTorchesPerScreen + 1).ToArray());

    string[] LogLines => _log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    // Breaks if a finding is dropped, or the line no longer says which map it is about.
    [Fact]
    public void Every_finding_is_printed_with_the_map_name()
    {
        var level = BadLevel();
        new MapCheck(_log, strict: false).Check(level);
        Assert.Equal(level.Findings().Select(finding => $"{MapCheck.WarningTag} map={FileName} {finding}"), LogLines);
    }

    // Breaks if strict maps let a map with findings through, or report only the first.
    [Fact]
    public void Strict_rejects_a_map_listing_all_its_findings()
    {
        var level = BadLevel();
        var thrown = Assert.Throws<MapValidationException>(() => new MapCheck(_log, strict: true).Check(level));
        Assert.Equal(level.Findings(), thrown.Findings);
    }

    // Breaks if strict maps reject, or a warning appears for, a good map.
    [Fact]
    public void A_good_map_passes_strict_in_silence()
    {
        var level = LevelWith(MapObjectTypes.HeroStart);
        Assert.Same(level, new MapCheck(_log, strict: true).Check(level));
        Assert.Empty(LogLines);
    }

    // Breaks if the light shader gets more or fewer slots and the torch rule is not told.
    [Fact]
    public void The_torch_rule_counts_the_light_slots_the_shader_has() => Assert.Equal(LightBuffer.Capacity, MapLimits.LightSlots);

    // Breaks if the camera or the default internal height changes and the torch rule still measures the old screen.
    [Fact]
    public void The_torch_rule_measures_the_view_the_camera_draws() => Assert.Equal(
        (RenderOptions.DefaultInternalHeightPx, (float)MapLimits.PixelsPerUnit, Camera.Sin30),
        (MapLimits.ViewHeightPx, new Camera().Ppu, MapLimits.GroundForeshortening));
}
