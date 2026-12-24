using System;
using System.IO.Abstractions;
using Game.Client.Cameras;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>What the game has built, for a <see cref="RunMode"/> to work on; each mode takes what it needs.</summary>
/// <param name="SetTick">Builds a new world and steps it to the tick.</param>
/// <param name="DrawShotHud">Draws the HUD over a presented shot, given its width and height.</param>
/// <param name="Finish">Ends the run.</param>
internal sealed record RunParts(
    GraphicsDevice GraphicsDevice, FramePainter Painter, OverlayPainter Overlays, WorldSession Session, Camera Camera, StepCadence Cadence,
    Tune Tune, IFileSystem FileSystem, TimeProvider Time, Torch[] Torches, string MapFileName, int InternalHeightPx,
    Action StepWorld, Action<int> SetTick, Action RestartPlay, Action PollPointer, Action CancelPointer, Action<int, int> DrawShotHud, Action Finish);
