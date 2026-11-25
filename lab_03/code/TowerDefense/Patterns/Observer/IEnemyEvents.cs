using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Observer;

public interface IEnemyEvents
{
    void Subscribe(IEnemyDefeatedObserver observer);
    void Unsubscribe(IEnemyDefeatedObserver observer);
    void NotifyDefeated(IEnemy enemy);
}
