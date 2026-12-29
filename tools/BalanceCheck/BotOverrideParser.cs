using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Bots;
using Game.Client;

namespace BalanceCheck;

/// <summary>
/// Reads "name=value,name=value" into a change of a bot's settings, for trying what one trait of a bot is worth. The shipped bots
/// are not touched.
/// </summary>
public static class BotOverrideParser
{
    public static Func<BotSettings, BotSettings> Parse(string text)
    {
        var changes = new List<Func<BotSettings, BotSettings>>();
        var named = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in text.Split(','))
        {
            var parts = pair.Split('=');
            if (parts.Length != 2) throw new InputFormatException(pair, "is not name=value");
            string name = parts[0], value = parts[1];
            if (!named.Add(name)) throw new InputFormatException(name, "is given twice");
            // The value is read now, so that a bad one is refused before a game is played.
            Func<BotSettings, BotSettings> Whole(Func<BotSettings, int, BotSettings> set)
            {
                int number = InputNumber.Convert(name, value, word => int.Parse(word, CultureInfo.InvariantCulture));
                return bot => set(bot, number);
            }
            Func<BotSettings, BotSettings> Number(Func<BotSettings, float, BotSettings> set)
            {
                float number = InputNumber.Float(name, value);
                return bot => set(bot, number);
            }
            Func<BotSettings, BotSettings> Flag(Func<BotSettings, bool, BotSettings> set)
            {
                if (!bool.TryParse(value, out bool flag)) throw new InputFormatException(name, $"'{value}' is not true or false");
                return bot => set(bot, flag);
            }
            var change = name switch
            {
                "reaction_ticks" => Whole((bot, ticks) => bot with { ReactionTicks = ticks }),
                "aim_error" => Number((bot, units) => bot with { AimError = units }),
                "dodge_percent" => Whole((bot, percent) => bot with { DodgePercent = percent }),
                "swap_wait_ticks" => Whole((bot, ticks) => bot with { SwapWaitTicks = ticks }),
                "potion_percent" => Whole((bot, percent) => bot with { FetchesPotionsBelowPercent = percent }),
                "hunts_all_it_sees" => Flag((bot, on) => bot with { HuntsAllItSees = on }),
                "throws_from_spots" => Flag((bot, on) => bot with { ThrowsFromSpots = on }),
                "uses_cover" => Flag((bot, on) => bot with { UsesCover = on }),
                "leads_crowds" => Flag((bot, on) => bot with { LeadsCrowds = on }),
                _ => throw new InputFormatException(name, "is not a bot setting"),
            };
            // The settings refuse a value out of their range.
            try { change(BotSettings.For(BotKind.Regular)); }
            catch (ArgumentOutOfRangeException error) { throw new InputFormatException(name, error.Message); }
            changes.Add(change);
        }
        return settings => changes.Aggregate(settings, (changed, change) => change(changed));
    }
}
