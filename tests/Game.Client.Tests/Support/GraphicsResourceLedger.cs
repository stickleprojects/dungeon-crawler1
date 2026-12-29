using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Tests.Support;

/// <summary>
/// Every texture and shader ever seen on a graphics device. It holds each one, so that one nobody disposed cannot slip away to the
/// garbage collector. MonoGame offers no public list of them, so it reads the device's own.
/// </summary>
sealed class GraphicsResourceLedger
{
    const string DeviceListFieldName = "_resources"; // MonoGame's GraphicsDevice: weak references to what is not yet disposed
    const string ResourcesLockField = "_resourcesLock";

    readonly HashSet<GraphicsResource> _recorded = new(ReferenceEqualityComparer.Instance);

    public int UndisposedCount => _recorded.Count(resource => !resource.IsDisposed);

    public void RecordLiveResources(GraphicsDevice device)
    {
        lock (PrivateField(device, ResourcesLockField))
        {
            foreach (WeakReference reference in (IEnumerable)PrivateField(device, DeviceListFieldName))
            {
                if (reference.Target is Texture or Effect) _recorded.Add((GraphicsResource)reference.Target);
            }
        }
    }

    static object PrivateField(GraphicsDevice device, string field) =>
        typeof(GraphicsDevice).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(device)
        ?? throw new InvalidOperationException($"MonoGame's GraphicsDevice has no field '{field}' any more");
}
