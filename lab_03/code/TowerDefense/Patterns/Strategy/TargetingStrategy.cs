using System.Numerics;
using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Strategy;

public abstract class TargetingStrategy : ITargetingStrategy
{
    public abstract string Name { get; }
    protected abstract float GetPriority(Vector2 position, IEnemy enemy);

    public IEnemy? SelectTarget(Vector2 position, float range, IReadOnlyList<IEnemy> enemies)
    {
        IEnemy? target = null;
        float bestPriority = float.PositiveInfinity;

        foreach (IEnemy enemy in enemies)
        {
            if (enemy.IsDead || enemy.HasReachedEnd
                || Vector2.Distance(position, enemy.Position) > range)
                continue;

            float priority = GetPriority(position, enemy);
            if (priority <= bestPriority)
            {
                bestPriority = priority;
                target = enemy;
            }
        }

        return target;
    }
}
