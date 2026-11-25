using System.Numerics;
using TowerDefense.Enemies;

namespace TowerDefense.Patterns.Observer;

public sealed class RewardNotifications : IEnemyDefeatedObserver
{
    private readonly List<RewardMessage> messages = [];
    public IReadOnlyList<RewardMessage> Messages => messages;

    public void OnEnemyDefeated(IEnemy enemy)
    {
        messages.Add(new RewardMessage(enemy.Position, $"+{enemy.Reward} gold", 1.5f));
        Console.WriteLine($"Observer: show +{enemy.Reward} at {enemy.Position}.");
    }

    public void Update(float deltaTime)
    {
        for (int i = messages.Count - 1; i >= 0; i--)
        {
            RewardMessage message = messages[i];
            if (message.SecondsLeft <= deltaTime)
                messages.RemoveAt(i);
            else
                messages[i] = message with { SecondsLeft = message.SecondsLeft - deltaTime };
        }
    }

    public void Clear() => messages.Clear();
}

public sealed record RewardMessage(Vector2 Position, string Text, float SecondsLeft);
