using System;
using System.Collections.Generic;
using Game.Client.Cameras;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Scene;

namespace Game.Client.Input;

/// <summary>Keeps the boxes a tap or aim is picked against: the living enemies and the closed chests, where the camera shows them.</summary>
/// <param name="session">Read on every build: a restart replaces its world.</param>
/// <param name="alpha">The interpolation alpha of the frame being built.</param>
public sealed class HitBoxBuilder(WorldSession session, Camera camera, Func<float> alpha)
{
    readonly List<HitBox> _boxes = new();

    /// <summary>The boxes of the last <see cref="Build"/>, in internal pixels. The same list is refilled by each build.</summary>
    public IReadOnlyList<HitBox> Boxes => _boxes;

    /// <summary>Rebuilds the boxes from the world as just drawn.</summary>
    public void Build()
    {
        _boxes.Clear();
        float ppu = camera.Ppu;
        foreach (var entity in session.World.Entities)
        {
            if (entity.IsEnemy && entity.IsAlive)
            {
                var renderPos = session.RenderPos(entity, alpha());
                var feet = camera.ProjI(renderPos.X, renderPos.Y, renderPos.Z);
                var look = CharacterLooks.Of(entity.Kind);
                float bodyHeight = look.BodyHeightPx(ppu);
                _boxes.Add(new HitBox(PickKind.Enemy, entity.Id, feet.X - look.BodyHalfWidthUnits * ppu, feet.Y - bodyHeight, look.BodyWidthUnits * ppu, bodyHeight));
            }
            else if (entity.LooksLikeClosedChest)
            {
                var chestFeet = camera.ProjI(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
                float chestHeight = ChestShape.HeightUnits * ppu * Camera.Cos30;
                _boxes.Add(new HitBox(PickKind.Chest, entity.Id, chestFeet.X - ChestShape.HalfWidthUnits * ppu, chestFeet.Y - chestHeight, ChestShape.WidthUnits * ppu, chestHeight));
            }
        }
    }
}
