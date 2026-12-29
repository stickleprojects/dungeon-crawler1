using System;
using System.Collections.Generic;
using System.Text.Json;
using Game.Core.Items;
using Game.Client.Rendering.Looks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering.Sprites;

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

/// <summary>Holds the sprite sheets: the scenery, and the characters of one level. It loads the exported ones; <see cref="GeneratedSheets"/> makes the rest. Sizes, anchors, frame counts, loops and the pixels-per-unit all come from the exporter's JSON files (copied to the content folder).</summary>
public sealed class Sheets : IDisposable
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
    internal const int SingleFrame = 1;
    /// <summary>Used until an animation file gives its own fps.</summary>
    const float DefaultFps = 12f;
    const string AnimationNameSeparator = "_";

    readonly Dictionary<string, CharacterSheets> _characters = new();
    readonly Dictionary<int, Sheet> _walls = new();
    readonly GeneratedSheets _generated;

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
        _generated = new GeneratedSheets(Floor);
        foreach (var look in looks.SelfLit) _characters[look.Id] = _generated.Character(look);
        foreach (int heightCentiunits in _wallHeightsCentiunits)
        {
            string wallName = string.Format(WallNameFormat, heightCentiunits);
            _walls[heightCentiunits] = Load(content, wallName + BlockSuffix, Json(wallName), SingleFrame);
        }
    }

    /// <summary>The floor sheet as a terrain style shows it (<see cref="GeneratedSheets.Terrain"/>).</summary>
    public Sheet Terrain(TerrainStyle style) => _generated.Terrain(style);

    /// <summary>The picture of an item on the floor (<see cref="GeneratedSheets.Pickup"/>).</summary>
    public Sheet Pickup(PickupKind kind) => _generated.Pickup(kind);

    /// <summary>Releases the textures drawn for these sheets. The loaded ones are the content manager's.</summary>
    public void Dispose() => _generated.Dispose();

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
