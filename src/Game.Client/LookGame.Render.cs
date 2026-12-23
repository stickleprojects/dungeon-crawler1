using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Game.Client.SceneMetrics;

namespace Game.Client;

public sealed partial class LookGame
{
    // ---------------- constants ----------------

    // Floor variant hash: scatters the floor tile variants over the map. Changing a factor reshuffles every floor.
    const int FloorHashXFactor = 7;
    const int FloorHashZFactor = 13;

    // Draw order: items sort by x + z (tiles further from the viewer first) plus an offset that puts one kind in front of
    // another on the same tile. Changing an offset makes walls, torches or characters draw in the wrong order.
    const float WallSortOffset = 1f;
    const float TorchSortOffset = 0.6f;
    const float StandingSortOffset = 0.3f; // chests, characters and the hero's own key (walls fade only in front of the hero)

    const int DirectionMask = 7; // the scene has 8 directions (Anim.DirIndex); the torch direction offset wraps with this mask

    // Wall fade: the box around the hero that fades the walls overlapping him, in internal px beyond the body box.
    const int FadeBoxTopPaddingPx = 2;
    const int FadeBoxWidthPaddingPx = 1;
    const int FadeBoxHeightPaddingPx = FadeBoxTopPaddingPx + 1; // top padding plus 1 below the feet
    const float FadeRadiusBodyUnits = 0.85f; // a little under the half height, so the fade hugs the body
    const int FadeRadiusPaddingPx = 3;

    // Normal pass: the colour of a surface facing the viewer (0.5, 0.5, 1 in the 0..255 normal encoding), and the alpha that
    // marks a character in it (the lit shader reads it). Hero 0.5, banshee 0.4 of full alpha. Lit.fx:61-62 treats alpha below 0.75
    // as a character and below 0.45 as a banshee, so the hero value must stay in [0.45, 0.75) and the banshee value below 0.45.
    static readonly Color _flatNormalColour = new(128, 128, 255);
    const int HeroNormalMarkAlpha = 128;
    const int BansheeNormalMarkAlpha = 102;
    const byte FullAlpha = 255;

    // Lights. The shader's LightPos and LightCol arrays have this length (LIGHTS in Lit.fx); extra lights are dropped.
    const int MaxShaderLights = 8;
    const float TorchLightOutUnits = 0.35f; // how far the light sits out from the wall face, past the mount point
    const float TorchLightHeightUnits = 1.9f;
    const float ImpactLightTicks = 8f; // an impact light fades out over this many ticks
    const float WallImpactMinDistanceUnits = 0.01f; // below this the hero is too close to give a direction
    const float WallImpactPullUnits = 0.45f; // a wall impact light moves this far towards the hero, into the room
    const float ImpactLightMinHeightUnits = 0.6f;
    const float ShadowReachUnits = 3f; // a shadow reaches about 3 tiles; casters further away are not sent
    const float ShadowMarchSteps = 16f; // Steps in Lit.fx: shadow march samples per pixel, 1 to MAXSTEPS (24)
    const float NeutralCharacterGrade = 1.0f; // the exporter already grades characters: neutral saturation and contrast
    const float SceneSaturation = 0.6f;
    const int QuadTriangleCount = 2; // the full-screen light quad is a strip of two triangles
    const int LitSamplerCount = 4; // colour, normal, height and the wall tile texture

    // Light flicker is 1 plus two sine waves: amplitude (fraction of full light) and rate (radians per tick). The second
    // wave has a phase of 1 radian so the two never line up.
    const float FlickerSecondWavePhaseRadians = 1f;
    const float TorchFlickerAmplitude = 0.06f;
    const float TorchFlickerRate = 0.9f;
    const float TorchFlickerSecondAmplitude = 0.04f;
    const float TorchFlickerSecondRate = 2.3f;
    const float FireballFlickerAmplitude = 0.08f;
    const float FireballFlickerRate = 2.1f;
    const float FireballFlickerSecondAmplitude = 0.06f;
    const float FireballFlickerSecondRate = 5.3f;

    // Flame sprite on a torch: sways one pixel left or right, and stretches one pixel taller on one tick in three.
    const float FlameSwayRate = 0.7f; // radians per tick
    const float FlameSwayPhasePerTorch = 2f; // radians, so neighbouring flames are out of step
    const float FlameStretchRate = 0.5f; // stretch steps per tick
    const int FlameStretchPeriod = 3;

    // Ember trail behind a fireball: one puff for each of the last 6 ticks, shrinking and fading with age.
    const int EmberTrailTicks = 6;
    const float EmberSizeStart = 1.15f; // puff width as a multiple of the trail texture, at age 0
    const float EmberSizeShrinkPerTick = 0.13f;
    const float EmberFadeStart = 0.85f; // alpha of the newest puff

    // Impact burst and flash, in px at the reference scale (scaled with the sprite scale and BurstScale), plus whole px.
    const float ImpactBurstTicks = 6f;
    const int BurstSizeBase = 10;
    const int BurstSizeGrowthPerTick = 4;
    const int BurstSizePaddingPx = 4;
    const float ImpactFlashTicks = 2.5f;
    const int FlashSizeBase = 20;
    const int FlashSizeGrowthPerTick = 14;
    const int FlashSizePaddingPx = 5;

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
        var map = _session.World.Map;
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                float wallHeight = map.HeightAt(x, z);
                var tileCentre = new Vec3(x + TileCentreUnits, 0, z + TileCentreUnits);
                if (wallHeight <= 0) AddFloorItem(x, z, tileCentre);
                else AddWallItem(x, z, wallHeight, tileCentre);
            }
        }
    }

    void AddFloorItem(int x, int z, Vec3 tileCentre)
    {
        int variant = (x * FloorHashXFactor + z * FloorHashZFactor + (x * z)) % _sheets.FloorVariants;
        var floor = _sheets.Floor;
        var item = MakeItem(floor, new Rectangle(variant * floor.FrameW, 0, floor.FrameW, floor.FrameH), tileCentre, 0, false);
        if (IsVisible(item.Rect)) _floorItems.Add(item);
    }

    void AddWallItem(int x, int z, float wallHeight, Vec3 tileCentre)
    {
        var wallSheet = _sheets.WallFor(wallHeight);
        var item = MakeItem(wallSheet, new Rectangle(0, 0, wallSheet.FrameW, wallSheet.FrameH), tileCentre, x + z + WallSortOffset, true);
        if (IsVisible(item.Rect)) _standingItems.Add(item);
    }

    /// <summary>The torch hangs on the room-side face of its wall tile; this is where, on the floor plane.</summary>
    static (float X, float Z) TorchMountPoint(Torch torch)
    {
        float groundX = torch.TileX + TileCentreUnits + torch.FaceDirX * TorchMountOffsetUnits;
        float groundZ = torch.TileZ + TileCentreUnits + torch.FaceDirZ * TorchMountOffsetUnits;
        return (groundX, groundZ);
    }

    void AddTorchItems()
    {
        foreach (var torch in ActiveTorches)
        {
            var (groundX, groundZ) = TorchMountPoint(torch);
            int direction = (Anim.DirIndex(torch.FaceDirX, torch.FaceDirZ) + Options.TorchDirOffset) & DirectionMask;
            var sheet = _sheets.Torch;
            var sourceRect = new Rectangle(0, direction * sheet.FrameH, sheet.FrameW, sheet.FrameH);
            var item = MakeItem(sheet, sourceRect, new Vec3(groundX, 0, groundZ), groundX + groundZ + TorchSortOffset, false);
            if (IsVisible(item.Rect)) _standingItems.Add(item);
        }
    }

    void AddEntityItems(float fractionalTick)
    {
        foreach (var entity in _session.World.Entities)
        {
            if (entity.Kind == EntityKind.Chest) AddChestItem(entity);
            else AddCharacterItem(entity, fractionalTick);
        }
    }

    void AddChestItem(Entity chest)
    {
        var sheet = chest.Opened ? _sheets.ChestOpen : _sheets.ChestClosed;
        var sourceRect = new Rectangle(0, 0, sheet.FrameW, sheet.FrameH);
        _standingItems.Add(MakeItem(sheet, sourceRect, chest.Pos, chest.Pos.X + chest.Pos.Z + StandingSortOffset, false));
    }

    void AddCharacterItem(Entity character, float fractionalTick)
    {
        var (sheet, sourceRect) = _anim.Frame(character, fractionalTick);
        var renderPos = RenderPos(character);
        // Feet at the entity's height (the banshee floats).
        var item = MakeItem(sheet, sourceRect, renderPos, renderPos.X + renderPos.Z + StandingSortOffset, false);
        _standingItems.Add(item with { IsCharacter = true, IsBanshee = character.Kind == EntityKind.Banshee, Lift = character.Pos.Y });
    }

    /// <summary>Walls in front of the hero that overlap him fade out around him.</summary>
    void FadeWallsOverHero()
    {
        var heroPos = RenderPos(_session.World.Hero);
        var heroFeet = _cam.ProjI(heroPos.X, 0, heroPos.Z);
        int bodyHeightPx = (int)SceneMetrics.BodyHeightPx(Ppu);
        var heroRect = new Rectangle(heroFeet.X - (int)(BodyHalfWidthUnits * Ppu), heroFeet.Y - bodyHeightPx - FadeBoxTopPaddingPx, (int)(BodyWidthUnits * Ppu) + FadeBoxWidthPaddingPx, bodyHeightPx + FadeBoxHeightPaddingPx);
        float heroKey = heroPos.X + heroPos.Z + StandingSortOffset;
        for (int i = 0; i < _standingItems.Count; i++)
        {
            var item = _standingItems[i];
            if (!item.IsWall || item.Key <= heroKey || !item.Rect.Intersects(heroRect)) continue;
            _standingItems[i] = item with
            {
                IsFaded = true,
                FadeCentre = new Vector2(heroFeet.X, heroFeet.Y - BodyHalfHeightUnits * Ppu * Camera.Cos30),
                FadeRadius = FadeRadiusBodyUnits * Ppu * Camera.Cos30 + FadeRadiusPaddingPx,
            };
        }
    }

    // ---------------- passes ----------------

    // Parameter of Sprite.fx that the wall fade sets.
    const string FadeOnParameter = "FadeOn";

    void DrawPass(RenderTarget2D target, RenderPass pass)
    {
        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(pass == RenderPass.Normal ? _flatNormalColour : Color.Black);
        _spriteEffect.CurrentTechnique = _spriteEffect.Techniques[pass.TechniqueName];
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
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
    void DrawFadedItem(Item item, RenderPass pass)
    {
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(1f);
        _spriteEffect.Parameters["SpriteOrigin"]?.SetValue(new Vector2(item.TopLeft.X, item.TopLeft.Y));
        _spriteEffect.Parameters["TexSize"]?.SetValue(new Vector2(item.SourceRect.Width, item.SourceRect.Height));
        _spriteEffect.Parameters["FadeCentre"]?.SetValue(item.FadeCentre);
        _spriteEffect.Parameters["FadeRadius"]?.SetValue(item.FadeRadius);
        BeginSprites();
        DrawItem(item, pass);
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
        BeginSprites();
    }

    void BeginSprites() => _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteEffect);

    void DrawItem(Item item, RenderPass pass)
    {
        var texture = pass.SheetTexture(item.Sheet);
        var tint = Color.White;
        // Character mark in the normal pass: alpha 0.5 for the hero, 0.4 for the banshee.
        if (pass == RenderPass.Normal && item.IsCharacter) tint = new Color(FullAlpha, FullAlpha, FullAlpha, (byte)(item.IsBanshee ? BansheeNormalMarkAlpha : HeroNormalMarkAlpha));
        if (pass == RenderPass.Height) tint = HeightTint(item);
        _spriteBatch.Draw(texture, new Vector2(item.TopLeft.X, item.TopLeft.Y), item.SourceRect, tint);
    }

    /// <summary>Height pass colour: red is the sprite's height, green its lift off the floor, both as 0..MaxWallHeightUnits units over 0..255.</summary>
    static Color HeightTint(Item item)
    {
        byte spriteHeight = EncodeSpriteHeight(item.Sheet.Scale);
        byte lift = EncodeSpriteHeight(item.Lift);
        return new Color(spriteHeight, lift, (byte)0, FullAlpha);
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
        float flicker = Flicker(fractionalTick, TorchFlickerAmplitude, TorchFlickerRate, TorchFlickerSecondAmplitude, TorchFlickerSecondRate);
        if (Options.NoFlicker) flicker = 1f;
        float torchFlicker = Smooth ? 1f : flicker; // smooth modes: the flicker is applied after quantisation, in the shader
        if (Options.StressMode) AddStressLights(lightPositions, lightColours, fractionalTick);
        int torchCount = AddTorchLights(lightPositions, lightColours, torchFlicker);
        AddFireballLights(lightPositions, lightColours);
        AddImpactLights(lightPositions, lightColours);
        int lightCount = Math.Min(MaxShaderLights, lightPositions.Count); // lights beyond the shader's array are dropped (ROADMAP)
        var lightPositionArray = new Vector3[MaxShaderLights];
        var lightColourArray = new Vector3[MaxShaderLights];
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

    /// <summary>1 plus two sine waves of the tick: the flicker of a flame or a fireball light, around 1.</summary>
    static float Flicker(float fractionalTick, float amplitude, float rate, float secondAmplitude, float secondRate) =>
        1f + amplitude * MathF.Sin(fractionalTick * rate) + secondAmplitude * MathF.Sin(fractionalTick * secondRate + FlickerSecondWavePhaseRadians);

    bool TorchesAreOff => _tune[TuneNames.TorchesOn] < TuneController.TorchesOnThreshold;

    /// <summary>One light per torch on the room-side face of its wall; returns how many were added (the shader needs the count).</summary>
    int AddTorchLights(List<Vector3> positions, List<Vector3> colours, float torchFlicker)
    {
        int torchCount = 0;
        foreach (var torch in ActiveTorches)
        {
            if (TorchesAreOff) break;
            // Its own expression, not the mount point plus an offset: that sum rounds differently.
            float lightX = torch.TileX + TileCentreUnits + torch.FaceDirX * (TorchMountOffsetUnits + TorchLightOutUnits);
            float lightZ = torch.TileZ + TileCentreUnits + torch.FaceDirZ * (TorchMountOffsetUnits + TorchLightOutUnits);
            positions.Add(ToScene(lightX, TorchLightHeightUnits, lightZ));
            colours.Add(_torchLightColour * torchFlicker * _tune[TuneNames.TorchMultiplier]);
            torchCount++;
        }
        return torchCount;
    }

    void AddFireballLights(List<Vector3> positions, List<Vector3> colours)
    {
        foreach (var fireball in _session.World.Fireballs)
        {
            var fireballPos = fireball.Position;
            positions.Add(ToScene(fireballPos.X, fireballPos.Y, fireballPos.Z));
            colours.Add(_fireLightColour);
        }
    }

    /// <summary>A fading light at each recent impact; a wall impact is moved towards the hero so the light sits in the room.</summary>
    void AddImpactLights(List<Vector3> positions, List<Vector3> colours)
    {
        var heroPos = _session.World.Hero.Pos;
        foreach (var impact in _session.Impacts)
        {
            float age = _session.World.TickCount + _cadence.Alpha - impact.Tick;
            if (age < 0 || age > ImpactLightTicks) continue;
            var lightPos = new Vector3(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
            if (impact.IsWall)
            {
                float dx = heroPos.X - lightPos.X;
                float dz = heroPos.Z - lightPos.Z;
                float distance = MathF.Sqrt(dx * dx + dz * dz);
                if (distance > WallImpactMinDistanceUnits)
                {
                    lightPos.X += dx / distance * WallImpactPullUnits;
                    lightPos.Z += dz / distance * WallImpactPullUnits;
                }
            }
            positions.Add(ToScene(lightPos.X, Math.Max(ImpactLightMinHeightUnits, lightPos.Y), lightPos.Z));
            colours.Add(_fireLightColour * (1f - age / ImpactLightTicks));
        }
    }

    List<Caster> SelectShadowCasters()
    {
        var candidates = new List<CasterCandidate>();
        foreach (var entity in _session.World.Entities)
        {
            if (!entity.IsAlive) continue;
            var renderPos = RenderPos(entity);
            var screen = _cam.Proj(renderPos.X, renderPos.Y, renderPos.Z);
            candidates.Add(new CasterCandidate(entity.Id, entity.Kind, renderPos.X, renderPos.Y, renderPos.Z, screen.X, screen.Y));
        }
        return ShadowCasters.Select(candidates, _session.World.Hero.Id, RenderTargetWidth, RenderTargetHeight, ShadowReachUnits * Ppu);
    }

    void SetLitEffectParameters(Vector3[] lightPositions, Vector3[] lightColours, int lightCount, Vector3[] casterPositions, Vector3[] casterRadii, int casterCount, int torchCount, float flicker)
    {
        var shader = _litEffect.Parameters;
        shader["Ppu"].SetValue(Ppu);
        shader["Res"].SetValue(new Vector2(RenderTargetWidth, RenderTargetHeight));
        shader["Origin"].SetValue(new Vector2(_cam.Ox, _cam.Oy));
        shader["MapSize"].SetValue(new Vector2(_session.World.Map.Width, _session.World.Map.Depth));
        shader["LightPos"].SetValue(lightPositions);
        shader["LightCol"].SetValue(lightColours);
        shader["LightCount"].SetValue((float)lightCount);
        shader["CharPos"].SetValue(casterPositions);
        shader["CharCount"].SetValue((float)casterCount);
        shader["CharRadius"].SetValue(casterRadii);
        shader["Steps"].SetValue(ShadowMarchSteps);
        shader["TorchCount"]?.SetValue((float)torchCount);
        shader["Flicker"]?.SetValue(Smooth ? flicker : 1f);
        shader["Ambient"].SetValue(new Vector3(_tune[TuneNames.AmbientRed], _tune[TuneNames.AmbientGreen], _tune[TuneNames.AmbientBlue]));
        shader["Atten"].SetValue(_tune[TuneNames.Attenuation]);
        shader["Levels"].SetValue(MathF.Round(_tune[TuneNames.Levels]));
        _tune.Apply(_litEffect);
        shader["Debug"].SetValue(0f);
        // The exporter already grades the characters, so they get neutral saturation and contrast here.
        shader["CharSaturation"]?.SetValue(NeutralCharacterGrade);
        shader["CharContrast"]?.SetValue(NeutralCharacterGrade);
        shader["Saturation"]?.SetValue(SceneSaturation);
        shader["ColourTex"].SetValue(_colour);
        shader["NormalTex"].SetValue(_normal);
        shader["HeightTex"].SetValue(_height);
        shader["TileTex"].SetValue(_wallHeightTexture);
    }

    void DrawLightQuad()
    {
        GraphicsDevice.SetRenderTarget(_lit);
        GraphicsDevice.Clear(Color.Black);
        for (int i = 0; i < LitSamplerCount; i++) GraphicsDevice.SamplerStates[i] = SamplerState.PointClamp;
        GraphicsDevice.BlendState = Options.StressMode && Options.StressLoad > 1 && Options.LoadAdditive ? BlendState.Additive : BlendState.Opaque;
        // Extra passes redraw the same picture: a probe for spare GPU capacity.
        for (int pass = 0; pass < Math.Max(1, Options.StressMode ? Options.StressLoad : 1); pass++)
        {
            _litEffect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad, 0, QuadTriangleCount);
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
            if (TorchesAreOff) break;
            var (groundX, groundZ) = TorchMountPoint(torch);
            var flameBase = _cam.ProjI(groundX, TorchFlameHeightUnits, groundZ);
            int sway = (int)MathF.Round(MathF.Sin(fractionalTick * FlameSwayRate + torchIndex * FlameSwayPhasePerTorch));
            int stretch = (((int)(fractionalTick * FlameStretchRate) + torchIndex) % FlameStretchPeriod == 0) ? 1 : 0;
            _spriteBatch.Draw(_flame, new Rectangle(flameBase.X - _flame.Width / 2 + sway, flameBase.Y - _flame.Height - stretch, _flame.Width, _flame.Height + stretch), Color.White);
            torchIndex++;
        }
    }

    /// <summary>Each fireball: a short ember trail (positions of the last 6 ticks), then the glowing ball with a flicker.</summary>
    void DrawFireballs(float fractionalTick)
    {
        foreach (var fireball in _session.World.Fireballs)
        {
            for (int ticksBack = EmberTrailTicks; ticksBack >= 1; ticksBack--) DrawEmberTrailPuff(fireball, ticksBack);
            var ballPos = FireballPositionAt(fireball, fireball.Age + _cadence.Alpha);
            var ballScreen = _cam.ProjI(ballPos.X, ballPos.Y, ballPos.Z);
            float flicker = Flicker(fractionalTick, FireballFlickerAmplitude, FireballFlickerRate, FireballFlickerSecondAmplitude, FireballFlickerSecondRate);
            int ballSize = (int)MathF.Round(_fireball.Width * flicker);
            _spriteBatch.Draw(_fireball, new Rectangle(ballScreen.X - ballSize / 2, ballScreen.Y - ballSize / 2, ballSize, ballSize), Color.White);
        }
    }

    void DrawEmberTrailPuff(Fireball fireball, int ticksBack)
    {
        float age = Math.Max(0, fireball.Age + _cadence.Alpha - ticksBack);
        var puffPos = FireballPositionAt(fireball, age);
        var puffScreen = _cam.ProjI(puffPos.X, puffPos.Y, puffPos.Z);
        int puffSize = Math.Max(MinTrailGlowSize, (int)MathF.Round(_fireballTrail.Width * (EmberSizeStart - ticksBack * EmberSizeShrinkPerTick))) | 1;
        float fade = EmberFadeStart * (1f - (ticksBack - 1) / (float)EmberTrailTicks);
        _spriteBatch.Draw(_fireballTrail, new Rectangle(puffScreen.X - puffSize / 2, puffScreen.Y - puffSize / 2, puffSize, puffSize), Color.White * fade);
    }

    /// <summary>Each recent impact: an expanding burst, and for its first moments a short bright flash.</summary>
    void DrawImpactBursts()
    {
        foreach (var impact in _session.Impacts)
        {
            float age = _session.World.TickCount + _cadence.Alpha - impact.Tick;
            if (age < 0 || age > ImpactBurstTicks) continue;
            var screen = _cam.ProjI(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
            int burstSize = (int)((BurstSizeBase + age * BurstSizeGrowthPerTick) * _pixelEffectScale * BurstScale) + BurstSizePaddingPx;
            _spriteBatch.Draw(_burst, new Rectangle(screen.X - burstSize / 2, screen.Y - burstSize / 2, burstSize, burstSize), Color.White * (1f - age / ImpactBurstTicks));
            if (age >= ImpactFlashTicks) continue;
            int flashSize = (int)((FlashSizeBase + age * FlashSizeGrowthPerTick) * _pixelEffectScale * BurstScale) + FlashSizePaddingPx;
            _spriteBatch.Draw(_flash, new Rectangle(screen.X - flashSize / 2, screen.Y - flashSize / 2, flashSize, flashSize), Color.White * (1f - age / ImpactFlashTicks));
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

    // The move mark: a ring that appears where a move was accepted, grows and fades over MoveMarkTicks.
    const float MoveMarkTicks = 15f;
    const float MoveMarkStartRadiusUnits = 0.3f;
    const float MoveMarkGrowthUnits = 0.35f;
    static readonly Color _moveMarkColour = new(255, 245, 190);

    // Aim preview, in internal px unless stated.
    const int RingDotSizePx = 1;
    const int ArcDotSizePx = 2;
    const int ArcDotSpacingPx = 6; // the walking (Manhattan) distance between drawn arc dots
    const int CrossOutlineDotSizePx = 4; // the black outline is drawn first with bigger dots
    const int CrossDotSizePx = 2;
    const float InnerSplashRingShare = 0.5f; // the inner landing ring is half the splash radius
    static readonly Color _arcColour = new(255, 235, 150);
    static readonly Color _splashRingColour = new(255, 250, 200);
    static readonly Color _innerSplashRingColour = new(255, 235, 140);
    static readonly Color _wallHitCrossColour = new(255, 40, 40);

    // ---------------- overlay in internal pixels (after Overlays) ----------------

    void PlayOverlay(float fractionalTick)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        float age = fractionalTick - _play.MoveMark.Tick;
        if (age >= 0 && age < MoveMarkTicks)
        {
            var colour = _moveMarkColour * (1f - age / MoveMarkTicks);
            DrawFloorRing(_play.MoveMark.X, _play.MoveMark.Z, MoveMarkStartRadiusUnits + MoveMarkGrowthUnits * age / MoveMarkTicks, colour);
        }
        if (_play.Aiming && _session.World.Hero.IsAlive) DrawAim();
        _spriteBatch.End();
    }

    void DrawDot(int x, int y, int size, Color colour) => _spriteBatch.Draw(_pixel, new Rectangle(x - size / 2, y - size / 2, size, size), colour);

    /// <summary>A ring on the floor: a circle of this radius in world units, seen in the isometric view.</summary>
    void DrawFloorRing(float wx, float wz, float radius, Color colour)
    {
        var centre = _cam.Proj(wx, 0, wz);
        const int dotCount = 32; // enough dots that the ring reads as a smooth ellipse at the largest mark and splash radius
        for (int i = 0; i < dotCount; i++)
        {
            float angle = i * MathF.Tau / dotCount;
            DrawDot((int)MathF.Round(centre.X + MathF.Cos(angle) * radius * Ppu), (int)MathF.Round(centre.Y + MathF.Sin(angle) * radius * Ppu * Camera.Sin30), RingDotSizePx, colour);
        }
    }

    void DrawAim()
    {
        var pick = _play.AimPick;
        Entity? enemy = pick.Kind == PickKind.Enemy ? _session.World.Entities.FirstOrDefault(entity => entity.Id == pick.Id) : null;
        Vec3 target = enemy != null
            ? new Vec3(enemy.Pos.X, enemy.Pos.Y + GameConfig.BansheeAimHeight, enemy.Pos.Z)
            : new Vec3(pick.X, 0f, pick.Z);
        var preview = _session.World.PreviewFireball(target);
        DrawAimArc(target, preview);
        if (preview.Outcome == FireballOutcome.Landed) DrawLandingRings(preview);
        else DrawWallHitCross(preview);
    }

    /// <summary>A dotted arc from the launch point to where the fireball ends (a landing or the wall).</summary>
    void DrawAimArc(Vec3 target, FireballResult preview)
    {
        var heroPos = _session.World.Hero.Pos;
        var from = new Vec3(heroPos.X, GameConfig.FireballLaunchHeight, heroPos.Z);
        float distance = heroPos.GroundDistanceTo(target);
        float apex = GameConfig.FireballApex(distance);
        (int X, int Y) lastDot = (int.MinValue, int.MinValue);
        const int arcSegments = 80; // enough points that the dot spacing rule below, not the segment length, normally decides where dots fall
        for (int i = 0; i <= arcSegments; i++)
        {
            float s = preview.S * i / arcSegments;
            var point = _cam.ProjI(from.X + (target.X - from.X) * s, FireballTrace.HeightAt(from, target, apex, s), from.Z + (target.Z - from.Z) * s);
            if (i != 0 && MathF.Abs(point.X - lastDot.X) + MathF.Abs(point.Y - lastDot.Y) < ArcDotSpacingPx) continue;
            DrawDot(point.X, point.Y, ArcDotSizePx, _arcColour);
            lastDot = point;
        }
    }

    void DrawLandingRings(FireballResult preview)
    {
        DrawFloorRing(preview.Impact.X, preview.Impact.Z, GameConfig.FireballSplash, _splashRingColour);
        DrawFloorRing(preview.Impact.X, preview.Impact.Z, GameConfig.FireballSplash * InnerSplashRingShare, _innerSplashRingColour);
    }

    /// <summary>A red cross with a black outline where the fireball would hit the wall.</summary>
    void DrawWallHitCross(FireballResult preview)
    {
        var centre = _cam.ProjI(preview.Impact.X, preview.Impact.Y, preview.Impact.Z);
        const int crossArm = 5; // dots from the centre along each diagonal
        for (int offset = -crossArm; offset <= crossArm; offset++) DrawCrossDots(centre, offset, CrossOutlineDotSizePx, Color.Black);
        for (int offset = -crossArm; offset <= crossArm; offset++) DrawCrossDots(centre, offset, CrossDotSizePx, _wallHitCrossColour);
    }

    void DrawCrossDots((int X, int Y) centre, int offset, int dotSize, Color colour)
    {
        DrawDot(centre.X + offset, centre.Y + offset, dotSize, colour);
        DrawDot(centre.X + offset, centre.Y - offset, dotSize, colour);
    }

    // ---------------- tune overlay ----------------

    // Tune overlay layout, in px. Text is drawn at scale 2 for the rows and scale 1 for the help lines.
    const int TuneOverlayRowTextScale = 2;
    const int TuneOverlayColumns = 34; // characters across the box
    const int TuneOverlayMarginPx = 4;
    const int TuneOverlayHelpLineHeightPx = PixelFont.H + 1;
    const int TuneOverlayBoxPaddingPx = 8;
    const int TuneOverlayBackdropAlpha = 170; // of 255
    const int TuneOverlaySelectionInsetPx = 2;
    static readonly Color _tuneSelectionColour = new(200, 140, 20, 220);
    static readonly Color _tuneRowColour = new(230, 230, 200);

    void DrawTuneOverlay()
    {
        const int rowHeight = (PixelFont.H + 1) * TuneOverlayRowTextScale;
        var overlay = _tuneController.OverlayText();
        int paramCount = overlay.Rows.Count;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, TuneOverlayColumns * PixelFont.W * TuneOverlayRowTextScale + TuneOverlayBoxPaddingPx, paramCount * rowHeight + overlay.HelpLines.Count * rowHeight + TuneOverlayBoxPaddingPx), new Color(0, 0, 0, TuneOverlayBackdropAlpha));
        for (int line = 0; line < overlay.HelpLines.Count; line++)
        {
            PixelFont.Draw(_spriteBatch, _pixel, overlay.HelpLines[line], TuneOverlayMarginPx, TuneOverlayMarginPx + line * TuneOverlayHelpLineHeightPx, 1, Color.White);
        }
        for (int i = 0; i < paramCount; i++) DrawTuneRow(overlay, i, rowHeight, TuneOverlayRowTextScale);
        _spriteBatch.End();
    }

    void DrawTuneRow(TuneOverlay overlay, int index, int rowHeight, int textScale)
    {
        var row = overlay.Rows[index];
        int y = TuneOverlayMarginPx + overlay.HelpLines.Count * TuneOverlayHelpLineHeightPx + index * rowHeight;
        if (row.IsSelected) _spriteBatch.Draw(_pixel, new Rectangle(TuneOverlaySelectionInsetPx, y - TuneOverlaySelectionInsetPx, TuneOverlayColumns * PixelFont.W * textScale + 2 * TuneOverlaySelectionInsetPx, rowHeight), _tuneSelectionColour);
        PixelFont.Draw(_spriteBatch, _pixel, row.Text, TuneOverlayMarginPx, y, textScale, row.IsSelected ? Color.White : _tuneRowColour);
    }
}
