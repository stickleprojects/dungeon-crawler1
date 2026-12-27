using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Heroes;

/// <summary>The hero's fireball wind-up: starting it, throwing at its end, and giving it up.</summary>
internal sealed class HeroCast(WorldState state, EventLog events, Fireballs fireballs)
{
    /// <summary>One order, one ball: the order is used up as the wind-up starts.</summary>
    public void Start(Entity h)
    {
        var control = state.HeroControl;
        var fireball = state.Balance.Fireball;
        control.StartCast(control.OrderTargetId, control.OrderPoint, fireball.WindUpTicks, fireball.CooldownTicks);
        h.DropOrder();
        events.Emit(EventKind.CastStarted, h.Id, control.CastTargetId, h.Pos, 0);
    }

    /// <summary>He turns with his target and throws at where it stands when the wind-up ends, dead by then or not.</summary>
    public void Tick(Entity h)
    {
        var control = state.HeroControl;
        var target = state.Find(control.CastTargetId);
        var at = target?.Pos ?? control.CastPoint!.Value;
        h.Face(at);
        if (!control.WindUp()) return;
        float height = target == null ? 0f : at.Y + state.Balance.EnemyOf(target.Kind).AimHeight;
        var fireball = state.Balance.Fireball;
        fireballs.Launch(h, GameConfig.FireballLaunchHeight, new Vec3(at.X, height, at.Z), fireball.Speed, fireball.Splash, fireball.DamageMin, fireball.DamageSpread);
    }

    public void Cancel()
    {
        if (state.HeroControl.CancelCast()) events.Emit(EventKind.CastCancelled, state.Hero.Id, -1, state.Hero.Pos, 0);
    }
}
