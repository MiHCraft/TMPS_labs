namespace TowerDefense.Patterns.Memento;

public sealed class SaveSlot
{
    private IGameSnapshot? snapshot;

    public void Save(IGameOriginator game) => snapshot = game.CreateSnapshot();

    public bool Load(IGameOriginator game)
    {
        if (snapshot == null)
            return false;

        game.Restore(snapshot);
        return true;
    }

    public void Clear() => snapshot = null;
}
