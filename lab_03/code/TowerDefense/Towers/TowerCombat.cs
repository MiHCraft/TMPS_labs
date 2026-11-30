using TowerDefense.Enemies;

namespace TowerDefense.Towers;

public static class TowerCombat
{
    public static void Update(this ITower tower, float deltaTime, IReadOnlyList<IEnemy> enemies)
    {
        tower.AdvanceTime(deltaTime);

        if (!tower.CanShoot)
            return;

        IEnemy? target = tower.TargetingStrategy.SelectTarget(tower.Position, tower.Range, enemies);

        if (target == null)
            return;

        target.TakeDamage(tower.Damage);
        tower.RecordShot(target.Position, tower.AttackInterval);
    }
}
