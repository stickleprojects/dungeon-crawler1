using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Cameras;

/// <summary>The old look (screenshots and tuning): the midpoint between hero and banshee, on tick positions.</summary>
/// <param name="focusOverride">Trial aid: look at this map point instead of following.</param>
public sealed class MidpointFollow((float X, float Z)? focusOverride = null) : ICameraFollow
{
    public (float X, float Z) Focus(Entity hero, IEnumerable<Entity> entities, Func<Entity, Vec3> renderPos, float frameSeconds) =>
        CameraFollow.LegacyFocus(hero.Pos, entities, focusOverride);
}
