using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Game.Client.Input;
using Game.Client.Rendering;

namespace Game.Client.Runs;

/// <summary>
/// A game that stands still until its driver asks: each frame carries out one <see cref="HeldStep"/> (nothing by default), so whoever drives
/// it may think for as long as it likes. Drive it with <see cref="Microsoft.Xna.Framework.Game.RunOneFrame"/>: <see cref="Ask"/>, run a frame,
/// then read <see cref="Facts"/> and <see cref="Picture"/>. It looks and picks as live play does, at tick positions (alpha 0).
/// </summary>
public sealed class HeldRun : RunMode
{
    RunParts _parts = null!; // set by Start
    HeldStep _step;

    public override bool UsesFixedScene => false;

    public override bool Offscreen => true;

    /// <summary>The frame saved by the last step that asked for one; null before any did.</summary>
    public HeldPicture? Picture { get; private set; }

    public string MapName => _parts.Level.FileName;

    /// <summary>A hash of the parsed map, so that a run is not replayed on a changed one.</summary>
    public ulong MapHash => _parts.Level.ContentHash();

    /// <summary>The screen the pointer is on and the pictures are of, in pixels.</summary>
    public (int Width, int Height) ScreenSize => (_parts.Painter.InternalWidth * _parts.Painter.Scale, _parts.InternalHeightPx * _parts.Painter.Scale);

    /// <summary>Names what the next frame does. A step not yet carried out would be lost, so asking twice throws.</summary>
    public void Ask(HeldStep step)
    {
        if (_step != default) throw new System.InvalidOperationException("the last step has not been run yet");
        _step = step;
    }

    public HeldFacts Facts()
    {
        var session = _parts.Session;
        var world = session.World;
        var hero = world.Hero;
        var control = world.HeroControl;
        return new HeldFacts(session.ShotClock, world.StateHash(), hero.IsAlive, hero.Hp, control.Order, control.OrderTargetId, control.Weapon, hero.Loadout.TorchLit, Things());
    }

    internal override void Start(RunParts parts) => _parts = parts;

    internal override float FrameSeconds(GameTime gameTime) => GameConfig.TickSeconds;

    internal override void Update(GameTime gameTime, bool isActive)
    {
        if (_step.Key == HeldKey.Restart) _parts.Restart();
        if (_step.Key == HeldKey.Torch) _parts.Commands.PressTorchKey();
        if (_step.Pointer.HasValue) _parts.Commands.Press(_step.Pointer.Value.Phase, _step.Pointer.Value.X, _step.Pointer.Value.Y);
        if (_step.Advance) _parts.StepWorld();
    }

    internal override void AfterPresent()
    {
        string? path = _step.PicturePath;
        _step = default;
        if (path == null) return;
        using var target = _parts.Painter.BeginShot();
        target.Present();
        _parts.Commands.DrawHud(target.Width, target.Height);
        target.Save(path);
        Picture = new HeldPicture(target.Width, target.Height, target.ReadPixels());
    }

    List<HeldThing> Things()
    {
        var things = new List<HeldThing>();
        var (width, height) = ScreenSize;
        var camera = _parts.Camera;
        float pixelsPerUnit = camera.Ppu * camera.ViewOn(width, height).Scale;
        foreach (var entity in _parts.Session.World.Entities)
        {
            if (!entity.IsEnemy && entity.Kind != EntityKind.Chest) continue;
            bool enemy = entity.IsEnemy;
            var position = enemy ? _parts.Session.RenderPos(entity, 0f) : entity.Pos;
            var look = enemy ? CharacterLooks.Of(entity.Kind) : null;
            float centreHeight = look?.BodyHalfHeightUnits ?? PlayController.ChestCentreHeightUnits;
            var (x, y) = camera.WorldToScreen(position.X, position.Y + centreHeight, position.Z, width, height);
            float radius = (look?.BodyHalfWidthUnits ?? PlayController.ChestHalfWidthUnits) * pixelsPerUnit;
            things.Add(new HeldThing(entity.Id, entity.Kind, entity.Hp, entity.IsAlive, entity.IsOpened, x, y, radius));
        }
        return things;
    }
}
