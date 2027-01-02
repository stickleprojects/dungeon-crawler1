using Game.Core.Entities;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Playtest.Journey;

/// <summary>Whether the hit points the hero lost were taken by monsters, and by nothing else.</summary>
public static class MonsterDamageCheck
{
    /// <param name="events">What happened in the world while he lost them.</param>
    /// <param name="healthLost">The hit points he lost.</param>
    /// <returns>Null when monsters' damage accounts for all of it and nothing else hurt him, else what is wrong.</returns>
    public static string? FindUnexplainedHealthLoss(IEnumerable<WorldEvent> events, EntityId heroId, IReadOnlySet<EntityId> monsterIds, int healthLost)
    {
        if (healthLost <= 0) return $"the hero lost {healthLost} hit points: monsters did not hurt him";
        var hits = events.Where(worldEvent => worldEvent.Kind == EventKind.EntityDamaged && worldEvent.EntityId == heroId).ToList();
        var others = hits.Where(hit => !hit.OtherId.HasValue || !monsterIds.Contains(hit.OtherId.Value)).ToList();
        if (others.Count > 0) return $"the hero was hurt by entity {others[0].OtherId}, which is no monster";
        int taken = hits.Sum(hit => hit.Amount);
        return taken >= healthLost ? null : $"the hero lost {healthLost} hit points and monsters took only {taken}";
    }
}
