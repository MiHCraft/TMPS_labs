using System.Numerics;
using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Strategy;

public interface ITargetingStrategy
{
    string Name { get; }
    IEnemy? SelectTarget(Vector2 position, float range, IReadOnlyList<IEnemy> enemies);
}
