using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Game.Core.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering;

/// <summary>One sprite sheet: the same layout in three passes (colour, normal, height).</summary>
public sealed class Sheet
{
    public required Texture2D Colour { get; init; }
    public required Texture2D Normal { get; init; }
    public required Texture2D Height { get; init; }
    public required int FrameW { get; init; }
    public required int FrameH { get; init; }
    public required int AnchorX { get; init; }
    public required int AnchorY { get; init; }
    /// <summary>The sheet's height scale (world units per stored value); the height pass tints by Scale / 4.</summary>
    public required float Scale { get; init; }
    public required int Frames { get; init; }

    /// <summary>Which frame of its direction a source rectangle shows: the inverse of <see cref="Frame"/>.</summary>
    public int FrameAt(int x, int y)
    {
        int columns = Math.Min(Frames, Sheets.Cols);
        int rowsPerDirection = (Frames + columns - 1) / columns;
        return y / FrameH % rowsPerDirection * columns + x / FrameW;
    }

    /// <summary>The source rectangle of one frame: the frames of a direction fill rows of <see cref="Sheets.Cols"/>, one row block per direction.</summary>
    public Rectangle Frame(int direction, int frame)
    {
        int columns = Math.Min(Frames, Sheets.Cols);
        int rowsPerDirection = (Frames + columns - 1) / columns;
        int column = frame % columns;
        int row = direction * rowsPerDirection + frame / columns;
        return new Rectangle(column * FrameW, row * FrameH, FrameW, FrameH);
    }
}

/// <summary>One character's sheets by animation name, and whether each animation loops.</summary>
public sealed record CharacterSheets(IReadOnlyDictionary<string, Sheet> Animations, IReadOnlyDictionary<string, bool> Loops);

/// <summary>Loads the sprite sheets: the scenery, and the characters of one level. Sizes, anchors, frame counts, loops and the pixels-per-unit all come from the exporter's JSON files (copied to the content folder).</summary>
public sealed class Sheets
{
    /// <summary>Frames per row in a sheet. Must match the exporter (tools/sprites); a different value shifts every frame.</summary>
    public const int Cols = 12;

    // Names of the exporter's files and content items (tools/sprites); a name that is missing fails at load.
    const string SpriteJsonFolder = "Content/sprites/";
    const string SpriteContentFolder = "sprites/";
    const string JsonExtension = ".json";
    const string ColourSuffix = "_colour";
    const string NormalSuffix = "_normal";
    const string HeightSuffix = "_height";
    const string ChestName = "chest";
    const string ChestClosedName = "chest_closed";
    const string ChestOpenName = "chest_open";
    const string ChestLiftedName = "chest_tell";
    const string TorchName = "torch";
    const string TorchLitName = "torch_lit";
    const string FloorName = "floor";
    const string FloorBlockName = "floor_block";
    const string WallNameFormat = "wall_{0:D3}";
    const string BlockSuffix = "_block";

    // Keys of the JSON files.
    const string AnimationsKey = "animations";
    const string FramesKey = "frames";
    const string LoopKey = "loop";
    const string FpsKey = "fps";
    const string FrameSizeKey = "frame_size";
    const string AnchorKey = "anchor";
    const string PpuKey = "ppu";
    const string HeightScaleKey = "height_scale";
    const string FloorVariantsKey = "variants";

    /// <summary>The wall sprites, as wall height in units times 100 (0.5, 1, 2 and 3 units): the exporter's file names use this number.</summary>
    static readonly int[] _wallHeightsCentiunits = { 50, 100, 200, 300 };
    const float CentiunitsPerUnit = 100f;
    /// <summary>Starting value of the nearest-wall search; the first wall always replaces it.</summary>
    const int TallestWallCentiunits = 300;
    const int SingleFrame = 1;
    /// <summary>Used until an animation file gives its own fps.</summary>
    const float DefaultFps = 12f;
    const string AnimationNameSeparator = "_";

    readonly Dictionary<string, CharacterSheets> _characters = new();
    readonly Dictionary<int, Sheet> _walls = new();
    readonly Dictionary<TerrainStyle, Sheet> _terrain = new();
    readonly Dictionary<PickupKind, Sheet> _pickups = new();

    /// <summary>The animations of one character look.</summary>
    public CharacterSheets Character(CharacterLook look) => _characters.TryGetValue(look.Id, out var sheets) ? sheets
        : throw new ArgumentException($"the sprite sheets of '{look.Id}' were not loaded for this level", nameof(look));
    /// <summary>Frames per second of the animations (the exporter writes the same value into every animation).</summary>
    public float Fps { get; private set; } = DefaultFps;
    /// <summary>Pixels per world unit, from the sprite JSON (the exporter writes the same value into every file).</summary>
    public float Ppu { get; private set; }
    public Sheet ChestClosed { get; }
    public Sheet ChestOpen { get; }
    public Sheet ChestLifted { get; }
    public Sheet Torch { get; }
    public Sheet Floor { get; }
    public int FloorVariants { get; }

    public Sheets(ContentManager content, LevelLooks looks)
    {
        foreach (var (look, _) in looks.All) _characters[look.Id] = LoadCharacter(content, look.Id);
        var chest = Json(ChestName);
        ChestClosed = Load(content, ChestClosedName, chest, SingleFrame);
        ChestOpen = Load(content, ChestOpenName, chest, SingleFrame);
        ChestLifted = Load(content, ChestLiftedName, chest, SingleFrame);
        Torch = Load(content, TorchLitName, Json(TorchName), SingleFrame);
        var floor = Json(FloorName);
        Floor = Load(content, FloorBlockName, floor, SingleFrame);
        FloorVariants = floor.GetProperty(FloorVariantsKey).GetInt32();
        foreach (var look in looks.SelfLit) _characters[look.Id] = DrawnByGame(look);
        foreach (int heightCentiunits in _wallHeightsCentiunits)
        {
            string wallName = string.Format(WallNameFormat, heightCentiunits);
            _walls[heightCentiunits] = Load(content, wallName + BlockSuffix, Json(wallName), SingleFrame);
        }
    }

    /// <summary>The animations of a character the game draws itself, one row for each direction, all alike.</summary>
    CharacterSheets DrawnByGame(CharacterLook look)
    {
        if (look.Id != CharacterLooks.EmberWispId) throw new ArgumentException($"no pictures are drawn for '{look.Id}'", nameof(look));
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
            FrameW = w, FrameH = h, AnchorX = EmberWispTexels.AnchorX, AnchorY = EmberWispTexels.AnchorY,
            Scale = EmberWispTexels.HeightUnits, Frames = frames,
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

    Texture2D DrawnTexture(int width, Color[] texels)
    {
        var texture = new Texture2D(Floor.Colour.GraphicsDevice, width, texels.Length / width);
        texture.SetData(texels);
        return texture;
    }

    /// <summary>The floor sheet as a terrain style shows it: its own colours, the floor's shape, normals and heights. Made when first asked for.</summary>
    public Sheet Terrain(TerrainStyle style)
    {
        if (!_terrain.TryGetValue(style, out var sheet)) _terrain[style] = sheet = MakeTerrain(style);
        return sheet;
    }

    /// <summary>The picture of an item on the floor. Drawn by the game and made when first asked for.</summary>
    public Sheet Pickup(PickupKind kind)
    {
        if (!_pickups.TryGetValue(kind, out var sheet)) _pickups[kind] = sheet = MakePickup(kind);
        return sheet;
    }

    Sheet MakePickup(PickupKind kind) => kind switch
    {
        PickupKind.HealingPotion => new Sheet
        {
            Colour = PotionTexture(PotionTexels.Colour()), Normal = PotionTexture(PotionTexels.Normal()), Height = PotionTexture(PotionTexels.Heights()),
            FrameW = PotionTexels.Width, FrameH = PotionTexels.Height, AnchorX = PotionTexels.AnchorX, AnchorY = PotionTexels.AnchorY,
            Scale = PotionTexels.HeightUnits, Frames = SingleFrame,
        },
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "no picture for this item"),
    };

    Texture2D PotionTexture(Color[] texels)
    {
        var texture = new Texture2D(Floor.Colour.GraphicsDevice, PotionTexels.Width, PotionTexels.Height);
        texture.SetData(texels);
        return texture;
    }

    Sheet MakeTerrain(TerrainStyle style)
    {
        var floor = new Color[Floor.Colour.Width * Floor.Colour.Height];
        Floor.Colour.GetData(floor);
        var texels = style switch
        {
            TerrainStyle.Lava => LavaTexels.Of(floor, Floor.Colour.Width),
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, "no picture for this terrain style"),
        };
        var colour = new Texture2D(Floor.Colour.GraphicsDevice, Floor.Colour.Width, Floor.Colour.Height);
        colour.SetData(texels);
        return new Sheet
        {
            Colour = colour, Normal = Floor.Normal, Height = Floor.Height,
            FrameW = Floor.FrameW, FrameH = Floor.FrameH, AnchorX = Floor.AnchorX, AnchorY = Floor.AnchorY,
            Scale = Floor.Scale, Frames = Floor.Frames,
        };
    }

    static JsonElement Json(string name)
    {
        using var stream = TitleContainer.OpenStream(SpriteJsonFolder + name + JsonExtension);
        using var document = JsonDocument.Parse(stream);
        return document.RootElement.Clone();
    }

    CharacterSheets LoadCharacter(ContentManager content, string name)
    {
        var sheets = new Dictionary<string, Sheet>();
        var loops = new Dictionary<string, bool>();
        var json = Json(name);
        foreach (var animation in json.GetProperty(AnimationsKey).EnumerateObject())
        {
            int frames = animation.Value.GetProperty(FramesKey).GetInt32();
            sheets[animation.Name] = Load(content, name + AnimationNameSeparator + animation.Name, json, frames);
            loops[animation.Name] = animation.Value.GetProperty(LoopKey).GetBoolean();
            Fps = (float)animation.Value.GetProperty(FpsKey).GetDouble();
        }
        return new CharacterSheets(sheets, loops);
    }

    Sheet Load(ContentManager content, string name, JsonElement json, int frames)
    {
        var frameSize = json.GetProperty(FrameSizeKey);
        var anchor = json.GetProperty(AnchorKey);
        Ppu = (float)json.GetProperty(PpuKey).GetDouble();
        return new Sheet
        {
            Colour = content.Load<Texture2D>(SpriteContentFolder + name + ColourSuffix),
            Normal = content.Load<Texture2D>(SpriteContentFolder + name + NormalSuffix),
            Height = content.Load<Texture2D>(SpriteContentFolder + name + HeightSuffix),
            FrameW = frameSize[0].GetInt32(),
            FrameH = frameSize[1].GetInt32(),
            AnchorX = anchor[0].GetInt32(),
            AnchorY = anchor[1].GetInt32(),
            Scale = (float)json.GetProperty(HeightScaleKey).GetDouble(),
            Frames = frames,
        };
    }

    /// <summary>Which of a character's animations a sheet is, and whether it loops; throws on a sheet that is not one.</summary>
    public (string Name, bool Loops) AnimationOf(Sheet sheet)
    {
        foreach (var character in _characters.Values)
        {
            foreach (var (name, candidate) in character.Animations)
            {
                if (candidate == sheet) return (name, character.Loops[name]);
            }
        }
        throw new ArgumentException("not a character sheet", nameof(sheet));
    }

    /// <summary>The wall sprite for a tile height (nearest of 0.5, 1, 2, 3).</summary>
    public Sheet WallFor(float height) => _walls[WallSpriteCentiunits(height)];

    /// <summary>
    /// Which of the wall sprites a tile of this height is drawn with. The nearest is meant: a tileset may give a height there is no
    /// sprite for (wall_6 in data/levels is 6 units), and it is drawn as the tallest.
    /// </summary>
    internal static int WallSpriteCentiunits(float height)
    {
        int nearest = TallestWallCentiunits;
        float nearestDistance = float.MaxValue;
        foreach (int centiunits in _wallHeightsCentiunits)
        {
            float distance = Math.Abs(centiunits / CentiunitsPerUnit - height);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = centiunits;
            }
        }
        return nearest;
    }
}

/// <summary>Procedural glow textures (radial blobs with posterised rings). Alpha is the additive strength.</summary>
public static class Glow
{
    // Flame shape. Sizes are in texture pixels for a flame scale of 1; the shape numbers are fractions of the flame's height or width.
    const int FlameBaseWidthPx = 9;
    const int FlameBaseHeightPx = 14;
    const float FlameSizeFactor = 1.3f;     // sizes were tuned for a scale of 1.3 times the nominal one; a smaller value shrinks every flame
    const int FlameMinWidthPx = 3;
    const int FlameMinHeightPx = 5;
    const float FlameWidthDivisor = 2.1f;   // the widest half-width is width / this, so the flame never touches the edge
    const float FlameBellyEnd = 0.85f;      // down to this share of the height the flame widens like t^FlameBellyExponent, then it rounds off
    const float FlameBellyExponent = 0.8f;
    const float FlameRoundingLength = 0.15f;  // the rounded base takes this last share of the height
    const float FlameRoundingStrength = 0.9f; // 1 would close the base to a point
    const float FlameMinHalfWidthForCore = 0.5f;
    const float FlameCoreHot = 0.6f;        // core value above this (and in the lower 60% of the height) is the white-yellow centre
    const float FlameCoreHotMinHeightShare = 0.4f;
    const float FlameCoreMid = 0.25f;       // above this the orange middle, below it the dark red rim
    static readonly Color _flameHotColour = new(255, 230, 140, 255);
    static readonly Color _flameMidColour = new(255, 170, 60, 255);
    static readonly Color _flameRimColour = new(200, 80, 20, 255);

    public static Texture2D Blob(GraphicsDevice device, int size, Color[] rings)
    {
        var data = new Color[size * size];
        float radius = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float offsetX = x + 0.5f - radius;
                float offsetY = y + 0.5f - radius;
                float distance = MathF.Sqrt(offsetX * offsetX + offsetY * offsetY) / radius;
                if (distance >= 1f) continue;
                int ring = Math.Min(rings.Length - 1, (int)(distance * rings.Length));
                data[y * size + x] = rings[ring];
            }
        }
        var texture = new Texture2D(device, size, size);
        texture.SetData(data);
        return texture;
    }

    /// <summary>A small teardrop flame, pointing up.</summary>
    public static Texture2D Flame(GraphicsDevice device, float scale)
    {
        int width = Math.Max(FlameMinWidthPx, (int)MathF.Round(FlameBaseWidthPx * scale * FlameSizeFactor)) | 1; // odd, so there is a centre column
        int height = Math.Max(FlameMinHeightPx, (int)MathF.Round(FlameBaseHeightPx * scale * FlameSizeFactor));
        var data = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float down = y / (float)(height - 1); // 0 at the top, 1 at the bottom
            float halfWidth = FlameHalfWidth(width, down);
            for (int x = 0; x < width; x++)
            {
                float fromCentre = MathF.Abs(x + 0.5f - width / 2f);
                if (fromCentre >= halfWidth) continue;
                float core = 1f - fromCentre / Math.Max(FlameMinHalfWidthForCore, halfWidth);
                data[y * width + x] = FlameColour(core, down);
            }
        }
        var texture = new Texture2D(device, width, height);
        texture.SetData(data);
        return texture;
    }

    static float FlameHalfWidth(int width, float down)
    {
        float widest = width / FlameWidthDivisor;
        if (down < FlameBellyEnd) return widest * MathF.Pow(down, FlameBellyExponent);
        float intoRounding = (down - FlameBellyEnd) / FlameRoundingLength * FlameRoundingStrength;
        return widest * MathF.Sqrt(Math.Max(0, 1 - intoRounding));
    }

    static Color FlameColour(float core, float down)
    {
        if (core > FlameCoreHot && down > FlameCoreHotMinHeightShare) return _flameHotColour;
        return core > FlameCoreMid ? _flameMidColour : _flameRimColour;
    }
}
