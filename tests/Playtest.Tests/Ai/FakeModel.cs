using System;
using System.Collections.Generic;
using Playtest.Ai;

namespace Playtest.Tests.Ai;

/// <summary>A model that answers from a list, the last answer again and again, and keeps what it was sent.</summary>
sealed class FakeModel(params string[] answers) : IModel
{
    public const int InputTokens = 2000, OutputTokens = 40;

    public double CostUsd = 0.001;
    public const string ModelId = "fake-1";
    /// <summary>Set to fail every ask with this reason.</summary>
    public string? Failure;
    public readonly List<(string System, string Text, IReadOnlyList<byte[]> Pictures)> Asks = [];

    public ModelReply Ask(string system, string text, IReadOnlyList<byte[]> pictures)
    {
        Asks.Add((system, text, pictures));
        if (Failure != null) throw new ModelException(Failure);
        return new ModelReply(answers[Math.Min(Asks.Count, answers.Length) - 1], InputTokens, OutputTokens, CostUsd, ModelId);
    }
}

/// <summary>For commands that must not ask a model.</summary>
static class NoModel
{
    public static IModel Make(string name) => throw new InvalidOperationException($"no model is wanted, but {name} was asked for");
}
