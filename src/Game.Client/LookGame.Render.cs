using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

public sealed partial class LookGame
{
    // ---------------- draw list ----------------

    /// <summary>One sprite in the draw list. Immutable: the fade fields are set by copying with <c>with</c>.</summary>
    readonly record struct Item(
        Sheet Sheet,
        Rectangle SourceRect,
        Point TopLeft,
        float Key,
        bool IsWall,
        int Sequence,
        float Lift = 0f,
        bool IsFaded = false,
        bool IsCharacter = false,
        bool IsBanshee = false,
        Vector2 FadeCentre = default,
        float FadeRadius = 0f)
    {
        public Rectangle Rect => new(TopLeft.X, TopLeft.Y, SourceRect.Width, SourceRect.Height);
    }

    readonly List<Item> _floorItems = new();
    readonly List<Item> _standingItems = new();

    /// <summary>Sequence is the item's index in the standing list when it is made, so equal sort keys keep their creation order.</summary>
    Item MakeItem(Sheet sheet, Rectangle sourceRect, Vec3 ground, float key, bool isWall)
    {
        var screen = _cam.ProjI(ground.X, ground.Y, ground.Z);
        var topLeft = new Point(screen.X - sheet.AnchorX, screen.Y - sheet.AnchorY);
        return new Item(sheet, sourceRect, topLeft, key, isWall, _standingItems.Count);
    }

    bool IsVisible(Rectangle rect) => rect.Right > 0 && rect.Bottom > 0 && rect.X < RenderTargetWidth && rect.Y < RenderTargetHeight;

    void BuildScene(float fractionalTick)
    {
        _floorItems.Clear();
        _standingItems.Clear();
        AddTileItems();
        AddTorchItems();
        AddEntityItems(fractionalTick);
        _standingItems.Sort(CompareDrawOrder);
        FadeWallsOverHero();
    }

    static int CompareDrawOrder(Item a, Item b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Sequence.CompareTo(b.Sequence);

    void AddTileItems()
    {
        var map = _world.Map;
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                float wallHeight = map.HeightAt(x, z);
                var tileCentre = new Vec3(x + 0.5f, 0, z + 0.5f);
                if (wallHeight <= 0) AddFloorItem(x, z, tileCentre);
                else AddWallItem(x, z, wallHeight, tileCentre);
            }
        }
    }

    void AddFloorItem(int x, int z, Vec3 tileCentre)
    {
        int variant = (x * 7 + z * 13 + (x * z)) % _sheets.FloorVariants;
        var floor = _sheets.Floor;
        var item = MakeItem(floor, new Rectangle(variant * floor.FrameW, 0, floor.FrameW, floor.FrameH), tileCentre, 0, false);
        if (IsVisible(item.Rect)) _floorItems.Add(item);
    }

    void AddWallItem(int x, int z, float wallHeight, Vec3 tileCentre)
    {
        var wallSheet = _sheets.WallFor(wallHeight);
        var item = MakeItem(wallSheet, new Rectangle(0, 0, wallSheet.FrameW, wallSheet.FrameH), tileCentre, x + z + 1f, true);
        if (IsVisible(item.Rect)) _standingItems.Add(item);
    }

    void AddTorchItems()
    {
        foreach (var torch in ActiveTorches)
        {
            // The torch hangs on the room-side face of its wall tile.
            float groundX = torch.TileX + 0.5f + torch.FaceDir.X * 0.5f;
            float groundZ = torch.TileZ + 0.5f + torch.FaceDir.Y * 0.5f;
            int direction = (Anim.DirIndex(torch.FaceDir.X, torch.FaceDir.Y) + Options.TorchDirOffset) & 7;
            var sheet = _sheets.Torch;
            var sourceRect = new Rectangle(0, direction * sheet.FrameH, sheet.FrameW, sheet.FrameH);
            var item = MakeItem(sheet, sourceRect, new Vec3(groundX, 0, groundZ), groundX + groundZ + 0.6f, false);
            if (IsVisible(item.Rect)) _standingItems.Add(item);
        }
    }

    void AddEntityItems(float fractionalTick)
    {
        foreach (var entity in _world.Entities)
        {
            if (entity.Kind == EntityKind.Chest) AddChestItem(entity);
            else AddCharacterItem(entity, fractionalTick);
        }
    }

    void AddChestItem(Entity chest)
    {
        var sheet = chest.Opened ? _sheets.ChestOpen : _sheets.ChestClosed;
        var sourceRect = new Rectangle(0, 0, sheet.FrameW, sheet.FrameH);
        _standingItems.Add(MakeItem(sheet, sourceRect, chest.Pos, chest.Pos.X + chest.Pos.Z + 0.3f, false));
    }

    void AddCharacterItem(Entity character, float fractionalTick)
    {
        var (sheet, sourceRect) = _anim.Frame(character, fractionalTick);
        var renderPos = RenderPos(character);
        // Feet at the entity's height (the banshee floats).
        var item = MakeItem(sheet, sourceRect, renderPos, renderPos.X + renderPos.Z + 0.3f, false);
        _standingItems.Add(item with { IsCharacter = true, IsBanshee = character.Kind == EntityKind.Banshee, Lift = character.Pos.Y });
    }

    /// <summary>Walls in front of the hero that overlap him fade out around him.</summary>
    void FadeWallsOverHero()
    {
        var heroPos = RenderPos(_world.Hero);
        var heroFeet = _cam.ProjI(heroPos.X, 0, heroPos.Z);
        var heroRect = new Rectangle(heroFeet.X - (int)(0.45f * Ppu), heroFeet.Y - (int)(1.8f * Ppu * Camera.Cos30) - 2, (int)(0.9f * Ppu) + 1, (int)(1.8f * Ppu * Camera.Cos30) + 3);
        float heroKey = heroPos.X + heroPos.Z + 0.3f;
        for (int i = 0; i < _standingItems.Count; i++)
        {
            var item = _standingItems[i];
            if (!item.IsWall || item.Key <= heroKey || !item.Rect.Intersects(heroRect)) continue;
            _standingItems[i] = item with
            {
                IsFaded = true,
                FadeCentre = new Vector2(heroFeet.X, heroFeet.Y - 0.9f * Ppu * Camera.Cos30),
                FadeRadius = 0.85f * Ppu * Camera.Cos30 + 3,
            };
        }
    }

    // ---------------- passes ----------------

    void DrawPass(RenderTarget2D target, string technique, int pass)
    {
        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(pass == 1 ? new Color(128, 128, 255) : Color.Black);
        _spriteEffect.CurrentTechnique = _spriteEffect.Techniques[technique];
        _spriteEffect.Parameters["FadeOn"]?.SetValue(0f);
        BeginSprites();
        foreach (var item in _floorItems) DrawItem(item, pass);
        foreach (var item in _standingItems)
        {
            if (item.IsFaded) DrawFadedItem(item, pass);
            else DrawItem(item, pass);
        }
        _spriteBatch.End();
    }

    /// <summary>A faded wall is drawn in its own batch, because the fade parameters belong to that one sprite.</summary>
    void DrawFadedItem(Item item, int pass)
    {
        _spriteBatch.End();
        _spriteEffect.Parameters["FadeOn"]?.SetValue(1f);
        _spriteEffect.Parameters["SpriteOrigin"]?.SetValue(new Vector2(item.TopLeft.X, item.TopLeft.Y));
        _spriteEffect.Parameters["TexSize"]?.SetValue(new Vector2(item.SourceRect.Width, item.SourceRect.Height));
        _spriteEffect.Parameters["FadeCentre"]?.SetValue(item.FadeCentre);
        _spriteEffect.Parameters["FadeRadius"]?.SetValue(item.FadeRadius);
        BeginSprites();
        DrawItem(item, pass);
        _spriteBatch.End();
        _spriteEffect.Parameters["FadeOn"]?.SetValue(0f);
        BeginSprites();
    }

    void BeginSprites() => _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteEffect);

    void DrawItem(Item item, int pass)
    {
        var texture = pass == 0 ? item.Sheet.Colour : pass == 1 ? item.Sheet.Normal : item.Sheet.Height;
        var tint = Color.White;
        // Character mark in the normal pass: alpha 0.5 for the hero, 0.4 for the banshee.
        if (pass == 1 && item.IsCharacter) tint = new Color((byte)255, (byte)255, (byte)255, (byte)(item.IsBanshee ? 102 : 128));
        if (pass == 2) tint = HeightTint(item);
        _spriteBatch.Draw(texture, new Vector2(item.TopLeft.X, item.TopLeft.Y), item.SourceRect, tint);
    }

    /// <summary>Height pass colour: red is the sprite's height, green its lift off the floor, both as 0..4 units over 0..255.</summary>
    static Color HeightTint(Item item)
    {
        byte spriteHeight = (byte)Math.Clamp((int)MathF.Round(item.Sheet.Scale / 4f * 255f), 0, 255);
        byte lift = (byte)Math.Clamp((int)MathF.Round(item.Lift / 4f * 255f), 0, 255);
        return new Color(spriteHeight, lift, (byte)0, (byte)255);
    }

    static readonly VertexPositionColorTexture[] Quad =
    {
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    };

    void LightPass(float fractionalTick)
    {
        var lightPositions = new List<Vector3>();
        var lightColours = new List<Vector3>();
        float flicker = 1f + 0.06f * MathF.Sin(fractionalTick * 0.9f) + 0.04f * MathF.Sin(fractionalTick * 2.3f + 1f);
        if (Options.NoFlicker) flicker = 1f;
        float torchFlicker = Smooth ? 1f : flicker; // smooth modes: the flicker is applied after quantisation, in the shader
        if (Options.StressMode) AddStressLights(lightPositions, lightColours, fractionalTick);
        int torchCount = AddTorchLights(lightPositions, lightColours, torchFlicker);
        AddFireballLights(lightPositions, lightColours);
        AddImpactLights(lightPositions, lightColours);
        int lightCount = Math.Min(8, lightPositions.Count);
        var lightPositionArray = new Vector3[8];
        var lightColourArray = new Vector3[8];
        for (int i = 0; i < lightCount; i++)
        {
            lightPositionArray[i] = lightPositions[i];
            lightColourArray[i] = lightColours[i];
        }

        var casters = SelectShadowCasters();
        var casterPositions = new Vector3[ShadowCasters.Max];
        var casterRadii = new Vector3[ShadowCasters.Max];
        int casterCount = casters.Count;
        for (int i = 0; i < casterCount; i++)
        {
            casterPositions[i] = ToScene(casters[i].X, casters[i].Y, casters[i].Z);
            var radius = casters[i].Radius;
            casterRadii[i] = new Vector3(radius.X, radius.Y, radius.Z);
        }
        _shadowCasterCount = casterCount;

        SetLitEffectParameters(lightPositionArray, lightColourArray, lightCount, casterPositions, casterRadii, casterCount, torchCount, flicker);
        DrawLightQuad();
    }

    /// <summary>One light per torch on the room-side face of its wall; returns how many were added (the shader needs the count).</summary>
    int AddTorchLights(List<Vector3> positions, List<Vector3> colours, float torchFlicker)
    {
        int torchCount = 0;
        foreach (var torch in ActiveTorches)
        {
            if (_tune["torches_on"] < 0.5f) break;
            float lightX = torch.TileX + 0.5f + torch.FaceDir.X * (0.5f + 0.35f);
            float lightZ = torch.TileZ + 0.5f + torch.FaceDir.Y * (0.5f + 0.35f);
            positions.Add(ToScene(lightX, 1.9f, lightZ));
            colours.Add(_torchLightColour * torchFlicker * _tune["torch_mul"]);
            torchCount++;
        }
        return torchCount;
    }

    void AddFireballLights(List<Vector3> positions, List<Vector3> colours)
    {
        foreach (var fireball in _world.Fireballs)
        {
            var fireballPos = fireball.Position;
            positions.Add(ToScene(fireballPos.X, fireballPos.Y, fireballPos.Z));
            colours.Add(_fireLightColour);
        }
    }

    /// <summary>A fading light at each recent impact; a wall impact is moved towards the hero so the light sits in the room.</summary>
    void AddImpactLights(List<Vector3> positions, List<Vector3> colours)
    {
        var heroPos = _world.Hero.Pos;
        foreach (var impact in _impacts)
        {
            float age = _world.TickCount + _alpha - impact.Tick;
            if (age < 0 || age > 8) continue;
            var lightPos = impact.WorldPos;
            if (impact.IsWall)
            {
                float dx = heroPos.X - lightPos.X;
                float dz = heroPos.Z - lightPos.Z;
                float distance = MathF.Sqrt(dx * dx + dz * dz);
                if (distance > 0.01f)
                {
                    lightPos.X += dx / distance * 0.45f;
                    lightPos.Z += dz / distance * 0.45f;
                }
            }
            positions.Add(ToScene(lightPos.X, Math.Max(0.6f, lightPos.Y), lightPos.Z));
            colours.Add(_fireLightColour * (1f - age / 8f));
        }
    }

    List<Caster> SelectShadowCasters()
    {
        var candidates = new List<CasterCandidate>();
        foreach (var entity in _world.Entities)
        {
            if (!entity.IsAlive) continue;
            var renderPos = RenderPos(entity);
            var screen = _cam.Proj(renderPos.X, renderPos.Y, renderPos.Z);
            candidates.Add(new CasterCandidate(entity.Id, entity.Kind, renderPos.X, renderPos.Y, renderPos.Z, screen.X, screen.Y));
        }
        return ShadowCasters.Select(candidates, _world.Hero.Id, RenderTargetWidth, RenderTargetHeight, 3f * Ppu); // a shadow reaches about 3 tiles
    }

    void SetLitEffectParameters(Vector3[] lightPositions, Vector3[] lightColours, int lightCount, Vector3[] casterPositions, Vector3[] casterRadii, int casterCount, int torchCount, float flicker)
    {
        var shader = _litEffect.Parameters;
        shader["Ppu"].SetValue(Ppu);
        shader["Res"].SetValue(new Vector2(RenderTargetWidth, RenderTargetHeight));
        shader["Origin"].SetValue(new Vector2(_cam.Ox, _cam.Oy));
        shader["MapSize"].SetValue(new Vector2(_world.Map.Width, _world.Map.Depth));
        shader["LightPos"].SetValue(lightPositions);
        shader["LightCol"].SetValue(lightColours);
        shader["LightCount"].SetValue((float)lightCount);
        shader["CharPos"].SetValue(casterPositions);
        shader["CharCount"].SetValue((float)casterCount);
        shader["CharRadius"].SetValue(casterRadii);
        shader["Steps"].SetValue(16f);
        shader["TorchCount"]?.SetValue((float)torchCount);
        shader["Flicker"]?.SetValue(Smooth ? flicker : 1f);
        shader["Ambient"].SetValue(new Vector3(_tune["amb_r"], _tune["amb_g"], _tune["amb_b"]));
        shader["Atten"].SetValue(_tune["atten"]);
        shader["Levels"].SetValue(MathF.Round(_tune["levels"]));
        _tune.Apply(_litEffect);
        shader["Debug"].SetValue(0f);
        // The exporter already grades the characters, so they get neutral saturation and contrast here.
        shader["CharSaturation"]?.SetValue(1.0f);
        shader["CharContrast"]?.SetValue(1.0f);
        shader["Saturation"]?.SetValue(0.6f);
        shader["ColourTex"].SetValue(_colour);
        shader["NormalTex"].SetValue(_normal);
        shader["HeightTex"].SetValue(_height);
        shader["TileTex"].SetValue(_wallHeightTexture);
    }

    void DrawLightQuad()
    {
        GraphicsDevice.SetRenderTarget(_lit);
        GraphicsDevice.Clear(Color.Black);
        for (int i = 0; i < 4; i++) GraphicsDevice.SamplerStates[i] = SamplerState.PointClamp;
        GraphicsDevice.BlendState = Options.StressMode && Options.StressLoad > 1 && Options.LoadAdditive ? BlendState.Additive : BlendState.Opaque;
        // Extra passes redraw the same picture: a probe for spare GPU capacity.
        for (int pass = 0; pass < Math.Max(1, Options.StressMode ? Options.StressLoad : 1); pass++)
        {
            _litEffect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad, 0, 2);
        }
    }

    void Overlays(float fractionalTick)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp);
        DrawTorchFlames(fractionalTick);
        DrawFireballs(fractionalTick);
        DrawImpactBursts();
        _spriteBatch.End();
    }

    void DrawTorchFlames(float fractionalTick)
    {
        int torchIndex = 0;
        foreach (var torch in ActiveTorches)
        {
            if (_tune["torches_on"] < 0.5f) break;
            float groundX = torch.TileX + 0.5f + torch.FaceDir.X * 0.5f;
            float groundZ = torch.TileZ + 0.5f + torch.FaceDir.Y * 0.5f;
            var flameBase = _cam.ProjI(groundX, 1.85f, groundZ);
            int sway = (int)MathF.Round(MathF.Sin(fractionalTick * 0.7f + torchIndex * 2f));
            int stretch = (((int)(fractionalTick * 0.5f) + torchIndex) % 3 == 0) ? 1 : 0;
            _spriteBatch.Draw(_flame, new Rectangle(flameBase.X - _flame.Width / 2 + sway, flameBase.Y - _flame.Height - stretch, _flame.Width, _flame.Height + stretch), Color.White);
            torchIndex++;
        }
    }

    /// <summary>Each fireball: a short ember trail (positions of the last 6 ticks), then the glowing ball with a flicker.</summary>
    void DrawFireballs(float fractionalTick)
    {
        foreach (var fireball in _world.Fireballs)
        {
            for (int ticksBack = 6; ticksBack >= 1; ticksBack--) DrawEmberTrailPuff(fireball, ticksBack);
            var ballPos = FireballPositionAt(fireball, fireball.Age + _alpha);
            var ballScreen = _cam.ProjI(ballPos.X, ballPos.Y, ballPos.Z);
            float flicker = 1f + 0.08f * MathF.Sin(fractionalTick * 2.1f) + 0.06f * MathF.Sin(fractionalTick * 5.3f + 1f);
            int ballSize = (int)MathF.Round(_fireball.Width * flicker);
            _spriteBatch.Draw(_fireball, new Rectangle(ballScreen.X - ballSize / 2, ballScreen.Y - ballSize / 2, ballSize, ballSize), Color.White);
        }
    }

    void DrawEmberTrailPuff(Fireball fireball, int ticksBack)
    {
        float age = Math.Max(0, fireball.Age + _alpha - ticksBack);
        var puffPos = FireballPositionAt(fireball, age);
        var puffScreen = _cam.ProjI(puffPos.X, puffPos.Y, puffPos.Z);
        int puffSize = Math.Max(3, (int)MathF.Round(_fireballTrail.Width * (1.15f - ticksBack * 0.13f))) | 1;
        float fade = 0.85f * (1f - (ticksBack - 1) / 6f);
        _spriteBatch.Draw(_fireballTrail, new Rectangle(puffScreen.X - puffSize / 2, puffScreen.Y - puffSize / 2, puffSize, puffSize), Color.White * fade);
    }

    /// <summary>Each recent impact: an expanding burst, and for its first moments a short bright flash.</summary>
    void DrawImpactBursts()
    {
        foreach (var impact in _impacts)
        {
            float age = _world.TickCount + _alpha - impact.Tick;
            if (age < 0 || age > 6) continue;
            var screen = _cam.ProjI(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
            int burstSize = (int)((10 + age * 4) * _pixelEffectScale * 1.4f) + 4;
            _spriteBatch.Draw(_burst, new Rectangle(screen.X - burstSize / 2, screen.Y - burstSize / 2, burstSize, burstSize), Color.White * (1f - age / 6f));
            if (age >= 2.5f) continue;
            int flashSize = (int)((20 + age * 14) * _pixelEffectScale * 1.4f) + 5;
            _spriteBatch.Draw(_flash, new Rectangle(screen.X - flashSize / 2, screen.Y - flashSize / 2, flashSize, flashSize), Color.White * (1f - age / 2.5f));
        }
    }

    static Vec3 FireballPositionAt(Fireball fireball, float age)
    {
        float s = fireball.Duration <= 0 ? fireball.Result.S : fireball.Result.S * Math.Min(1f, age / fireball.Duration);
        return new Vec3(fireball.Start.X + (fireball.Target.X - fireball.Start.X) * s, FireballTrace.HeightAt(fireball.Start, fireball.Target, fireball.Apex, s), fireball.Start.Z + (fireball.Target.Z - fireball.Start.Z) * s);
    }

    static readonly RasterizerState ScissorRaster = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    void Present(RenderTarget2D? target, int targetWidth, int targetHeight)
    {
        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(Color.Black);
        int presentScale = Math.Max(1, Math.Min(targetWidth / _internalWidth, targetHeight / InternalHeight));
        var visible = new Rectangle((targetWidth - _internalWidth * presentScale) / 2, (targetHeight - InternalHeight * presentScale) / 2, _internalWidth * presentScale, InternalHeight * presentScale);
        int margin = Margin;
        // The whole target (with its margin) is drawn, shifted by the sub-pixel remainder; the margin is cut off at the visible rectangle.
        var destination = new Rectangle(visible.X + _cam.ShiftX - margin * presentScale, visible.Y + _cam.ShiftY - margin * presentScale, RenderTargetWidth * presentScale, RenderTargetHeight * presentScale);
        if (margin > 0) GraphicsDevice.ScissorRectangle = visible;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, margin > 0 ? ScissorRaster : RasterizerState.CullCounterClockwise);
        _spriteBatch.Draw(_lit, destination, Color.White);
        _spriteBatch.End();
    }

    /// <summary>Writes the target as a PNG; the caller reports the SHOT line, so saving and printing stay separate.</summary>
    static void Save(RenderTarget2D target, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var file = File.Create(path);
        target.SaveAsPng(file, target.Width, target.Height);
    }

    static void ReportShot(string path) => Console.WriteLine("SHOT " + path);
}
