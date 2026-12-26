using System;
using System.Collections.Generic;

namespace Playtest.Ai;

/// <summary>One answer from a model and what it cost.</summary>
/// <param name="InputTokens">All tokens sent, those read from or written to a cache included.</param>
/// <param name="CostUsd">At list price, as the model's client reports it.</param>
/// <param name="ModelId">The full ID of the model that answered, which the name asked for (such as "haiku") stands for.</param>
public sealed record ModelReply(string Text, int InputTokens, int OutputTokens, double CostUsd, string ModelId);

/// <summary>A model that is asked one thing at a time and remembers nothing between asks.</summary>
public interface IModel
{
    /// <param name="pictures">PNG files, in the order the model is to see them.</param>
    /// <exception cref="ModelException">No usable answer.</exception>
    ModelReply Ask(string system, string text, IReadOnlyList<byte[]> pictures);
}

public sealed class ModelException(string message) : Exception(message);
