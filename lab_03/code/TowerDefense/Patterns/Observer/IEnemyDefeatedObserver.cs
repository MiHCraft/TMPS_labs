using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Observer;

public interface IEnemyDefeatedObserver
{
    void OnEnemyDefeated(IEnemy enemy);
}
