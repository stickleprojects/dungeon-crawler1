using Game.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Sprites;
using Game.Core;

namespace Playtest.Playback;

/// <summary>
/// Animation faults: an animation shown without what causes it, an action cut off before its end or restarted on its own, and
/// frames skipped or stuck.
/// </summary>
public sealed class AnimationDetector : IDetector
{
    public const string Name = "animation";
    public const string NoCause = "noCause", CutOff = "cutOff", Restarted = "restarted", Skipped = "skippedFrame", Stuck = "stuckFrame";

    /// <summary>The events that may start each animation that has to have a cause; the names are those of the sprite files.</summary>
    static readonly Dictionary<string, EventKind[]> Causes = new()
    {
        [Anim.AttackAnimation] = [EventKind.MeleeSwing, EventKind.EnemyWindUp],
        [Anim.CastAnimation] = [EventKind.CastStarted, EventKind.FireballLaunched, EventKind.EnemyAttack],
        [Anim.HitAnimation] = [EventKind.EntityDamaged],
        [Anim.DieAnimation] = [EventKind.EntityDied],
    };
    /// <summary>The actions that play to their end unless a hit or death takes over.</summary>
    static readonly string[] Actions = [Anim.AttackAnimation, Anim.CastAnimation];
    static readonly string[] Resting = [Anim.IdleAnimation, Anim.WalkAnimation, Anim.FloatAnimation];

    /// <summary>An event this many world ticks old or less has only just happened; more would excuse a later, unrelated change.</summary>
    const int JustHappenedTicks = 1;

    sealed record Shown(string Animation, int Frame, int FrameCount, int Held);

    readonly Dictionary<int, Shown> _shown = new();
    readonly Dictionary<(int Entity, EventKind Kind), int> _lastEvent = new();
    int _lastWorldTick;

    /// <summary>The hero gave the cast up just now, so it rightly stops short.</summary>
    bool CastGivenUp(int entity, int worldTick) => _lastEvent.TryGetValue((entity, EventKind.CastCancelled), out int at) && worldTick - at <= JustHappenedTicks;

    public void Look(PlaybackFrame frame, ICollection<Finding> found)
    {
        var drawn = frame.Drawn;
        if (drawn.WorldTick < _lastWorldTick) // a restart starts everything again
        {
            _shown.Clear();
            _lastEvent.Clear();
        }
        _lastWorldTick = drawn.WorldTick;
        foreach (var happened in drawn.Events) _lastEvent[(happened.EntityId.Value, happened.Kind)] = drawn.WorldTick;

        float ticksPerFrame = GameConfig.TickRate / drawn.AnimationFps;
        // Playback frames one animation frame lasts, and one spare for where the two clocks meet.
        int longest = (int)MathF.Ceiling(ticksPerFrame * PlaybackRun.FramesPerTick) + 1;
        foreach (var character in drawn.Characters)
        {
            void Report(string fault, string detail) => found.Add(new Finding(Name, fault, frame.Index, drawn.Tick, character.Id, $"{character.Kind}: {detail}"));

            var before = _shown.GetValueOrDefault(character.Id);
            bool same = before != null && before.Animation == character.Animation;
            int held = same && before!.Frame == character.Frame ? before.Held + 1 : 1;
            _shown[character.Id] = new Shown(character.Animation, character.Frame, character.FrameCount, held);

            // A death stays as long as the body does, so only its start needs a cause; the others only while they can still be running.
            bool mustHaveCause = Causes.TryGetValue(character.Animation, out var causes) && !(same && character.Animation == Anim.DieAnimation);
            int lasts = (int)MathF.Ceiling(character.FrameCount * ticksPerFrame) + 1;
            bool caused = mustHaveCause && causes!.Any(kind => _lastEvent.TryGetValue((character.Id, kind), out int at) && drawn.WorldTick - at <= lasts);
            if (mustHaveCause && !caused) Report(NoCause, $"'{character.Animation}' without any of {string.Join(", ", causes!)}");

            if (before == null) continue;
            if (same)
            {
                int advanced = character.Loops ? (character.Frame - before.Frame + character.FrameCount) % character.FrameCount : character.Frame - before.Frame;
                bool newCause = caused && causes!.Any(kind => _lastEvent.TryGetValue((character.Id, kind), out int at) && drawn.WorldTick - at <= JustHappenedTicks);
                if (advanced < 0 && !newCause) Report(Restarted, $"'{character.Animation}' went back from frame {before.Frame} to {character.Frame}");
                else if (advanced > 1) Report(Skipped, $"'{character.Animation}' went from frame {before.Frame} to {character.Frame}");
                if (character.Loops && character.Alive && held == longest + 1) Report(Stuck, $"'{character.Animation}' stayed on frame {character.Frame} for {held} frames");
            }
            else if (Actions.Contains(before.Animation) && Resting.Contains(character.Animation) && before.Frame < before.FrameCount - 2
                && !(before.Animation == Anim.CastAnimation && CastGivenUp(character.Id, drawn.WorldTick)))
            {
                Report(CutOff, $"'{before.Animation}' gave way to '{character.Animation}' at frame {before.Frame} of {before.FrameCount}");
            }
        }
    }
}
