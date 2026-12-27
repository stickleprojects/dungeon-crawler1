using System;

namespace Game.Core;

/// <summary>The 64-bit FNV-1a hash that content, state and balance are fingerprinted with: the same value on every platform.</summary>
internal struct Fnv1a
{
    const ulong OffsetBasis = 14695981039346656037UL;
    const ulong Prime = 1099511628211UL;

    ulong _value;

    public Fnv1a() => _value = OffsetBasis;

    public readonly ulong Value => _value;

    public void Mix(ulong v)
    {
        _value ^= v;
        _value *= Prime;
    }

    /// <summary>Mixes the float's bits, so equal hashes mean exactly equal values.</summary>
    public void Mix(float f) => Mix((ulong)BitConverter.SingleToInt32Bits(f) & 0xFFFFFFFFUL);
}
