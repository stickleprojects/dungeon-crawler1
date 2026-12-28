using System;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Overlay;
using Game.Client.Rendering.Scene;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering.Sprites;

/// <summary>
/// The game's sprite sheets as an <see cref="ISpriteSource{TSheet}"/>: it picks the sheet and works out the source rectangle for the draw list.
/// MonoGame-dependent (a <see cref="Sheet"/> holds textures), so only the choice of the chest's sheet is unit-tested; the screenshots cover the rest.
/// </summary>
sealed class SheetSprites : ISpriteSource<Sheet>
{
    readonly Sheets _sheets;
    readonly Anim _anim;

    public SheetSprites(Sheets sheets, Anim anim)
    {
        _sheets = sheets;
        _anim = anim;
    }

    public int FloorVariants => _sheets.FloorVariants;

    public SpriteFrame<Sheet> Floor(int variant) => FloorFrame(_sheets.Floor, variant);

    public SpriteFrame<Sheet> Terrain(TerrainStyle style, int variant) => FloorFrame(_sheets.Terrain(style), variant);

    static SpriteFrame<Sheet> FloorFrame(Sheet floor, int variant) => FrameOf(floor, new Rectangle(variant * floor.FrameW, 0, floor.FrameW, floor.FrameH));

    public SpriteFrame<Sheet> Wall(float heightUnits)
    {
        var sheet = _sheets.WallFor(heightUnits);
        return FrameOf(sheet, new Rectangle(0, 0, sheet.FrameW, sheet.FrameH));
    }

    public SpriteFrame<Sheet> TorchFacing(int direction)
    {
        var sheet = _sheets.Torch;
        return FrameOf(sheet, new Rectangle(0, direction * sheet.FrameH, sheet.FrameW, sheet.FrameH));
    }

    public SpriteFrame<Sheet> Chest(ChestLid lid)
    {
        var sheet = lid switch
        {
            ChestLid.Open => _sheets.ChestOpen,
            ChestLid.Lifted => _sheets.ChestLifted,
            ChestLid.Shut => _sheets.ChestClosed,
            _ => throw new ArgumentOutOfRangeException(nameof(lid), lid, "no picture for this chest lid"),
        };
        return FrameOf(sheet, new Rectangle(0, 0, sheet.FrameW, sheet.FrameH));
    }

    public SpriteFrame<Sheet> Pickup(PickupKind kind)
    {
        var sheet = _sheets.Pickup(kind);
        return FrameOf(sheet, new Rectangle(0, 0, sheet.FrameW, sheet.FrameH));
    }

    public SpriteFrame<Sheet> Character(Entity entity, float fractionalTick)
    {
        var (sheet, sourceRect) = _anim.Frame(entity, fractionalTick);
        return FrameOf(sheet, sourceRect);
    }

    static SpriteFrame<Sheet> FrameOf(Sheet sheet, Rectangle source) =>
        new(sheet, new PxRect(source.X, source.Y, source.Width, source.Height), sheet.AnchorX, sheet.AnchorY, sheet.Scale);
}
