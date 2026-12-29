using System;
using System.Linq;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Sprites;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

/// <summary>The sheets the game draws itself, made from the real floor sheet on the private Xvfb.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class GeneratedSheetsTests
{
    public GeneratedSheetsTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display);

    static void WithGenerated(Action<GeneratedSheets, Sheet> test) => SheetsLoader.With(sheets => test(new GeneratedSheets(sheets.Floor), sheets.Floor));

    static Color[] Texels(Texture2D texture)
    {
        var texels = new Color[texture.Width * texture.Height];
        texture.GetData(texels);
        return texels;
    }

    // Breaks if the wisp loses an animation, loops one that must end, or lays its sheet out other than one row for each direction.
    [Fact]
    public void AWispHasItsFourAnimationsAndOnlyTheFloatLoops()
    {
        WithGenerated((generated, _) =>
        {
            var wisp = generated.Character(CharacterLooks.Of(EntityKind.EmberWisp));

            Assert.Equal(new[] { Anim.AttackAnimation, Anim.DieAnimation, Anim.FloatAnimation, Anim.HitAnimation }.Order(), wisp.Animations.Keys.Order());
            Assert.Equal(new[] { Anim.FloatAnimation }, wisp.Loops.Where(entry => entry.Value).Select(entry => entry.Key));
            Assert.All(wisp.Animations.Values, sheet => Assert.Equal((sheet.FrameW * sheet.Frames, sheet.FrameH * Anim.DirectionCount), (sheet.Colour.Width, sheet.Colour.Height)));
        });
    }

    // Breaks if a look the exporter draws is given made-up pictures instead of being rejected, or the error no longer says which look.
    [Fact]
    public void ALookWithNoDrawnPicturesIsRejectedByName()
    {
        var look = CharacterLooks.Of(EntityKind.Banshee);

        WithGenerated((generated, _) => Assert.Contains(look.Id, Assert.Throws<ArgumentException>(() => generated.Character(look)).Message));
    }

    // Breaks if terrain is recoloured wrongly, or stops sharing the floor's shape, so that it is lit unlike the floor round it.
    [Fact]
    public void LavaIsTheFloorRecolouredWithItsNormalsAndHeights()
    {
        WithGenerated((generated, floor) =>
        {
            var lava = generated.Terrain(TerrainStyle.Lava);

            Assert.Equal(LavaTexels.Of(Texels(floor.Colour), floor.Colour.Width), Texels(lava.Colour));
            Assert.Same(floor.Normal, lava.Normal);
            Assert.Same(floor.Height, lava.Height);
        });
    }

    // Breaks if terrain or a pickup is made again on every draw, which would take texture memory every frame.
    [Fact]
    public void TerrainAndPickupsAreMadeOnce()
    {
        WithGenerated((generated, _) =>
        {
            Assert.Same(generated.Terrain(TerrainStyle.Lava), generated.Terrain(TerrainStyle.Lava));
            Assert.Same(generated.Pickup(PickupKind.HealingPotion), generated.Pickup(PickupKind.HealingPotion));
        });
    }

    // Breaks if a level's drawn textures outlive it, or if the floor's own, which the content manager holds, are released with them.
    [Fact]
    public void DisposingReleasesWhatItDrewAndNothingElse()
    {
        WithGenerated((generated, floor) =>
        {
            var lava = generated.Terrain(TerrainStyle.Lava);
            var potion = generated.Pickup(PickupKind.HealingPotion);
            var wisp = generated.Character(CharacterLooks.Of(EntityKind.EmberWisp));

            generated.Dispose();

            var drawn = new[] { lava.Colour, potion.Colour, potion.Normal, potion.Height }
                .Concat(wisp.Animations.Values.SelectMany(sheet => new[] { sheet.Colour, sheet.Normal, sheet.Height }));
            Assert.All(drawn, texture => Assert.True(texture.IsDisposed));
            Assert.DoesNotContain(new[] { floor.Colour, floor.Normal, floor.Height }, texture => texture.IsDisposed);
        });
    }

    // Breaks if a terrain style added later is drawn as something else.
    [Fact]
    public void AnUnknownTerrainStyleIsRejected()
    {
        const TerrainStyle unknown = (TerrainStyle)99;

        WithGenerated((generated, _) => Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => generated.Terrain(unknown)).ActualValue));
    }

    // Breaks if an item kind added later is drawn as a potion.
    [Fact]
    public void AnUnknownPickupKindIsRejected()
    {
        const PickupKind unknown = (PickupKind)99;

        WithGenerated((generated, _) => Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => generated.Pickup(unknown)).ActualValue));
    }
}
