using System.Numerics;
using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Strategy;

public sealed class NearestEnemyStrategy : TargetingStrategy
{
    public override string Name => "Nearest";

    protected override float GetPriority(Vector2 position, IEnemy enemy)
        => Vector2.Distance(position, enemy.Position);
}
