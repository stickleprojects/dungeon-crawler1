using System;
using System.Collections.Generic;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.Linq;
using Game.Client;

namespace Game.Desktop;

/// <summary>
/// The syntax of a command line, read by System.CommandLine: which flags are there and which value each option has. Anything it cannot place
/// (an unknown name, a stray word, an option without its value) throws <see cref="InputFormatException"/> naming it. A repeated option's last value wins.
/// </summary>
public sealed class ArgumentLine
{
    const string Prefix = "--";

    readonly ParseResult _result;
    readonly Dictionary<string, Option<bool>> _flags;
    readonly Dictionary<string, Option<string[]>> _values;

    public ArgumentLine(IReadOnlyList<string> args, IEnumerable<string> flags, IEnumerable<string> values)
    {
        _flags = flags.ToDictionary(name => name, name => new Option<bool>(name) { Arity = ArgumentArity.Zero });
        _values = values.ToDictionary(name => name, name => new Option<string[]>(name) { Arity = ArgumentArity.OneOrMore, AllowMultipleArgumentsPerToken = false });
        // A bare Command, not a RootCommand: there is no --help or --version to add.
        var command = new Command("dungeon-crawler");
        foreach (var option in _flags.Values) command.Options.Add(option);
        foreach (var option in _values.Values) command.Options.Add(option);
        // No response files and no bundled short options: every argument means what it says.
        _result = command.Parse(args, new ParserConfiguration { ResponseFileTokenReplacer = null, EnablePosixBundling = false });
        Check();
    }

    public bool Has(string flag) => _result.GetValue(_flags[flag]);

    /// <summary>The option's value; null when it is not on the line.</summary>
    public string? Value(string name)
    {
        var option = _values[name];
        return IsGiven(option) ? _result.GetValue(option)![^1] : null;
    }

    bool IsGiven(Option option) => _result.GetResult(option) is OptionResult { IdentifierTokenCount: > 0 };

    void Check()
    {
        // System.CommandLine swallows a leading [word] as a directive, and a "--" without complaint.
        var swallowed = _result.Tokens.FirstOrDefault(token => token.Type is TokenType.Directive or TokenType.DoubleDash);
        if (swallowed != null) throw Error(swallowed.Value, "unknown argument");
        if (_result.UnmatchedTokens.Count > 0) throw Error(_result.UnmatchedTokens[0], "unknown argument");
        if (_result.Errors.Count > 0) throw Error((_result.Errors[0].SymbolResult as OptionResult)?.Option.Name ?? "arguments", _result.Errors[0].Message);
        foreach (var (name, option) in _values)
        {
            if (!IsGiven(option)) continue;
            var given = (OptionResult)_result.GetResult(option)!;
            // "--map a --map" has one value for two names; "--map --fps" would take the next name as the value.
            if (given.Tokens.Count < given.IdentifierTokenCount || given.Tokens.Any(token => token.Value.StartsWith(Prefix, StringComparison.Ordinal)))
                throw Error(name, "needs a value");
        }
    }

    static InputFormatException Error(string argument, string reason) => new(argument == Prefix ? argument : argument.TrimStart('-'), reason);
}
