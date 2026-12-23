using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client;

/// <summary>
/// Milestone 3: the lit room. Colour, normal and height are drawn in separate passes into low-res targets
/// (no multiple render targets on Android), a light pass shades them, glows are added, and the result is
/// scaled up by a whole number with point sampling. Reads state from Core; holds no game rules.
/// </summary>
public sealed partial class LookGame : Microsoft.Xna.Framework.Game
{
    static int InternalHeight => Options.InternalHeight;

    readonly string? _shotPrefix;
    readonly bool _debugPasses;
    SpriteBatch _spriteBatch = null!;
    Effect _spriteEffect = null!;
    Effect _litEffect = null!;
    Sheets _sheets = null!;
    RenderTarget2D _colour = null!;
    RenderTarget2D _normal = null!;
    RenderTarget2D _height = null!;
    RenderTarget2D _lit = null!;
    Texture2D _wallHeightTexture = null!;
    Texture2D _fireball = null!;
    Texture2D _fireballTrail = null!;
    Texture2D _flame = null!;
    Texture2D _burst = null!;
    Texture2D _flash = null!;
    Texture2D _pixel = null!;
    int _internalWidth = 256;
    int _scale = 4;
    readonly Camera _cam = new();
    Hud _hud = null!;
    /// <summary>Pixels per world unit; the sprite JSON sets it, and the camera holds it.</summary>
    float Ppu => _cam.Ppu;
    // Scales effects whose size is given in pixels (glows, flames) to the sprite scale.
    float _pixelEffectScale = 14f / 40f;

    World _world = null!;
    Anim _anim = null!;
    readonly List<Impact> _impacts = new();
    double _tickAccumulatorSeconds;
    bool _drawn;
    int _shotIndex;
    float _alpha;
    // Smooth presentation (live demo and the jitter trace): interpolated entity positions, a float smoothed camera and the
    // torch flicker applied after the brightness quantisation. Screenshot and tune modes keep the old look (pixel-identical).
    bool Smooth => !Options.LegacyLook && ((_shotPrefix == null && !Options.TuneMode) || Options.JitterTrace != null);
    // Sub-pixel camera: in the smooth modes the targets have a 1 px margin on every side; the scene is drawn with the whole-pixel
    // origin as before and Present shifts the picture by the remainder, rounded to whole PHYSICAL pixels (0..scale/2), so every
    // internal pixel stays scale px wide and crisp. Screenshot and tune modes have no margin and no shift.
    int Margin => Smooth ? 1 : 0;
    int RenderTargetWidth => _internalWidth + 2 * Margin;
    int RenderTargetHeight => InternalHeight + 2 * Margin;
    /// <summary>The hero's offset from where the camera would hold him, in internal px (0 = locked on him; the enemy lean shows here too).</summary>
    (float X, float Y) HeroLag()
    {
        var heroPos = RenderPos(_world.Hero);
        return _cam.Lag(heroPos.X, heroPos.Z);
    }
    int _shadowCasterCount;    // casters sent to the shader this frame
    readonly Dictionary<int, Vec3> _prevPos = new();
    float _frameSeconds = 1f / 60f;

    readonly record struct Impact(Vector3 WorldPos, int Tick, bool IsWall);

    readonly record struct Torch(int TileX, int TileZ, Vector2 FaceDir); // FaceDir: map direction the torch faces

    static readonly Torch[] NoTorches = Array.Empty<Torch>();
    static Torch[] TorchesOf(LoadedMap map) => map.Objects
        .Where(o => o.Type == MapObjectTypes.Torch)
        .Select(TorchOf)
        .ToArray();

    static Torch TorchOf(MapObject torchObject)
    {
        var direction = torchObject.Facing.Direction();
        return new Torch((int)MathF.Floor(torchObject.Pos.X), (int)MathF.Floor(torchObject.Pos.Z), new Vector2(direction.X, direction.Z));
    }
    readonly LoadedMap _loadedMap;
    readonly Torch[] _torches;
    Torch[] ActiveTorches => Options.StressMode ? NoTorches : _torches;
    // lighting: light = ambient + sum(colour * max(0, n.l) / (1 + Atten * d^2) * shadow), then stepped to Levels
    static readonly Vector3 _torchLightColour = new(3.2f, 1.6f, 0.65f);
    static readonly Vector3 _fireLightColour = new(4.0f, 1.7f, 0.5f);
    KeyboardState _keyboard;
    KeyboardState _keyboardPrev;
    static int[] ShotTicks => Options.ShotTickOverride ?? FixedScene.ShotTicks;

    public LookGame(string? shotPrefix = null, bool debugPasses = false)
    {
        _shotPrefix = shotPrefix;
        _debugPasses = debugPasses;
        _loadedMap = Rooms.Load(Options.MapFile ?? (UseFixedScene ? Rooms.ScreenshotMap : Rooms.LiveMap));
        _torches = TorchesOf(_loadedMap);
        // Screenshots keep the old 1024-wide window (reference images). A live desktop window gets the phone's shape (2340 x 1080
        // = 390 internal px wide at height 176), so it shows the same amount of room as the phone and not a narrower, more zoomed view.
        int windowHeight = InternalHeight * Math.Max(1, (int)MathF.Round(704f / InternalHeight));
        int windowWidth = shotPrefix != null ? 1024 : (int)(390f * InternalHeight / 176f) * (windowHeight / InternalHeight);
        // The manager registers itself with the game; nothing else needs to read it.
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Options.WindowSize?.X ?? windowWidth,
            PreferredBackBufferHeight = Options.WindowSize?.Y ?? windowHeight,
        };
        IsMouseVisible = true; // desktop: draw the pointer (Android ignores it)
        IsFixedTimeStep = shotPrefix == null;
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _spriteEffect = Content.Load<Effect>("Sprite");
        _litEffect = Content.Load<Effect>("Lit");
        _sheets = new Sheets(Content);
        _cam.Ppu = _sheets.Ppu;
        _pixelEffectScale = Ppu / 40f;
        _world = NewWorld();
        _anim = new Anim(_sheets);
        if (Options.TuneMode) IsFixedTimeStep = true;

        CreateHeightTexture();
        CreateGlowTextures();
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        CreateTargets();
        _hud = new Hud(_spriteBatch, _pixel);
        InitPlay();
        ApplyTuneOptions();
        if (Options.TuneMode && Options.TuneStartTick > 0) SetTick(Options.TuneStartTick);
    }

    /// <summary>One red texel per map tile holding the wall height (0..4 units over 0..255); the light shader samples it for shadows.</summary>
    void CreateHeightTexture()
    {
        var map = _world.Map;
        _wallHeightTexture = new Texture2D(GraphicsDevice, map.Width, map.Depth);
        var texels = new Color[map.Width * map.Depth];
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                texels[z * map.Width + x] = new Color((byte)Math.Min(255, map.HeightAt(x, z) / 4f * 255f + 0.5f), 0, 0);
            }
        }
        _wallHeightTexture.SetData(texels);
    }

    void CreateGlowTextures()
    {
        _fireball = Glow.Blob(GraphicsDevice, FireballSize, new[] { new Color(255, 250, 210, 255), new Color(255, 205, 80, 255), new Color(255, 125, 25, 255), new Color(190, 45, 10, 255) });
        _fireballTrail = Glow.Blob(GraphicsDevice, Math.Max(3, FireballSize * 3 / 4) | 1, new[] { new Color(255, 190, 70, 255), new Color(230, 100, 25, 255), new Color(140, 40, 10, 255) });
        _flash = Glow.Blob(GraphicsDevice, 33, new[] { new Color(255, 255, 235, 255), new Color(255, 230, 140, 220), new Color(255, 170, 60, 140) });
        _burst = Glow.Blob(GraphicsDevice, BurstSize, new[] { new Color(255, 230, 150, 200), new Color(255, 160, 50, 120), new Color(200, 80, 20, 70) });
        _flame = Glow.Flame(GraphicsDevice, _pixelEffectScale);
    }

    /// <summary>Applies --tune-values (the last values line of a file) and then --tune-set, so a set overrides the file.</summary>
    void ApplyTuneOptions()
    {
        if (Options.TuneSet == "file" && Options.TuneValues == null)
        {
            Options.TuneValues = TuneLogPath;
            Options.TuneSet = null;
        }
        if (Options.TuneValues != null && File.Exists(Options.TuneValues)) ApplyTuneValuesFile(Options.TuneValues);
        if (Options.TuneSet != null) ApplyTuneSet(Options.TuneSet);
    }

    void ApplyTuneValuesFile(string path)
    {
        var lastValuesLine = File.ReadAllLines(path).LastOrDefault(IsTuneValuesLine);
        if (lastValuesLine == null) return;
        foreach (var pair in lastValuesLine.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var nameAndValue = pair.Split('=');
            if (nameAndValue.Length != 2) continue;
            SetTuneParam(nameAndValue[0], nameAndValue[1]);
        }
    }

    static bool IsTuneValuesLine(string line) => line.Trim().Length > 0 && !line.TrimStart().StartsWith("#");

    void ApplyTuneSet(string tuneSet)
    {
        foreach (var pair in tuneSet.Split(','))
        {
            var nameAndValue = pair.Split('=');
            // The value is read only for a known name, so an unknown name is skipped (the milestone 2 parsers replace this).
            foreach (var param in _tune.All)
            {
                if (param.Name != nameAndValue[0]) continue;
                param.Value = float.Parse(nameAndValue[1], System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }

    void SetTuneParam(string name, string value)
    {
        foreach (var param in _tune.All)
        {
            if (param.Name != name) continue;
            param.Value = float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    // The glow sizes scale with the sprite scale; |1 keeps them odd so they have a centre pixel.
    int FireballSize => Math.Max(5, (int)MathF.Round(28 * _pixelEffectScale)) | 1; // about 10 px at 22 px characters
    int BurstSize => Math.Max(9, (int)MathF.Round(25 * _pixelEffectScale * 1.4f)) | 1;

    void CreateTargets()
    {
        int backBufferWidth = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int backBufferHeight = GraphicsDevice.PresentationParameters.BackBufferHeight;
        _scale = Math.Max(1, backBufferHeight / InternalHeight);
        _internalWidth = Math.Max(64, backBufferWidth / _scale);
        _colour?.Dispose();
        _normal?.Dispose();
        _height?.Dispose();
        _lit?.Dispose();
        _cam.Configure(_cam.Ppu, _internalWidth, InternalHeight, _scale, Margin);
        _colour = NewTarget();
        _normal = NewTarget();
        _height = NewTarget();
        _lit = NewTarget();
    }

    RenderTarget2D NewTarget() => new(GraphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);

    // ---------------- simulation ----------------

    void StepWorld()
    {
        SubmitCommandsForThisTick();
        _prevPos.Clear();
        _ticksSinceFrame++;
        foreach (var entity in _world.Entities) _prevPos[entity.Id] = entity.Pos;
        _world.Tick();
        foreach (var worldEvent in _world.DrainEvents()) HandleWorldEvent(worldEvent);
        _impacts.RemoveAll(impact => _world.TickCount - impact.Tick > 10);
    }

    void SubmitCommandsForThisTick()
    {
        if (!UseFixedScene)
        {
            PlayTick();
            return;
        }
        foreach (var command in FixedScene.CommandsAt(_world.TickCount)) _world.Submit(command);
    }

    void HandleWorldEvent(WorldEvent worldEvent)
    {
        _anim.OnEvent(worldEvent);
        if (Playing) PlayEvent(worldEvent);
        if (_shotPrefix != null) Console.WriteLine($"EVENT t={worldEvent.Tick} {worldEvent.Kind} e={worldEvent.EntityId} amount={worldEvent.Amount} pos=({worldEvent.Pos.X:F1},{worldEvent.Pos.Y:F1},{worldEvent.Pos.Z:F1})");
        if (worldEvent.Kind is not (EventKind.FireballLanded or EventKind.FireballHitWall)) return;
        var impactPos = new Vector3(worldEvent.Pos.X, worldEvent.Pos.Y, worldEvent.Pos.Z);
        _impacts.Add(new Impact(impactPos, worldEvent.Tick, worldEvent.Kind == EventKind.FireballHitWall));
    }

    protected override void Update(GameTime gameTime)
    {
        if (Options.TuneMode) UpdateTune(gameTime);
        else if (_shotPrefix != null) UpdateScreenshot();
        else UpdateLive(gameTime);
        base.Update(gameTime);
    }

    void UpdateScreenshot()
    {
        if (Options.JitterTrace != null)
        {
            UpdateJitterTrace();
            return;
        }
        // One tick per drawn frame; the first frame shows tick 0.
        if (_drawn)
        {
            StepWorld();
            _drawn = false;
        }
        _alpha = 0;
    }

    /// <summary>Two display frames per tick, like a 60 Hz window on a 30 Hz Core.</summary>
    void UpdateJitterTrace()
    {
        if (_drawn)
        {
            _traceFrame++;
            if (_traceFrame % 2 == 0) StepWorld();
            _drawn = false;
        }
        _alpha = (_traceFrame % 2) * 0.5f;
    }

    // Frames updated in live mode with logging on; the ACTIVE line prints on every 60th.
    int _liveLogFrames;

    void LogActiveEvery60thFrame()
    {
        bool isDue = _liveLogFrames % 60 == 0;
        _liveLogFrames++;
        if (isDue) Console.WriteLine($"ACTIVE {IsActive} touches {TouchPanel.GetState().Count} mouse {Mouse.GetState().LeftButton}");
    }

    void UpdateLive(GameTime gameTime)
    {
        // Pause the demo while the window is not in focus (it also stops burning CPU on a shared laptop).
        if (Options.LogCommands) LogActiveEvery60thFrame();
        if (!IsActive)
        {
            if (Playing) CancelPointer();
            _alpha = (float)(_tickAccumulatorSeconds / GameConfig.TickSeconds);
            return;
        }
        // R restarts the demo from tick 0 (live demo only): a fresh World from the same setup.
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        if (WasPressed(Keys.R)) RestartPlay();
        if (Playing && !Options.StressMode) PollPointer();
        _tickAccumulatorSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        long tickStart = System.Diagnostics.Stopwatch.GetTimestamp();
        while (_tickAccumulatorSeconds >= GameConfig.TickSeconds)
        {
            StepWorld();
            _tickAccumulatorSeconds -= GameConfig.TickSeconds;
        }
        _tickMsSinceFrame += (System.Diagnostics.Stopwatch.GetTimestamp() - tickStart) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        _alpha = (float)(_tickAccumulatorSeconds / GameConfig.TickSeconds);
    }

    // ---------------- projection ----------------

    static Vector3 ToScene(float wx, float y, float wz)
    {
        var scenePos = Camera.ToScene(wx, y, wz);
        return new Vector3(scenePos.X, scenePos.Y, scenePos.Z);
    }

    /// <summary>Where an entity is drawn: between its previous and current tick position in the smooth modes, else its tick position.</summary>
    Vec3 RenderPos(Entity entity)
    {
        if (!Smooth || !_prevPos.TryGetValue(entity.Id, out var previous)) return entity.Pos;
        var current = entity.Pos;
        float dx = current.X - previous.X;
        float dz = current.Z - previous.Z;
        if (dx * dx + dz * dz > 4f) return current; // a jump (teleport), not a walk
        return new Vec3(previous.X + dx * _alpha, previous.Y + (current.Y - previous.Y) * _alpha, previous.Z + dz * _alpha);
    }

    void PlaceCamera()
    {
        var (focusX, focusZ) = Smooth ? SmoothCameraFocus() : LegacyCameraFocus();
        _cam.Place(focusX, focusZ, Smooth && !Options.NoSubpixel);
    }

    /// <summary>The old look: the midpoint between the hero and the first banshee, or the --focus override.</summary>
    (float X, float Z) LegacyCameraFocus()
    {
        if (Options.FocusOverride.HasValue) return (Options.FocusOverride.Value.X, Options.FocusOverride.Value.Y);
        var hero = _world.Hero.Pos;
        Vec3 other = hero;
        foreach (var entity in _world.Entities)
        {
            if (entity.Kind != EntityKind.Banshee) continue;
            other = entity.Pos;
            break;
        }
        return ((hero.X + other.X) / 2, (hero.Z + other.Z) / 2);
    }

    /// <summary>
    /// Locked on the interpolated hero position (no smoothing: the entities already move smoothly, and an eased camera only
    /// lags behind him and creeps after he stops). Leaning towards a banshee uses a weight that eases only when she appears or dies.
    /// </summary>
    (float X, float Z) SmoothCameraFocus()
    {
        var heroPos = RenderPos(_world.Hero);
        bool bansheeAlive = false;
        Entity? banshee = null;
        foreach (var entity in _world.Entities)
        {
            if (entity.Kind != EntityKind.Banshee) continue;
            banshee = entity;
            bansheeAlive = entity.IsAlive;
            break;
        }
        var leanTarget = banshee != null ? RenderPos(banshee) : heroPos;
        (float, float)? focusOverride = Options.FocusOverride.HasValue ? (Options.FocusOverride.Value.X, Options.FocusOverride.Value.Y) : null;
        return _cam.SmoothFocus(heroPos.X, heroPos.Z, banshee != null, bansheeAlive, leanTarget.X, leanTarget.Z, _frameSeconds, Options.EnemyBias, Options.CamTau, focusOverride);
    }

    protected override void Draw(GameTime gameTime)
    {
        var presentation = GraphicsDevice.PresentationParameters;
        if (presentation.BackBufferHeight / InternalHeight != _scale || presentation.BackBufferWidth / _scale != _internalWidth) CreateTargets();
        _drawn = true;
        long drawStart = System.Diagnostics.Stopwatch.GetTimestamp();
        _frameSeconds = Options.JitterTrace != null ? 1f / 60f : Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, 1f / 240f, 0.1f);
        float fractionalTick = _world.TickCount + _alpha;
        PlaceCamera();
        RecordFrame(drawStart);
        BuildSceneTimed(fractionalTick);
        DrawLitScene(fractionalTick);
        PresentToBackBuffer(presentation);
        if (_frameStats != null || Options.StressMode) _lastDrawMs = (System.Diagnostics.Stopwatch.GetTimestamp() - drawStart) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (Options.TuneMode)
        {
            DrawTuneFrame(gameTime);
            return;
        }
        if (Options.JitterTrace != null)
        {
            RecordJitterFrame(gameTime);
            return;
        }
        SaveReferenceShotIfDue();
        base.Draw(gameTime);
    }

    void BuildSceneTimed(float fractionalTick)
    {
        long sceneStart = System.Diagnostics.Stopwatch.GetTimestamp();
        BuildScene(fractionalTick);
        _sceneMs = (System.Diagnostics.Stopwatch.GetTimestamp() - sceneStart) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (Playing) BuildHitBoxes();
    }

    /// <summary>Colour, normal and height passes, the light pass, then the glows and the aim overlay, all in the low-res targets.</summary>
    void DrawLitScene(float fractionalTick)
    {
        DrawPass(_colour, "Colour", 0);
        DrawPass(_normal, "Normal", 1);
        DrawPass(_height, "Height", 2);
        LightPass(fractionalTick);
        GraphicsDevice.SetRenderTarget(_lit);
        Overlays(fractionalTick);
        if (Playing) PlayOverlay(fractionalTick);
    }

    void PresentToBackBuffer(PresentationParameters presentation)
    {
        Present(null, presentation.BackBufferWidth, presentation.BackBufferHeight);
        if (Playing) _hud.Draw(presentation.BackBufferWidth, presentation.BackBufferHeight, _world, HeroDead, ChestBanner);
        if (Options.ShowFps && _fpsText.Length > 0) DrawFps(presentation.BackBufferWidth);
    }

    /// <summary>Tune mode: count frames, take a shot on request (S key) or automatically on frame 3 (--tune-shot), then draw the overlay.</summary>
    void DrawTuneFrame(GameTime gameTime)
    {
        _tuneFrames++;
        bool autoShot = Options.TuneAutoShot != null && _tuneFrames == 3;
        if (_shotRequested || autoShot)
        {
            _shotRequested = false;
            SaveTuneShot(autoShot);
        }
        DrawTuneOverlay();
        base.Draw(gameTime);
    }

    void SaveTuneShot(bool autoShot)
    {
        int shotWidth = _internalWidth * _scale;
        int shotHeight = InternalHeight * _scale;
        using (var shotTarget = new RenderTarget2D(GraphicsDevice, shotWidth, shotHeight, false, SurfaceFormat.Color, DepthFormat.None))
        {
            Present(shotTarget, shotWidth, shotHeight);
            string path = autoShot ? Options.TuneAutoShot! : NextFreeTuneShotPath();
            Save(shotTarget, path);
            ReportShot(path);
            if (autoShot) SaveTuneOverlayShot(shotTarget, path);
        }
        GraphicsDevice.SetRenderTarget(null);
        if (autoShot) Exit();
    }

    /// <summary>Trial aid: the tune overlay as drawn, saved beside the auto shot.</summary>
    void SaveTuneOverlayShot(RenderTarget2D shotTarget, string shotPath)
    {
        GraphicsDevice.SetRenderTarget(shotTarget);
        DrawTuneOverlay();
        string overlayPath = shotPath.Replace(".png", "-overlay.png");
        Save(shotTarget, overlayPath);
        ReportShot(overlayPath);
    }

    string NextFreeTuneShotPath()
    {
        string path;
        do
        {
            path = $"screenshots/m3p/tune-{++_tuneShotCount}.png";
        }
        while (File.Exists(path));
        return path;
    }

    /// <summary>Screenshot mode: when the clock reaches the next requested tick, save the frame (and the passes) and move on; exit after the last.</summary>
    void SaveReferenceShotIfDue()
    {
        if (_shotPrefix == null) return;
        if (_shotIndex >= ShotTicks.Length) return;
        if (ShotClock != ShotTicks[_shotIndex]) return;
        int shotWidth = _internalWidth * _scale;
        int shotHeight = InternalHeight * _scale;
        using (var shotTarget = new RenderTarget2D(GraphicsDevice, shotWidth, shotHeight, false, SurfaceFormat.Color, DepthFormat.None))
        {
            Present(shotTarget, shotWidth, shotHeight);
            if (Playing) _hud.Draw(shotWidth, shotHeight, _world, HeroDead, ChestBanner);
            string shotPath = $"{_shotPrefix}-t{ShotClock:D3}.png";
            Save(shotTarget, shotPath);
            ReportShot(shotPath);
            if (_debugPasses) SaveDebugPasses();
        }
        GraphicsDevice.SetRenderTarget(null);
        _shotIndex++;
        if (_shotIndex >= ShotTicks.Length) Exit();
    }

    void SaveDebugPasses()
    {
        SavePass(_colour, "colour");
        SavePass(_normal, "normal");
        SavePass(_height, "height");
    }

    void SavePass(RenderTarget2D pass, string passName)
    {
        string path = $"{_shotPrefix}-t{ShotClock:D3}-{passName}.png";
        Save(pass, path);
        ReportShot(path);
    }
}
