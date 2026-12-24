namespace Game.Client.Input;

/// <summary>
/// One finger at one moment, in physical pixels: which touch it is, what it did and where. PlayerCommands builds it from the touch panel
/// (Pressed is <see cref="PointerPhase.Down"/>, Moved is Move, Released is Up, Invalid is Cancel), so <see cref="PlayController"/>
/// can apply its touch-ownership rules without a MonoGame type.
/// </summary>
public readonly record struct PointerState(int Id, PointerPhase Phase, int X, int Y);
