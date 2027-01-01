using Game.Client.Input;
using Game.Core;

namespace Game.Client.Runs;

/// <summary>The keys of live play that a held game can be given.</summary>
public enum HeldKey { Torch, Restart }

/// <summary>A pointer event in screen pixels.</summary>
public readonly record struct HeldPointer(PointerPhase Phase, int X, int Y);

/// <summary>What one frame of a <see cref="HeldRun"/> does. The default does nothing but draw.</summary>
/// <param name="Advance">Step the world one tick, after the pointer and key are applied.</param>
/// <param name="PicturePath">Save the frame here and keep its pixels; null = no file.</param>
/// <param name="Alpha">How far between the previous tick and this one the frame is drawn (0 to 1), as live play smooths.</param>
/// <param name="Look">Keep the frame's pixels and what it drew, without saving a file.</param>
/// <param name="Still">Draw with no time passing, so that the camera does not move and two such frames can be compared.</param>
/// <param name="Omit">The id of a character to leave out of the drawing; null = draw all.</param>
/// <param name="OmitWalls">Leave the walls out of the drawing.</param>
public readonly record struct HeldStep(bool Advance = false, HeldPointer? Pointer = null, HeldKey? Key = null, string? PicturePath = null, float Alpha = 0f, bool Look = false, bool Still = false, int? Omit = null, bool OmitWalls = false);

/// <summary>A command the pointer produced and the world's answer to it.</summary>
public readonly record struct PointerOutcome(Command Command, CommandResult Result);

/// <summary>A drawn frame: packed RGBA pixels (red in the low byte), row by row.</summary>
public sealed record HeldPicture(int Width, int Height, uint[] Pixels);
