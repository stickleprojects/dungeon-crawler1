using System;
using Xunit;

namespace Game.Screenplay.Tests;

public class ActorTests
{
    interface IHoldNumber : IAbility
    {
        int Number { get; }
    }

    sealed class NumberHolder(int number) : IHoldNumber
    {
        public int Number { get; } = number;
    }

    sealed class DuplicateAbility : IHoldNumber
    {
        public int Number => 0;
    }

    sealed class HeldAbilityValue : IQuestion<int>
    {
        public int RequestAs(Actor actor) => actor.Using<IHoldNumber>().Number;
    }

    sealed class RecordingTask : ITask
    {
        public Actor? Performer { get; private set; }

        public void PerformAs(Actor actor) => Performer = actor;
    }

    static Actor ActorWith(params IAbility[] abilities)
    {
        var actor = new Actor();
        foreach (var ability in abilities) actor.Can(ability);
        return actor;
    }

    static int AnyNumber() => Random.Shared.Next(1, int.MaxValue);

    // Breaks if an ability cannot be found by an interface it has, so that a task would have to name the class.
    [Fact]
    public void An_ability_is_found_by_its_interface()
    {
        var ability = new NumberHolder(AnyNumber());

        Assert.Same(ability, ActorWith(ability).Using<IHoldNumber>());
    }

    // Breaks if a question is not given the actor who asks, or its answer is lost.
    [Fact]
    public void A_question_is_answered_from_the_askers_abilities()
    {
        var number = AnyNumber();

        Assert.Equal(number, ActorWith(new NumberHolder(number)).AsksFor(new HeldAbilityValue()));
    }

    // Breaks if an attempted task is not performed, or not by this actor.
    [Fact]
    public void A_task_is_performed_by_the_actor_who_attempts_it()
    {
        var actor = new Actor();
        var task = new RecordingTask();

        actor.AttemptsTo(task);

        Assert.Same(actor, task.Performer);
    }

    // Breaks if a missing ability gives null or a default instead of saying which one is missing.
    [Fact]
    public void A_missing_ability_is_refused_by_name()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new Actor().Using<IHoldNumber>());

        Assert.Contains(nameof(IHoldNumber), error.Message);
    }

    // Breaks if one of two abilities that both fit is picked silently.
    [Fact]
    public void Two_abilities_that_both_fit_are_refused_by_name()
    {
        var actor = ActorWith(new NumberHolder(AnyNumber()), new DuplicateAbility());

        var error = Assert.Throws<InvalidOperationException>(() => actor.Using<IHoldNumber>());

        Assert.Contains(nameof(IHoldNumber), error.Message);
    }

    // Breaks if a second ability of a class overwrites or hides the first.
    [Fact]
    public void A_second_ability_of_the_same_class_is_refused_by_name()
    {
        var actor = ActorWith(new NumberHolder(AnyNumber()));

        var error = Assert.Throws<InvalidOperationException>(() => actor.Can(new NumberHolder(AnyNumber())));

        Assert.Contains(nameof(NumberHolder), error.Message);
    }

    [Fact]
    public void A_null_ability_is_refused_by_name()
    {
        var error = Assert.Throws<ArgumentNullException>(() => new Actor().Can(null!));

        Assert.Equal("ability", error.ParamName);
    }

    // Breaks if performing, asking or finding an ability allocates, which a bot would pay for on every tick.
    [Fact]
    public void A_reused_step_costs_no_allocation()
    {
        var actor = ActorWith(new NumberHolder(AnyNumber()));
        var task = new RecordingTask();
        var question = new HeldAbilityValue();
        void Turn()
        {
            actor.AttemptsTo(task);
            actor.AsksFor(question);
        }
        Turn(); // the first call may set things up
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (int i = 0; i < 100; i++) Turn();

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
