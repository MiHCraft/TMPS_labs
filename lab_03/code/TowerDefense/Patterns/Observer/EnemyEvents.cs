using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Observer;

public sealed class EnemyEvents : IEnemyEvents
{
    private readonly List<IEnemyDefeatedObserver> observers = [];

    public void Subscribe(IEnemyDefeatedObserver observer)
    {
        if (!observers.Contains(observer))
            observers.Add(observer);
    }

    public void Unsubscribe(IEnemyDefeatedObserver observer) => observers.Remove(observer);

    public void NotifyDefeated(IEnemy enemy)
    {
        // A subscriber can change subscriptions during a notification.
        foreach (IEnemyDefeatedObserver observer in observers.ToArray())
            observer.OnEnemyDefeated(enemy);
    }
}
