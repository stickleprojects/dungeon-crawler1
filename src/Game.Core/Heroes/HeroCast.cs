using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.State;

namespace Game.Core.Heroes;

/// <summary>The hero's fireball: the wind-up and the throw at its end, giving it up, and the instant throw that has none.</summary>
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

    /// <summary>One order, one ball, now: a weaker one. The wait after it is the full cast's.</summary>
    public void ThrowAtOnce(Entity h)
    {
        var control = state.HeroControl;
        var target = state.Find(control.OrderTargetId!.Value)!;
        var fireball = state.Balance.Fireball;
        control.StartCooldown(fireball.CooldownTicks);
        h.DropOrder();
        h.Face(target.Pos);
        Launch(h, target, target.Pos, fireball.InstantDamageMin, fireball.InstantDamageSpread);
        // After the launch: what draws the hero takes the later of the two.
        events.Emit(EventKind.InstantCastThrown, h.Id, target.Id, h.Pos, 0);
    }

    /// <summary>He turns with his target and throws at where it stands when the wind-up ends, dead by then or not.</summary>
    public void Tick(Entity h)
    {
        var control = state.HeroControl;
        var target = control.CastTargetId.HasValue ? state.Find(control.CastTargetId.Value) : null;
        var at = target?.Pos ?? control.CastPoint!.Value;
        h.Face(at);
        if (!control.WindUp()) return;
        var fireball = state.Balance.Fireball;
        Launch(h, target, at, fireball.DamageMin, fireball.DamageSpread);
    }

    /// <summary>At an enemy it aims at the body; with none, at the point on the floor. Either beyond his range falls short.</summary>
    void Launch(Entity h, Entity? target, Vec3 at, int damageMin, int damageSpread)
    {
        float height = target == null ? 0f : at.Y + state.Balance.EnemyOf(target.Kind).AimHeight;
        var fireball = state.Balance.Fireball;
        var to = fireballs.HeroTarget(new Vec3(at.X, height, at.Z));
        fireballs.Launch(h, GameConfig.FireballLaunchHeight, to, fireball.Speed, fireball.Splash, damageMin, damageSpread);
    }

    public void Cancel()
    {
        if (state.HeroControl.CancelCast()) events.Emit(EventKind.CastCancelled, state.Hero.Id, null, state.Hero.Pos, 0);
    }
}
