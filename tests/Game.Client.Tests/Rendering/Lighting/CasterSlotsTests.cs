using System;
using System.Linq;
using Game.Client.Cameras;
using Game.Client.Rendering.Lighting;
using Game.Core.Entities;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Rendering.Lighting;

public class CasterSlotsTests
{
    const int MaxAnyMapUnit = 40;
    // How far the contact shadow in Lit.fx reaches in z, in radii: it ignores height, so z alone must keep it off the map.
    const float ContactShadowReachInRadii = 1.1f;

    readonly AnyInput _any;
    readonly CasterSlots _slots = new();

    public CasterSlotsTests(ITestOutputHelper output) => _any = new AnyInput(output);

    Caster AnyCaster()
    {
        var at = _any.AnyFloorPosition(MaxAnyMapUnit, 1);
        var radius = new System.Numerics.Vector3(_any.AnyCount(MaxAnyMapUnit), _any.AnyCount(MaxAnyMapUnit), _any.AnyCount(MaxAnyMapUnit));
        return new Caster(_any.AnyCount(MaxAnyMapUnit), EntityKind.Banshee, at.X, at.Y, at.Z, radius);
    }

    Caster[] AnyCasters(int count) => Enumerable.Range(0, count).Select(_ => AnyCaster()).ToArray();

    static bool HasNoZeroAxis(Vector3 radius) => radius.X > 0 && radius.Y > 0 && radius.Z > 0;

    // Breaks if an unused slot goes back to a zero radius: the shader divides by it, and Android draws walls near black.
    [Fact]
    public void Every_slot_has_a_radius_above_zero()
    {
        _slots.Fill(AnyCasters(_any.AnyCount(ShadowCasters.Max - 1)));

        Assert.All(_slots.Radii, radius => Assert.True(HasNoZeroAxis(radius), $"radius {radius}"));
    }

    // Breaks if a new painter's first frame can send zero radii before any fill.
    [Fact]
    public void A_new_buffer_is_safe_to_send()
    {
        Assert.Equal(0, _slots.Count);
        Assert.All(_slots.Radii, radius => Assert.True(HasNoZeroAxis(radius), $"radius {radius}"));
    }

    // Breaks if an unused slot sits on the map, where reading it would put a shadow on screen.
    [Fact]
    public void Unused_slots_are_below_the_floor_and_off_the_map()
    {
        int used = _any.AnyCount(ShadowCasters.Max - 1);

        _slots.Fill(AnyCasters(used));

        Assert.All(Enumerable.Range(used, ShadowCasters.Max - used), i =>
        {
            float top = _slots.Positions[i].Y + _slots.Radii[i].Y;
            float contactReach = _slots.Positions[i].Z + _slots.Radii[i].Z * ContactShadowReachInRadii;
            Assert.True(top < 0 && contactReach < 0, $"slot {i} reaches height {top}, floor z {contactReach}");
        });
    }

    // Breaks if a caster is sent in world units, out of order, or with another's radius.
    [Fact]
    public void Used_slots_hold_each_casters_scene_position_and_radius_in_order()
    {
        var casters = AnyCasters(_any.AnyCount(ShadowCasters.Max));

        _slots.Fill(casters);

        Assert.Equal(casters.Length, _slots.Count);
        for (int i = 0; i < casters.Length; i++)
        {
            var scene = Camera.ToScene(casters[i].X, casters[i].Y, casters[i].Z);
            Assert.Equal(new Vector3(scene.X, scene.Y, scene.Z), _slots.Positions[i]);
            Assert.Equal(new Vector3(casters[i].Radius.X, casters[i].Radius.Y, casters[i].Radius.Z), _slots.Radii[i]);
        }
    }

    // Breaks if a caster that has left the screen stays in its slot from the frame before.
    [Fact]
    public void A_refill_with_fewer_casters_empties_the_slots_left_over()
    {
        var untouched = new CasterSlots();
        _slots.Fill(AnyCasters(ShadowCasters.Max));

        _slots.Fill(Array.Empty<Caster>());

        Assert.Equal(0, _slots.Count);
        Assert.Equal(untouched.Positions, _slots.Positions);
        Assert.Equal(untouched.Radii, _slots.Radii);
    }

    // Breaks if casters beyond the shader's arrays are dropped silently or overrun them.
    [Fact]
    public void More_casters_than_the_shader_takes_is_rejected_by_name()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => _slots.Fill(AnyCasters(ShadowCasters.Max + 1)));

        Assert.Equal("casters", error.ParamName);
        Assert.Equal(ShadowCasters.Max + 1, error.ActualValue);
    }
}
