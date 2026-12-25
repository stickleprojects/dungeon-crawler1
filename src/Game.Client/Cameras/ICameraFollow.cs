using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Cameras;

/// <summary>Chooses the map point the camera holds.</summary>
public interface ICameraFollow
{
    /// <summary>The point to hold for this displayed frame. Call once per frame.</summary>
    /// <param name="renderPos">Where an entity is drawn this frame.</param>
    (float X, float Z) Focus(Entity hero, IEnumerable<Entity> entities, Func<Entity, Vec3> renderPos, float frameSeconds);
}
