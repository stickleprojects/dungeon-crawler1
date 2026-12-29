using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Items;
using Game.Client.Rendering.Looks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering.Sprites;

/// <summary>Makes the sheets the game draws itself instead of loading: a self-lit character, the floor in a terrain style, and the items lying on the floor.</summary>
public sealed class GeneratedSheets : IDisposable
{
    readonly Sheet _floor;
    readonly Dictionary<TerrainStyle, Sheet> _terrain = new();
    readonly Dictionary<PickupKind, Sheet> _pickups = new();
    readonly List<Texture2D> _drawnTextures = new();

    /// <param name="floor">The exported floor sheet: terrain takes its shape, normals and heights, and every texture is made on its graphics device.</param>
    public GeneratedSheets(Sheet floor) => _floor = floor;

    /// <summary>The animations of a character the game draws itself, one row for each direction, all alike; throws, naming the look, for one with no such pictures.</summary>
    public CharacterSheets Character(CharacterLook look) => look.Art switch
    {
        CharacterArt.EmberWisp => EmberWisp(),
        _ => throw new ArgumentException($"no pictures are drawn for '{look.Id}'", nameof(look)),
    };

    /// <summary>The floor sheet as a terrain style shows it: its own colours, the floor's shape, normals and heights. Made when first asked for.</summary>
    public Sheet Terrain(TerrainStyle style)
    {
        if (!_terrain.TryGetValue(style, out var sheet)) _terrain[style] = sheet = MakeTerrain(style);
        return sheet;
    }

    /// <summary>The picture of an item on the floor. Made when first asked for.</summary>
    public Sheet Pickup(PickupKind kind)
    {
        if (!_pickups.TryGetValue(kind, out var sheet)) _pickups[kind] = sheet = MakePickup(kind);
        return sheet;
    }

    CharacterSheets EmberWisp()
    {
        var sheets = new Dictionary<string, Sheet>
        {
            [Anim.FloatAnimation] = WispSheet(EmberWispTexels.FloatFrames, EmberWispTexels.Float),
            [Anim.AttackAnimation] = WispSheet(EmberWispTexels.SwellFrames, EmberWispTexels.Swell),
            [Anim.HitAnimation] = WispSheet(EmberWispTexels.HitFrames, EmberWispTexels.Hit),
            [Anim.DieAnimation] = WispSheet(EmberWispTexels.BurstFrames, EmberWispTexels.Burst),
        };
        return new CharacterSheets(sheets, sheets.Keys.ToDictionary(name => name, name => name == Anim.FloatAnimation));
    }

    Sheet WispSheet(int frames, Func<int, Color[]> frameOf)
    {
        const int w = EmberWispTexels.Width, h = EmberWispTexels.Height;
        var texels = new Color[w * frames * h * Anim.DirectionCount];
        for (int frame = 0; frame < frames; frame++)
        {
            var picture = frameOf(frame);
            for (int row = 0; row < h * Anim.DirectionCount; row++)
                Array.Copy(picture, row % h * w, texels, row * w * frames + frame * w, w);
        }
        return new Sheet
        {
            Colour = DrawnTexture(w * frames, texels),
            Normal = DrawnTexture(w * frames, EmberWispTexels.Normals(texels)),
            Height = DrawnTexture(w * frames, HeightsByFrame(texels, w * frames)),
            FrameW = w,
            FrameH = h,
            AnchorX = EmberWispTexels.AnchorX,
            AnchorY = EmberWispTexels.AnchorY,
            Scale = EmberWispTexels.HeightUnits,
            Frames = frames,
        };
    }

    /// <summary>The heights of a whole sheet, frame by frame, so each row is measured from its own frame's ground line.</summary>
    static Color[] HeightsByFrame(Color[] sheet, int sheetWidth)
    {
        const int w = EmberWispTexels.Width, h = EmberWispTexels.Height;
        var heights = new Color[sheet.Length];
        var frame = new Color[w * h];
        for (int top = 0; top < sheet.Length / sheetWidth; top += h)
        {
            for (int left = 0; left < sheetWidth; left += w)
            {
                for (int y = 0; y < h; y++) Array.Copy(sheet, (top + y) * sheetWidth + left, frame, y * w, w);
                var measured = EmberWispTexels.Heights(frame);
                for (int y = 0; y < h; y++) Array.Copy(measured, y * w, heights, (top + y) * sheetWidth + left, w);
            }
        }
        return heights;
    }

    Sheet MakePickup(PickupKind kind) => kind switch
    {
        PickupKind.HealingPotion => new Sheet
        {
            Colour = DrawnTexture(PotionTexels.Width, PotionTexels.Colour()),
            Normal = DrawnTexture(PotionTexels.Width, PotionTexels.Normal()),
            Height = DrawnTexture(PotionTexels.Width, PotionTexels.Heights()),
            FrameW = PotionTexels.Width,
            FrameH = PotionTexels.Height,
            AnchorX = PotionTexels.AnchorX,
            AnchorY = PotionTexels.AnchorY,
            Scale = PotionTexels.HeightUnits,
            Frames = Sheets.SingleFrame,
        },
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "no picture for this item"),
    };

    Sheet MakeTerrain(TerrainStyle style)
    {
        var floor = new Color[_floor.Colour.Width * _floor.Colour.Height];
        _floor.Colour.GetData(floor);
        var texels = style switch
        {
            TerrainStyle.Lava => LavaTexels.Of(floor, _floor.Colour.Width),
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, "no picture for this terrain style"),
        };
        return new Sheet
        {
            Colour = DrawnTexture(_floor.Colour.Width, texels),
            Normal = _floor.Normal,
            Height = _floor.Height,
            FrameW = _floor.FrameW,
            FrameH = _floor.FrameH,
            AnchorX = _floor.AnchorX,
            AnchorY = _floor.AnchorY,
            Scale = _floor.Scale,
            Frames = _floor.Frames,
        };
    }

    /// <summary>Releases every texture drawn here. The floor's own, which terrain shares, stay with whoever loaded them.</summary>
    public void Dispose()
    {
        foreach (var texture in _drawnTextures) texture.Dispose();
    }

    Texture2D DrawnTexture(int width, Color[] texels)
    {
        var texture = new Texture2D(_floor.Colour.GraphicsDevice, width, texels.Length / width);
        texture.SetData(texels);
        _drawnTextures.Add(texture);
        return texture;
    }
}
