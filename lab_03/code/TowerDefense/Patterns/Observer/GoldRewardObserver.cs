using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Observer;

public sealed class GoldRewardObserver(GameSession session) : IEnemyDefeatedObserver
{
    public void OnEnemyDefeated(IEnemy enemy)
    {
        session.RewardEnemy(enemy.Reward);
        Console.WriteLine($"Observer: reward +{enemy.Reward}, gold = {session.Gold}.");
    }
}
