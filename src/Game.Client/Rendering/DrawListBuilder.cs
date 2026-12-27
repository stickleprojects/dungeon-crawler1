using System;
using System.Collections.Generic;
using Game.Core;
using Game.Client.Cameras;
using Game.Client.Maps;
using Game.Core.Entities;

namespace Game.Client.Rendering;

/// <summary>
/// Builds one frame's floor list and its sorted standing list (walls, torches, chests, characters), including the wall fade over the hero.
/// It reads the world through the session and the projection through the camera; the sprites come from an <see cref="ISpriteSource{TSheet}"/>.
/// </summary>
public sealed class DrawListBuilder<TSheet>
{
    // Floor variant hash: scatters the floor tile variants over the map. Changing a factor reshuffles every floor.
    const int FloorHashXFactor = 7;
    const int FloorHashZFactor = 13;

    // Draw order: items sort by x + z (tiles further from the viewer first) plus an offset that puts one kind in front of
    // another on the same tile. Changing an offset makes walls, torches or characters draw in the wrong order.
    const float WallSortOffset = 1f;
    const float TorchSortOffset = 0.6f;
    const float StandingSortOffset = 0.3f; // chests, characters and the hero's own key (walls fade only in front of the hero)
    const float PickupSortOffset = 0.2f;   // under whoever stands on the same spot

    /// <summary>The scene has 8 directions (Anim.DirIndex); the torch direction offset wraps with this mask.</summary>
    public const int DirectionMask = 7;

    // Wall fade: the box around the hero that fades the walls overlapping him, in internal px beyond the body box.
    const int FadeBoxTopPaddingPx = 2;
    const int FadeBoxWidthPaddingPx = 1;
    const int FadeBoxHeightPaddingPx = FadeBoxTopPaddingPx + 1; // top padding plus 1 below the feet
    const float FadeRadiusBodyUnits = 0.85f; // a little under the half height, so the fade hugs the body
    const int FadeRadiusPaddingPx = 3;

    readonly ISpriteSource<TSheet> _sprites;
    readonly Func<float, float, int> _directionIndex;
    readonly Camera _camera;
    readonly WorldSession _session;
    readonly IReadOnlyList<Torch> _torches;
    readonly int _torchDirectionOffset;
    readonly List<DrawItem<TSheet>> _floorItems = new();
    readonly List<DrawItem<TSheet>> _standingItems = new();
    readonly LevelLooks _looks;
    readonly LevelTerrain _terrain;

    /// <param name="directionIndex">The direction (0 to 7) of a map direction given as x and z; the game passes <c>Anim.DirIndex</c>, which lives in a MonoGame file.</param>
    /// <param name="torches">The torches to draw (none in a stress run).</param>
    /// <param name="torchDirectionOffset">Trial aid: turns every torch sprite by this many directions.</param>
    /// <param name="terrain">The looks of the terrain tiles; null when there are none.</param>
    public DrawListBuilder(ISpriteSource<TSheet> sprites, Func<float, float, int> directionIndex, Camera camera, WorldSession session, IReadOnlyList<Torch> torches, int torchDirectionOffset, LevelLooks looks, LevelTerrain? terrain = null)
    {
        _terrain = terrain ?? LevelTerrain.None;
        _looks = looks;
        _sprites = sprites;
        _directionIndex = directionIndex;
        _camera = camera;
        _session = session;
        _torches = torches;
        _torchDirectionOffset = torchDirectionOffset;
    }

    /// <summary>The floor tiles in map order.</summary>
    public IReadOnlyList<DrawItem<TSheet>> FloorItems => _floorItems;

    /// <summary>Walls, torches, chests, items and characters in draw order (back to front).</summary>
    public IReadOnlyList<DrawItem<TSheet>> StandingItems => _standingItems;

    /// <param name="fractionalTick">The tick plus the interpolation alpha; the characters' frames use it.</param>
    /// <param name="alpha">The interpolation alpha, for where entities are drawn.</param>
    public void Build(float fractionalTick, float alpha)
    {
        _floorItems.Clear();
        _standingItems.Clear();
        AddTileItems();
        AddTorchItems();
        AddEntityItems(fractionalTick, alpha);
        AddPickupItems();
        _standingItems.Sort(CompareDrawOrder);
        FadeWallsOverHero(alpha);
    }

    /// <summary>Takes a character out of the built frame, so that a frame with and without it can be compared. Its shadow stays.</summary>
    public void Omit(int entityId) => _standingItems.RemoveAll(item => item.IsCharacter && item.EntityId == entityId);

    /// <summary>Takes every wall out of the built frame, so that a character behind one can still be looked for.</summary>
    public void OmitWalls() => _standingItems.RemoveAll(item => item.IsWall);

    /// <summary>Sequence is the item's index in the standing list when it is made, so equal sort keys keep their creation order.</summary>
    DrawItem<TSheet> MakeItem(SpriteFrame<TSheet> frame, Vec3 ground, float key, bool isWall)
    {
        var screen = _camera.ProjI(ground.X, ground.Y, ground.Z);
        return new DrawItem<TSheet>(frame, (screen.X - frame.AnchorX, screen.Y - frame.AnchorY), key, isWall, _standingItems.Count);
    }

    bool IsVisible(PxRect rect) => rect.Intersects(_camera.TargetRect);

    static int CompareDrawOrder(DrawItem<TSheet> a, DrawItem<TSheet> b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Sequence.CompareTo(b.Sequence);

    void AddTileItems()
    {
        var map = _session.World.Map;
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                float wallHeight = map.HeightAt(x, z);
                var tileCentre = new Vec3(x + SceneMetrics.TileCentreUnits, 0, z + SceneMetrics.TileCentreUnits);
                if (wallHeight <= 0) AddFloorItem(x, z, tileCentre);
                else AddWallItem(x, z, wallHeight, tileCentre);
            }
        }
    }

    void AddFloorItem(int x, int z, Vec3 tileCentre)
    {
        int variant = (x * FloorHashXFactor + z * FloorHashZFactor + (x * z)) % _sprites.FloorVariants;
        var look = _terrain.LookAt(x, z);
        var frame = look == null ? _sprites.Floor(variant) : _sprites.Terrain(look.Style, variant);
        var item = MakeItem(frame, tileCentre, 0, false) with { SelfLit = look?.SelfLit ?? false };
        if (IsVisible(item.Rect)) _floorItems.Add(item);
    }

    void AddWallItem(int x, int z, float wallHeight, Vec3 tileCentre)
    {
        var item = MakeItem(_sprites.Wall(wallHeight), tileCentre, x + z + WallSortOffset, true);
        if (IsVisible(item.Rect)) _standingItems.Add(item);
    }

    void AddTorchItems()
    {
        foreach (var torch in _torches)
        {
            var (groundX, groundZ) = torch.MountPoint;
            int direction = (_directionIndex(torch.FaceDirX, torch.FaceDirZ) + _torchDirectionOffset) & DirectionMask;
            var item = MakeItem(_sprites.TorchFacing(direction), new Vec3(groundX, 0, groundZ), groundX + groundZ + TorchSortOffset, false);
            if (IsVisible(item.Rect)) _standingItems.Add(item);
        }
    }

    void AddEntityItems(float fractionalTick, float alpha)
    {
        foreach (var entity in _session.World.Entities)
        {
            if (entity.LooksLikeChest) AddChestItem(entity, fractionalTick);
            else if (IsCorpse(entity)) AddCorpseItem(entity, fractionalTick, alpha);
            else AddCharacterItem(entity, fractionalTick, alpha);
        }
    }

    /// <summary>An item shows its own colour: it must be found again in an unlit corner.</summary>
    void AddPickupItems()
    {
        foreach (var pickup in _session.World.Pickups)
        {
            var item = MakeItem(_sprites.Pickup(pickup.Kind), pickup.Pos, pickup.Pos.X + pickup.Pos.Z + PickupSortOffset, false) with { SelfLit = true };
            if (IsVisible(item.Rect)) _standingItems.Add(item);
        }
    }

    /// <summary>A dead enemy. The dead hero is not one: he stays where he fell.</summary>
    static bool IsCorpse(Entity entity) => entity.IsEnemy && !entity.IsAlive;

    /// <summary>A corpse fades and then leaves the list. Nothing hurts the dead, so its last hit is the tick it died.</summary>
    void AddCorpseItem(Entity corpse, float fractionalTick, float alpha)
    {
        float gone = CorpseFade.GoneShare(fractionalTick - corpse.LastHitTick, _session.World.Balance.Corpse);
        if (gone >= CorpseFade.Gone) return;
        AddCharacterItem(corpse, fractionalTick, alpha, gone);
    }

    void AddChestItem(Entity chest, float fractionalTick)
    {
        var lid = chest.IsOpened ? ChestLid.Open
            : chest.IsDisguised && ChestTell.IsLifted(chest.Id, fractionalTick) ? ChestLid.Lifted
            : ChestLid.Shut;
        _standingItems.Add(MakeItem(_sprites.Chest(lid), chest.Pos, chest.Pos.X + chest.Pos.Z + StandingSortOffset, false));
    }

    void AddCharacterItem(Entity character, float fractionalTick, float alpha, float dissolved = CorpseFade.Whole)
    {
        var frame = _sprites.Character(character, fractionalTick);
        var renderPos = _session.RenderPos(character, alpha);
        // Feet at the entity's height (some enemies float).
        var item = MakeItem(frame, renderPos, renderPos.X + renderPos.Z + StandingSortOffset, false);
        _standingItems.Add(item with { IsCharacter = true, SelfLit = CharacterLooks.Of(character.Kind).SelfLit, LookSlot = _looks.SlotOf(character.Kind), Lift = character.Pos.Y, EntityId = character.Id, Ground = renderPos, Dissolved = dissolved });
    }

    /// <summary>Walls in front of the hero that overlap him fade out around him.</summary>
    void FadeWallsOverHero(float alpha)
    {
        float ppu = _camera.Ppu;
        var heroPos = _session.RenderPos(_session.World.Hero, alpha);
        var heroFeet = _camera.ProjI(heroPos.X, 0, heroPos.Z);
        var heroLook = CharacterLooks.Of(_session.World.Hero.Kind);
        int bodyHeightPx = (int)heroLook.BodyHeightPx(ppu);
        var heroRect = new PxRect(heroFeet.X - (int)(heroLook.BodyHalfWidthUnits * ppu), heroFeet.Y - bodyHeightPx - FadeBoxTopPaddingPx, (int)(heroLook.BodyWidthUnits * ppu) + FadeBoxWidthPaddingPx, bodyHeightPx + FadeBoxHeightPaddingPx);
        float heroKey = heroPos.X + heroPos.Z + StandingSortOffset;
        for (int i = 0; i < _standingItems.Count; i++)
        {
            var item = _standingItems[i];
            if (!item.IsWall || item.Key <= heroKey || !item.Rect.Intersects(heroRect)) continue;
            _standingItems[i] = item with
            {
                IsFaded = true,
                FadeCentre = (heroFeet.X, heroFeet.Y - heroLook.BodyHalfHeightUnits * ppu * Camera.Cos30),
                FadeRadius = FadeRadiusBodyUnits * ppu * Camera.Cos30 + FadeRadiusPaddingPx,
            };
        }
    }
}
