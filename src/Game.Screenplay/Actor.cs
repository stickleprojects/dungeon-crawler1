using System;
using System.Collections.Generic;

namespace Game.Screenplay;

/// <summary>Performs tasks and asks questions with the abilities it was given. None of this allocates once it is set up.</summary>
public sealed class Actor
{
    readonly List<IAbility> _abilities = [];

    /// <summary>Gives the actor an ability. One of each class: a second would leave it unclear which is used.</summary>
    public void Can(IAbility ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        foreach (var held in _abilities)
            if (held.GetType() == ability.GetType())
                throw new InvalidOperationException($"the actor already has the ability {ability.GetType().Name}");
        _abilities.Add(ability);
    }

    /// <summary>The one ability that is a <typeparamref name="T"/>, which may be an interface, so that a task need not know which.</summary>
    public T Using<T>() where T : class, IAbility
    {
        T? found = null;
        foreach (var held in _abilities)
        {
            if (held is not T match) continue;
            if (found != null) throw new InvalidOperationException($"the actor has more than one ability that is a {typeof(T).Name}");
            found = match;
        }
        return found ?? throw new InvalidOperationException($"the actor has no ability {typeof(T).Name}");
    }

    public void AttemptsTo(ITask task) => task.PerformAs(this);

    public T AsksFor<T>(IQuestion<T> question) => question.RequestAs(this);
}
