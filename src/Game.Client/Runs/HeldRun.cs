using Game.Core.Combat;
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Diagnostics.Stress;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;
using Game.Core.Heroes;
using Microsoft.Xna.Framework;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Menu;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Scene;

namespace Game.Client.Runs;

/// <summary>
/// A game that stands still until its driver asks: each frame carries out one <see cref="HeldStep"/> (nothing by default), so whoever drives
/// it may think for as long as it likes. Drive it with <see cref="Microsoft.Xna.Framework.Game.RunOneFrame"/>: <see cref="Ask"/>, run a frame,
/// then read <see cref="Facts"/> and <see cref="Picture"/>. It looks and picks as live play does, at tick positions
/// (alpha 0) unless a step asks for a point between two ticks.
/// </summary>
/// <param name="isPlayed">Run it as a player's game: it opens on the start screen, where the steps' pointer is the finger, and goes from level to level.</param>
public sealed class HeldRun(bool isPlayed = false) : RunMode
{
    RunParts _parts = null!; // set by Start
    HeldStep _step;
    bool _betweenTicks; // the last frame was drawn off a tick
    bool _isLastStepDone; // a level change draws no frame of the level, so the step is not cleared then
    StartScreen? _startScreen; // only while it is up
    readonly List<PointerOutcome> _pointerOutcomes = new();

    public override bool IsPlayed => isPlayed;

    /// <summary>The buttons of the start screen now up; none when a level is running.</summary>
    public IReadOnlyList<StartButton> VisibleStartButtons => _startScreen?.Buttons ?? [];

    /// <summary>How many levels have begun, a reload of the same one included.</summary>
    public int LevelsStarted { get; private set; }

    /// <summary>The commands the last frame's pointer gave the world, each with its answer.</summary>
    public IReadOnlyList<PointerOutcome> PointerOutcomes => _pointerOutcomes;

    /// <summary>What happened in the world on the last frame's tick; none where the frame stepped no tick.</summary>
    public IReadOnlyList<WorldEvent> LastTickEvents { get; private set; } = [];

    /// <summary>The world being played, to be read only.</summary>
    public World World => _parts.Session.World;

    /// <summary>The screen pixel where a point of the floor is drawn in the last frame.</summary>
    public (int X, int Y) FloorPointScreenPixel(Vec3 point)
    {
        var (width, height) = ScreenSize;
        var (x, y) = _parts.Camera.WorldToScreen(point.X, 0f, point.Z, width, height);
        return ((int)x, (int)y);
    }

    public override bool UsesFixedScene => false;

    public override bool Offscreen => true;

    /// <summary>The frame saved by the last step that asked for one; null before any did.</summary>
    public HeldPicture? Picture { get; private set; }

    /// <summary>What the last looked-at frame put on screen; null before any was.</summary>
    public DrawnFrame? Drawn { get; private set; }

    public string MapName => _parts.Level.FileName;

    /// <summary>A hash of the parsed map, so that a run is not replayed on a changed one.</summary>
    public ulong MapHash => _parts.Level.ContentHash();

    /// <summary>The balance the run is played with.</summary>
    public Balance Balance => _parts.Session.World.Balance;

    /// <summary>The state the hero had when the run began, as <see cref="HeroStateJson"/> writes it.</summary>
    public string HeroAtStart { get; private set; } = null!; // set by Start

    /// <summary>The seed of the run's world.</summary>
    public ulong Seed => _parts.Session.World.Seed;

    /// <summary>What a result of this run is recorded as having run on: the map and its contents, the balance, difficulty and seed, and the lights and enemies.</summary>
    public string RanOn => $"{_parts.Level.Keys()} {StressInfo.RunKeys(_parts.Session.World)} lights={_parts.Level.Torches.Count} enemies={_parts.Session.World.EnemyCount}";

    /// <summary>The screen the pointer is on and the pictures are of, in pixels.</summary>
    public (int Width, int Height) ScreenSize => (_parts.Targets.InternalWidth * _parts.Targets.Scale, _parts.InternalHeightPx * _parts.Targets.Scale);

    /// <summary>Names what the next frame does. A step not yet carried out would be lost, so asking twice throws.</summary>
    public void Ask(HeldStep step)
    {
        if (_step != default && !_isLastStepDone) throw new System.InvalidOperationException("the last step has not been run yet");
        _step = step;
        _isLastStepDone = false;
        LastTickEvents = [];
    }

    public HeldFacts Facts()
    {
        var session = _parts.Session;
        var world = session.World;
        var hero = world.Hero;
        var control = world.HeroControl;
        return new HeldFacts(session.ShotClock, world.StateHash(), world.Outcome, hero.Hp, control.Cooldown, control.Order, control.OrderTargetId?.Value, control.Weapon,
            Enum.GetValues<WeaponKind>().Where(control.Carries).ToArray(), hero.Loadout.TorchLit, Things());
    }

    /// <summary>
    /// A frame drawn between two ticks leaves the camera, the hit boxes and the see-through walls there, and picking reads all three: put
    /// them back at the tick before anything is done, so that a playback with such frames picks what the run without them picked.
    /// </summary>
    void LookAtTheTick()
    {
        var world = _parts.Session.World;
        _parts.Camera.Follow(world.Hero, world.Entities, entity => _parts.Session.RenderPos(entity, 0f), 0f);
        _parts.DrawList.Build(world.TickCount, 0f);
        _parts.Commands.SceneBuilt();
        _betweenTicks = false;
    }

    /// <summary>The floor under a screen pixel as a tap there would pick it in the last frame; null where it picks a wall instead.</summary>
    public Vec3? FloorPointAtPixel(int x, int y)
    {
        var (width, height) = ScreenSize;
        var map = _parts.Session.World.Map;
        var (floorX, floorZ, isWall) = _parts.Camera.ScreenToWorld(x, y, width, height,
            (tileX, tileZ) => map.InBounds(tileX, tileZ) && !_parts.DrawList.SeeThrough.Contains(tileX, tileZ) ? map.HeightAt(tileX, tileZ) : 0f, SceneMetrics.MaxWallHeightUnits);
        return isWall ? null : new Vec3(floorX, 0f, floorZ);
    }

    internal override void Start(RunParts parts)
    {
        _parts = parts;
        _step = default;
        _betweenTicks = false;
        _startScreen = null;
        _pointerOutcomes.Clear();
        LevelsStarted++;
        HeroAtStart = HeroStateJson.Format(parts.Session.World.HeroState());
    }

    internal override void ApplyFrameInputToStartMenu(StartScreen startScreen, bool isActive)
    {
        _startScreen = startScreen;
        var step = _step;
        _step = default;
        if (step.Look) Picture = startScreen.CapturePicture(); // before the pointer, so of the screen it will press
        if (step.Pointer.HasValue) startScreen.Press(step.Pointer.Value.Phase, step.Pointer.Value.X, step.Pointer.Value.Y);
    }

    /// <summary>As a finger's is while the loading screen is up.</summary>
    internal override void DiscardInputOnLevelChange() => _step = default;

    internal override void ReceivePointerCommandResult(Command command, CommandResult result) => _pointerOutcomes.Add(new PointerOutcome(command, result));

    internal override float FrameSeconds(GameTime gameTime) => _step.Still ? 0f : GameConfig.TickSeconds;

    internal override void SceneBuilt()
    {
        if (_step.Omit.HasValue) _parts.DrawList.Omit(_step.Omit.Value);
        if (_step.OmitWalls) _parts.DrawList.OmitWalls();
    }

    internal override void Update(GameTime gameTime, bool isActive)
    {
        _isLastStepDone = true;
        _pointerOutcomes.Clear();
        _parts.Cadence.Held(_step.Alpha);
        if (_betweenTicks && (_step.Advance || _step.Pointer.HasValue || _step.Key.HasValue)) LookAtTheTick();
        if (_step.Key == HeldKey.Restart) _parts.Restart();
        if (_step.Key == HeldKey.Torch) _parts.Commands.PressTorchKey();
        if (_step.Pointer.HasValue) _parts.Commands.Press(_step.Pointer.Value.Phase, _step.Pointer.Value.X, _step.Pointer.Value.Y);
        if (!_step.Advance) return;
        _parts.StepWorld();
        LastTickEvents = _parts.Session.StepEvents.ToArray();
    }

    internal override void AfterPresent()
    {
        var step = _step;
        _step = default;
        _betweenTicks = step.Alpha != 0f;
        if (step.PicturePath == null && !step.Look) return;
        using var target = _parts.Targets.BeginShot();
        target.Present();
        _parts.Commands.DrawHud(target.Width, target.Height);
        if (step.PicturePath != null) target.Save(step.PicturePath);
        Picture = new HeldPicture(target.Width, target.Height, target.ReadPixels());
        Drawn = DrawnBy(step);
    }

    DrawnFrame DrawnBy(HeldStep step)
    {
        var session = _parts.Session;
        var camera = _parts.Camera;
        var characters = new List<DrawnCharacter>();
        foreach (var item in _parts.DrawList.StandingItems)
        {
            if (!item.IsCharacter) continue;
            var sheet = item.Frame.Sheet;
            var entity = session.World.Entities.First(candidate => candidate.Id == item.EntityId);
            var (animation, loops) = _parts.Sheets.AnimationOf(sheet);
            characters.Add(new DrawnCharacter(entity.Id.Value, entity.Kind, entity.IsAlive, animation, sheet.FrameAt(item.Frame.Source.X, item.Frame.Source.Y), sheet.Frames,
                loops, item.TopLeft.X + item.Frame.AnchorX, item.TopLeft.Y + item.Frame.AnchorY, item.Ground));
        }
        IReadOnlyList<WorldEvent> events = step.Advance ? session.StepEvents.ToArray() : [];
        return new DrawnFrame(session.ShotClock, session.World.TickCount, step.Alpha, camera.EffOx - camera.Margin, camera.EffOy - camera.Margin,
            camera.Ppu, _parts.Sheets.Fps, characters, events);
    }

    List<HeldThing> Things()
    {
        var things = new List<HeldThing>();
        var (width, height) = ScreenSize;
        var camera = _parts.Camera;
        float pixelsPerUnit = camera.Ppu * camera.ViewOn(width, height).Scale;
        foreach (var entity in _parts.Session.World.Entities)
        {
            if (!entity.IsEnemy && !entity.LooksLikeChest) continue;
            bool enemy = entity.IsEnemy;
            var position = enemy ? _parts.Session.RenderPos(entity, 0f) : entity.Pos;
            var look = enemy ? CharacterLooks.Of(entity.Kind) : null;
            float centreHeight = look?.BodyHalfHeightUnits ?? ChestShape.CentreHeightUnits;
            var (x, y) = camera.WorldToScreen(position.X, position.Y + centreHeight, position.Z, width, height);
            float radius = (look?.BodyHalfWidthUnits ?? ChestShape.HalfWidthUnits) * pixelsPerUnit;
            // Up is foreshortened by the camera's 30 degrees, as in the body the taps are picked against.
            float halfHeight = centreHeight * Camera.Cos30 * pixelsPerUnit;
            things.Add(new HeldThing(entity.Id.Value, entity.LooksLikeChest ? EntityKind.Chest : entity.Kind, entity.Hp, entity.IsAlive, entity.IsOpened, x, y, radius, halfHeight));
        }
        return things;
    }
}
