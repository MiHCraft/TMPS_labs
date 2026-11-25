using System.Numerics;
using TowerDefense.Enemies;
using TowerDefense.Patterns.Strategy;
using TowerDefense.Towers;
using Xunit;

namespace TowerDefense.Checks;

public sealed class StrategyTests
{
    [Fact]
    public void StrategiesChooseDifferentTargetsFromTheSameEnemies()
    {
        IEnemy near = new BasicEnemy([new Vector2(10, 0), new Vector2(500, 0)]);
        IEnemy weak = new BasicEnemy([new Vector2(50, 0), new Vector2(500, 0)]);
        IEnemy advanced = new BasicEnemy([new Vector2(80, 0), new Vector2(100, 0)]);
        weak.TakeDamage(50);
        IEnemy[] enemies = [near, weak, advanced];

        ITargetingStrategy nearest = new NearestEnemyStrategy();
        ITargetingStrategy lowestHealth = new LowestHealthStrategy();
        ITargetingStrategy closestToBase = new ClosestToBaseStrategy();
        Assert.Same(near, nearest.SelectTarget(Vector2.Zero, 100, enemies));
        Assert.Same(weak, lowestHealth.SelectTarget(Vector2.Zero, 100, enemies));
        Assert.Same(advanced, closestToBase.SelectTarget(Vector2.Zero, 100, enemies));
    }

    [Fact]
    public void SwitchingStrategyOnADecoratedTowerChangesTheNextShot()
    {
        ITower tower = new DamageTowerDecorator(new Tower(Vector2.Zero));
        IEnemy near = new BasicEnemy([new Vector2(10, 0), new Vector2(500, 0)]);
        IEnemy weak = new BasicEnemy([new Vector2(50, 0), new Vector2(500, 0)]);
        weak.TakeDamage(30);
        IEnemy[] enemies = [near, weak];

        tower.Update(0, enemies);
        Assert.Equal(20, near.Health);
        Assert.Equal(30, weak.Health);

        tower.TargetingStrategy = new LowestHealthStrategy();
        // Make the second enemy the lower-health target before the next shot.
        weak.TakeDamage(20);
        tower.Update(1, enemies);
        Assert.Equal(20, near.Health);
        Assert.True(weak.IsDead);
    }

    [Fact]
    public void EveryStrategyIgnoresDeadEscapedAndOutOfRangeEnemies()
    {
        IEnemy dead = new BasicEnemy([Vector2.Zero, new Vector2(100, 0)]);
        dead.TakeDamage(100);
        IEnemy escaped = new BasicEnemy([Vector2.Zero]);
        IEnemy far = new BasicEnemy([new Vector2(300, 0), new Vector2(301, 0)]);
        IEnemy valid = new BasicEnemy([new Vector2(20, 0), new Vector2(100, 0)]);

        foreach (ITargetingStrategy strategy in TargetingStrategies.Discover())
        {
            Assert.Same(valid, strategy.SelectTarget(Vector2.Zero, 100, [dead, escaped, far, valid]));
            Assert.Null(strategy.SelectTarget(Vector2.Zero, 100, [dead, escaped, far]));
        }
    }

    [Fact]
    public void ClosestToBaseUsesTheRoadDistanceThroughCorners()
    {
        IEnemy longRoad = new BasicEnemy([new Vector2(10, 0), new Vector2(10, 200), Vector2.Zero]);
        IEnemy shortRoad = new BasicEnemy([new Vector2(80, 0), Vector2.Zero]);
        ITargetingStrategy strategy = new ClosestToBaseStrategy();

        Assert.Same(shortRoad, strategy.SelectTarget(Vector2.Zero, 100, [longRoad, shortRoad]));
    }
}
