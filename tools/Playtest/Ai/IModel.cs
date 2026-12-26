using System;

namespace Playtest.Ai;

/// <summary>One answer from a model and what it cost.</summary>
/// <param name="InputTokens">All tokens sent, those read from or written to a cache included.</param>
/// <param name="CostUsd">At list price, as the model's client reports it.</param>
public sealed record ModelReply(string Text, int InputTokens, int OutputTokens, double CostUsd);

/// <summary>A model that is asked one thing at a time and remembers nothing between asks.</summary>
public interface IModel
{
    /// <exception cref="ModelException">No usable answer.</exception>
    ModelReply Ask(string system, string text, byte[] png);
}

public sealed class ModelException(string message) : Exception(message);
