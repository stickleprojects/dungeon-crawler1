using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Client.Audio;

/// <summary>Reads effects.cfg: one <c>cue = file</c> line for every <see cref="SoundCue"/>; blank lines and # comments are skipped.</summary>
public static class EffectsConfig
{
    public const string FileName = "effects.cfg";
    const char CommentMark = '#';
    const char Separator = '=';

    /// <summary>The words of the file, each defined here and nowhere else.</summary>
    static readonly IReadOnlyDictionary<string, SoundCue> _cues = new Dictionary<string, SoundCue>
    {
        ["sword_swing"] = SoundCue.SwordSwing,
        ["monster_hit"] = SoundCue.MonsterHit,
        ["fireball_thrown"] = SoundCue.FireballThrown,
        ["fireball_burst"] = SoundCue.FireballBurst,
        ["fireball_wall"] = SoundCue.FireballWall,
        ["warden_warning"] = SoundCue.WardenWarning,
        ["potion_drunk"] = SoundCue.PotionDrunk,
    };

    /// <summary>The file of each cue. A bad line, an unknown or repeated name and a missing cue throw, naming it.</summary>
    public static IReadOnlyDictionary<SoundCue, string> Parse(string text)
    {
        var files = new Dictionary<SoundCue, string>();
        var lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            if (line.Length == 0 || line[0] == CommentMark) continue;
            string property = $"{FileName}[{index + 1}]";
            var parts = line.Split(Separator, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || parts[1].Length == 0) throw new InputFormatException(property, $"'{line}' is not cue = file");
            if (!_cues.TryGetValue(parts[0], out var cue)) throw new InputFormatException(property, $"unknown sound cue '{parts[0]}'");
            if (!files.TryAdd(cue, parts[1])) throw new InputFormatException(property, $"'{parts[0]}' appears twice");
        }
        foreach (var (name, cue) in _cues.Where(entry => !files.ContainsKey(entry.Value))) throw new InputFormatException($"{FileName}.{name}", "this cue has no file");
        return files;
    }
}
