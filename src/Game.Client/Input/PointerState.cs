using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client.Input;

/// <summary>
/// One finger at one moment, in physical pixels: which touch it is, what it did and where. <see cref="PointerState.From"/> builds it from the touch panel
/// (Pressed is <see cref="PointerPhase.Down"/>, Moved is Move, Released is Up, Invalid is Cancel), so <see cref="PlayController"/>
/// can apply its touch-ownership rules without a MonoGame type.
/// </summary>
public readonly record struct PointerState(int Id, PointerPhase Phase, int X, int Y)
{
    /// <summary>A touch panel location as this type.</summary>
    public static PointerState From(TouchLocation touch) => new(touch.Id, PhaseOf(touch.State), (int)touch.Position.X, (int)touch.Position.Y);

    static PointerPhase PhaseOf(TouchLocationState state) => state switch
    {
        TouchLocationState.Pressed => PointerPhase.Down,
        TouchLocationState.Moved => PointerPhase.Move,
        TouchLocationState.Released => PointerPhase.Up,
        _ => PointerPhase.Cancel, // Invalid: the touch was cancelled
    };
}
