using System.Numerics;
using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Strategy;

public sealed class ClosestToBaseStrategy : TargetingStrategy
{
    public override string Name => "Closest to base";

    protected override float GetPriority(Vector2 position, IEnemy enemy) => enemy.RemainingDistance;
}
