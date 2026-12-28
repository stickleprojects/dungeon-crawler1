using System.Collections.Generic;
using Game.Client.Runs;
using Playtest.Session;

namespace Playtest.Gates;

/// <summary>One look at a turn. The referee runs every gate after every turn.</summary>
public interface IGate
{
    /// <summary>Null while the gate is content.</summary>
    GateFailure? Check(Turn turn);
}

/// <summary>A turn as the referee sees it.</summary>
/// <param name="Input">What the player answered with; null for the first picture.</param>
/// <param name="Sightings">The enemies that should be on screen and what each adds to the picture.</param>
/// <param name="AtPress">The facts as the pointer was pressed, when the input was a tap; else null.</param>
/// <param name="After">The facts at the picture that ends the turn.</param>
public sealed record Turn(PlayerInput? Input, HeldFacts? AtPress, HeldFacts After, HeldPicture Picture, IReadOnlyList<Sighting> Sightings);

/// <param name="Gate">The gate's name; it is all the player is told, besides <paramref name="Reason"/>.</param>
/// <param name="Reason">Why, without any game state.</param>
/// <param name="Detail">Why, with the facts, for the log.</param>
public sealed record GateFailure(string Gate, string Reason, string Detail);
