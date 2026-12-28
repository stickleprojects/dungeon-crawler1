using System;
using System.IO.Abstractions;
using Game.Client.Cameras;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Commands;
using Game.Client.Maps;
using Game.Client.Rendering.Overlay;
using Game.Client.Rendering.Scene;
using Game.Client.Rendering.Sprites;
using Game.Client.Tuning;

namespace Game.Client.Runs;

/// <summary>What the game has built, for a <see cref="RunMode"/> to work on; each mode takes what it needs.</summary>
/// <param name="Commands">Who drives the hero.</param>
/// <param name="SetTick">Builds a new world and steps it to the tick.</param>
/// <param name="Finish">Ends the run.</param>
internal sealed record RunParts(
    GraphicsDevice GraphicsDevice, SceneTargets Targets, OverlayPainter Overlays, WorldSession Session, Camera Camera, StepCadence Cadence,
    Tune Tune, IFileSystem FileSystem, TimeProvider Time, Level Level, int InternalHeightPx,
    CommandSource Commands, Action StepWorld, Action<int> SetTick, Action Restart, Action Finish,
    DrawListBuilder<Sheet> DrawList, Sheets Sheets);
