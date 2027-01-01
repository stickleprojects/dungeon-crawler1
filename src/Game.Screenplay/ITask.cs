namespace Game.Screenplay;

/// <summary>Something an actor does.</summary>
public interface ITask
{
    void PerformAs(Actor actor);
}
