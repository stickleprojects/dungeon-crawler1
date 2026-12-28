using Game.Core;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Overlay;
using Game.Client.Rendering.Sprites;

namespace Game.Client.Rendering.Scene;

/// <summary>
/// One sprite frame as the draw list needs it: the sheet it comes from (opaque to the list), the source rectangle in that sheet, the anchor
/// (the pixel of the frame that stands on the ground point) and the height scale of the sheet. A plain value, so the list is tested without
/// MonoGame textures.
/// </summary>
public readonly record struct SpriteFrame<TSheet>(TSheet Sheet, PxRect Source, int AnchorX, int AnchorY, float Scale);

/// <summary>How a chest's lid is drawn. <see cref="Lifted"/> is a disguised enemy giving itself away; a real chest never does it.</summary>
public enum ChestLid { Shut, Lifted, Open }

/// <summary>Where the draw list gets its sprites; the game wraps its sheets, a test passes a fake.</summary>
public interface ISpriteSource<TSheet>
{
    /// <summary>How many floor tile variants the floor sheet has.</summary>
    int FloorVariants { get; }

    SpriteFrame<TSheet> Floor(int variant);

    /// <summary>A floor tile of a terrain style, with the floor's variants.</summary>
    SpriteFrame<TSheet> Terrain(TerrainStyle style, int variant);

    /// <summary>The wall sprite for a wall of this height in world units.</summary>
    SpriteFrame<TSheet> Wall(float heightUnits);

    /// <summary>The torch sprite facing one of the eight directions.</summary>
    SpriteFrame<TSheet> TorchFacing(int direction);

    SpriteFrame<TSheet> Chest(ChestLid lid);

    /// <summary>An item lying on the floor.</summary>
    SpriteFrame<TSheet> Pickup(PickupKind kind);

    /// <summary>The frame a character shows at this tick.</summary>
    SpriteFrame<TSheet> Character(Entity entity, float fractionalTick);
}

/// <summary>
/// One sprite in the draw list. <c>SelfLit</c> marks one that shows its own colour (<see cref="TerrainLook.SelfLit"/>). <c>Dissolved</c> is the share of its pixels left out (a fading corpse). <c>IsFaded</c> is a wall with a hole faded round the hero, <c>IsSeeThrough</c> one faded all over (<see cref="SeeThroughWalls"/>), and <c>IsUnderWall</c> the floor drawn under it. Immutable: the fade fields are set by copying with <c>with</c>. Positions are plain ints and floats (the sprite passes
/// makes its own rectangle, point and vector from them).
/// </summary>
public readonly record struct DrawItem<TSheet>(
    SpriteFrame<TSheet> Frame,
    (int X, int Y) TopLeft,
    float Key,
    bool IsWall,
    int Sequence,
    float Lift = 0f,
    bool IsFaded = false,
    bool IsCharacter = false,
    int LookSlot = 0,
    (float X, float Y) FadeCentre = default,
    float FadeRadius = 0f,
    int EntityId = 0,
    Vec3 Ground = default,
    float Dissolved = 0f,
    bool SelfLit = false,
    bool IsSeeThrough = false,
    bool IsUnderWall = false)
{
    /// <summary>Where the sprite lands in the target, in px.</summary>
    public PxRect Rect => new(TopLeft.X, TopLeft.Y, Frame.Source.W, Frame.Source.H);
}
