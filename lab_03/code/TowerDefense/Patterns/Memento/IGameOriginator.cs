namespace TowerDefense.Patterns.Memento;

public interface IGameOriginator
{
    IGameSnapshot CreateSnapshot();
    void Restore(IGameSnapshot snapshot);
}
