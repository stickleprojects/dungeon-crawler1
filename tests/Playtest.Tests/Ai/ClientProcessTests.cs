using System;
using System.Diagnostics;
using Playtest.Ai;
using Xunit;

namespace Playtest.Tests.Ai;

/// <summary>The process runner against shell one-liners: no files are written.</summary>
public sealed class ClientProcessTests
{
    static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    static string Run(string script, TimeSpan? within = null)
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(script);
        return ClientProcess.Run(start, "words", within ?? Soon);
    }

    /// <summary>Breaks if the words do not reach the client, or its output does not come back.</summary>
    [Fact]
    public void WhatGoesInComesBack()
    {
        Assert.Equal("words\n", Run("cat"));
    }

    /// <summary>Breaks if a failed client's own result line, which says why, is thrown away.</summary>
    [Fact]
    public void AFailureWithAResultLineReturnsTheOutput()
    {
        Assert.Contains("result", Run("""echo '{"type":"result"}'; exit 1"""));
    }

    /// <summary>Breaks if a client that fails or hangs is taken for one that answered.</summary>
    [Theory]
    [InlineData("echo broken >&2; exit 3", "broken")]
    [InlineData("sleep 30", "no answer")]
    public void AClientThatFailsOrHangsIsAModelError(string script, string reason)
    {
        Assert.Contains(reason, Assert.Throws<ModelException>(() => Run(script, TimeSpan.FromSeconds(1))).Message);
    }

    /// <summary>More than a pipe holds, so writing to a client that has left fails.</summary>
    const int MoreThanAPipeHolds = 1 << 20;

    /// <summary>Breaks if a client that leaves at once, with exit code 0 and no result, is taken for one that was asked.</summary>
    [Fact]
    public void AClientThatEndsWellWithoutReadingItsInputIsAModelError()
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("exit 0");

        var error = Assert.Throws<ModelException>(() => ClientProcess.Run(start, new string('x', MoreThanAPipeHolds), Soon));

        Assert.Contains("without reading its input", error.Message);
    }

    /// <summary>Breaks if a missing client is reported as something else.</summary>
    [Fact]
    public void AMissingClientIsAModelError()
    {
        var start = new ProcessStartInfo("/no/such/client") { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };

        Assert.Contains("cannot start", Assert.Throws<ModelException>(() => ClientProcess.Run(start, "", Soon)).Message);
    }
}
