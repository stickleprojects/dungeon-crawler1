namespace Game.Screenplay;

/// <summary>Something an actor can find out. Asking changes nothing.</summary>
public interface IQuestion<out T>
{
    T RequestAs(Actor actor);
}
