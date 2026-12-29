using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Client;
using Game.Core.Balancing;
using Game.Core.Entities;

namespace BalanceCheck;

/// <summary>
/// How far proposed balance numbers may differ from the shipped ones, from a limits file (its format is in limits.cfg). A setting with no
/// range is locked. A proposal that breaks a limit is refused with an <see cref="InputFormatException"/> naming the setting.
/// </summary>
public sealed class BalanceChangeLimits
{
    readonly int _maxChangedSettings;
    readonly float _maxChangePercent;
    readonly float _minWarningTicks;
    readonly IReadOnlyDictionary<string, (float Lowest, float Highest)> _changeableRanges;
    readonly IReadOnlyList<EntityKind> _monsterKindsSlowerThanHero;
    readonly IReadOnlyList<EntityKind> _twoFireballKindsOnEasyAndMedium;

    BalanceChangeLimits(int maxChanged, float maxPercent, float minWarning, IReadOnlyDictionary<string, (float, float)> ranges,
        IReadOnlyList<EntityKind> slower, IReadOnlyList<EntityKind> twoBalls)
    {
        _maxChangedSettings = maxChanged;
        _maxChangePercent = maxPercent;
        _minWarningTicks = minWarning;
        _changeableRanges = ranges;
        _monsterKindsSlowerThanHero = slower;
        _twoFireballKindsOnEasyAndMedium = twoBalls;
    }

    public static BalanceChangeLimits Parse(string text)
    {
        const string rangeWord = "range", maxChangedWord = "max_changed_settings", maxPercentWord = "max_change_percent";
        const string minWindUpWord = "min_wind_up_ticks", slowerWord = "slower_than_hero", twoBallsWord = "two_fireballs";
        var known = BalanceKeys.All.Where(key => key.Rule != BalanceRule.Element).Select(key => key.Name).ToHashSet(StringComparer.Ordinal);
        var numbers = new Dictionary<string, float>(StringComparer.Ordinal);
        var ranges = new Dictionary<string, (float, float)>(StringComparer.Ordinal);
        var slower = new List<EntityKind>();
        var twoBalls = new List<EntityKind>();
        foreach (var (number, words) in LevelGoals.SplitMeaningfulLines(text))
        {
            void Expect(int count)
            {
                if (words.Length != count) throw new InputFormatException($"line {number}.{words[0]}", $"needs {count - 1} values, not {words.Length - 1}");
            }
            EntityKind Monster()
            {
                Expect(2);
                return TypeTables.TryEnemyNamed(words[1], out var kind) ? kind
                    : throw new InputFormatException($"line {number}.{words[0]}", $"'{words[1]}' is not a monster");
            }

            switch (words[0])
            {
                case rangeWord:
                    Expect(4);
                    string setting = words[1];
                    if (!known.Contains(setting)) throw new InputFormatException(setting, "is not a number setting of a balance file");
                    float lowest = InputNumber.Float(setting, words[2]), highest = InputNumber.Float(setting, words[3]);
                    if (lowest > highest) throw new InputFormatException(setting, "its lowest value is above its highest");
                    if (!ranges.TryAdd(setting, (lowest, highest))) throw new InputFormatException(setting, "has two ranges");
                    break;
                case maxChangedWord or maxPercentWord or minWindUpWord:
                    Expect(2);
                    float value = InputNumber.Float(words[0], words[1]);
                    if (value < 0f) throw new InputFormatException(words[0], "must not be negative");
                    if (!numbers.TryAdd(words[0], value)) throw new InputFormatException(words[0], "given twice");
                    break;
                case slowerWord: slower.Add(Monster()); break;
                case twoBallsWord: twoBalls.Add(Monster()); break;
                default: throw new InputFormatException($"line {number}.word", $"'{words[0]}' is not a limit");
            }
        }
        float Rule(string word) => numbers.TryGetValue(word, out float value) ? value : throw new InputFormatException(word, "is missing");
        return new BalanceChangeLimits((int)Rule(maxChangedWord), Rule(maxPercentWord), Rule(minWindUpWord), ranges, slower, twoBalls);
    }

    /// <summary>The settings whose value differs, as "name: shipped -> proposed", in the balance keys' order.</summary>
    public static IReadOnlyList<string> ListChangedSettings(BalanceSettings shipped, BalanceSettings proposed)
    {
        string Value(BalanceSettings settings, BalanceKey key) => key.Rule == BalanceRule.Element
            ? settings.ElementOf(key).ToString()
            : settings.Number(key).ToString(CultureInfo.InvariantCulture);
        var changed = BalanceKeys.All.Where(key => Value(shipped, key) != Value(proposed, key))
            .Select(key => $"{key.Name}: {Value(shipped, key)} -> {Value(proposed, key)}").ToList();
        if (shipped.DefaultDifficulty != proposed.DefaultDifficulty)
            changed.Add($"{BalanceKeys.DefaultDifficulty}: {shipped.DefaultDifficulty.Name()} -> {proposed.DefaultDifficulty.Name()}");
        return changed;
    }

    public void ThrowIfBreaksLimit(string shippedText, string proposedText)
    {
        const float wholePercent = 100f, rounding = 1e-4f;
        var shipped = BalanceSettings.Parse(shippedText);
        var proposed = BalanceSettings.Parse(proposedText);
        if (shipped.DefaultDifficulty != proposed.DefaultDifficulty) throw new InputFormatException(BalanceKeys.DefaultDifficulty, "is locked");

        int changed = 0;
        foreach (var key in BalanceKeys.All)
        {
            if (key.Rule == BalanceRule.Element)
            {
                if (shipped.ElementOf(key) != proposed.ElementOf(key)) throw new InputFormatException(key.Name, "is locked");
                continue;
            }
            float before = shipped.Number(key), after = proposed.Number(key);
            if (before == after) continue;
            if (!_changeableRanges.TryGetValue(key.Name, out var range)) throw new InputFormatException(key.Name, "is locked");
            if (++changed > _maxChangedSettings) throw new InputFormatException(key.Name, $"is change {changed}; a proposal changes at most {_maxChangedSettings}");
            if (after < range.Lowest || after > range.Highest)
                throw new InputFormatException(key.Name, string.Create(CultureInfo.InvariantCulture, $"{after} is not from {range.Lowest} to {range.Highest}"));
            if (MathF.Abs(after - before) > MathF.Abs(before) * _maxChangePercent / wholePercent + rounding)
                throw new InputFormatException(key.Name, string.Create(CultureInfo.InvariantCulture, $"{before} to {after} is more than {_maxChangePercent}%"));
        }

        foreach (var monster in TypeTables.AllEnemies)
        {
            var warning = BalanceKeys.Enemy(monster.Name).WindUp;
            if (BalanceKeys.All.Contains(warning) && proposed.Number(warning) < _minWarningTicks)
                throw new InputFormatException(warning.Name, string.Create(CultureInfo.InvariantCulture, $"is shorter than {_minWarningTicks} ticks"));
        }

        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            var balance = Balance.Parse(proposedText, difficulty);
            foreach (var kind in _monsterKindsSlowerThanHero)
            {
                var monster = balance.EnemyOf(kind);
                var hop = monster.Hop;
                float covered = hop == null ? monster.Speed : monster.Speed * hop.AirTicks / (hop.AirTicks + hop.RestTicks);
                if (covered >= balance.Hero.Speed)
                    throw new InputFormatException(BalanceKeys.Enemy(TypeTables.Entity(kind).Name).Speed.Name, $"it is not slower than the hero on {difficulty.Name()}");
            }
            if (difficulty == Difficulty.Hard) continue;
            int least = balance.Fireball.DamageMin, most = least + balance.Fireball.DamageSpread - 1;
            foreach (var kind in _twoFireballKindsOnEasyAndMedium)
            {
                int hitPoints = balance.MaxHpOf(kind);
                if (hitPoints <= most || hitPoints > 2 * least)
                    throw new InputFormatException(BalanceKeys.Enemy(TypeTables.Entity(kind).Name).Hp.Name, $"two fireballs no longer kill it, exactly, on {difficulty.Name()}");
            }
        }
    }
}
