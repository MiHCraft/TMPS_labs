using System.Numerics;
using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Strategy;

public sealed class LowestHealthStrategy : TargetingStrategy
{
    public override string Name => "Lowest HP";

    protected override float GetPriority(Vector2 position, IEnemy enemy) => enemy.Health;
}
