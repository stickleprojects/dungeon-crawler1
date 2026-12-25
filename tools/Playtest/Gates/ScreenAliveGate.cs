using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Runs;

namespace Playtest.Gates;

/// <summary>Fails when the picture is nearly all one colour, or stays the same over many ticks while the things in the game change.</summary>
public sealed class ScreenAliveGate : IGate
{
    public const string Name = "screenAlive";
    /// <summary>
    /// The share of one colour that means nothing is drawn. A good frame of the reference room is a little over half background black;
    /// a black scene with its HUD is about 98%. Lower, and a hero against the map's edge fails; higher, and the HUD hides a black scene.
    /// </summary>
    public const double BlankShare = 0.95;
    /// <summary>Ticks (3 s) the picture may stay the same while the game moves on.</summary>
    public const int FrozenTicks = 90;
    const int ChannelShift = 3; // colours are compared to 5 bits a channel, so that noise is not variety
    const uint ChannelMask = 0x00F8F8F8; // the top 5 bits of red, green and blue; alpha is left out

    uint[]? _pixels;
    int _sinceTick;
    string _state = "";
    bool _stateChanged;

    public GateFailure? Check(Turn turn) => Blank(turn.Picture) ?? Frozen(turn);

    GateFailure? Blank(HeldPicture picture)
    {
        var counts = new Dictionary<uint, int>();
        foreach (uint pixel in picture.Pixels)
        {
            uint colour = (pixel & ChannelMask) >> ChannelShift;
            counts[colour] = counts.GetValueOrDefault(colour) + 1;
        }
        double share = (double)counts.Values.Max() / picture.Pixels.Length;
        return share < BlankShare ? null : new GateFailure(Name, "the screen is black or one colour", $"{share:P1} of the picture is one colour");
    }

    GateFailure? Frozen(Turn turn)
    {
        var facts = turn.After;
        string state = StateOf(facts);
        if (_pixels == null || !_pixels.AsSpan().SequenceEqual(turn.Picture.Pixels))
        {
            _pixels = turn.Picture.Pixels;
            _sinceTick = facts.Tick;
            _state = state;
            _stateChanged = false;
            return null;
        }
        _stateChanged |= state != _state;
        int ticks = facts.Tick - _sinceTick;
        return _stateChanged && ticks >= FrozenTicks
            ? new GateFailure(Name, "the picture has stopped changing", $"the same picture for {ticks} ticks, from tick {_sinceTick}, while the game changed")
            : null;
    }

    /// <summary>What should show on screen. Not the state hash: that counts ticks, so it changes even when nothing happens.</summary>
    static string StateOf(HeldFacts facts) =>
        $"{facts.HeroHp}/{facts.Weapon}/{facts.TorchLit}/{string.Join(";", facts.Things.Select(thing => $"{thing.Hp},{thing.Opened},{thing.ScreenX:F0},{thing.ScreenY:F0}"))}";
}
