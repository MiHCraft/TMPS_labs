using System.Numerics;
using TowerDefense.Enemies;
using TowerDefense.Patterns.Memento;
using TowerDefense.Patterns.Observer;
using TowerDefense.Patterns.Strategy;
using TowerDefense.Towers;
using Xunit;

namespace TowerDefense.Checks;

public sealed class ObserverTests
{
    [Fact]
    public void AllSubscribedObserversReceiveTheSameEnemyAndDuplicatesAreIgnored()
    {
        GameSession session = GameSession.Instance;
        session.Reset();
        IEnemyEvents events = new EnemyEvents();
        IEnemyDefeatedObserver reward = new GoldRewardObserver(session);
        var notifications = new RewardNotifications();
        events.Subscribe(reward);
        events.Subscribe(notifications);
        events.Subscribe(reward);
        IEnemy enemy = new BasicEnemy([Vector2.Zero, Vector2.One]);

        events.NotifyDefeated(enemy);

        Assert.Equal(195, session.Gold);
        Assert.Equal(1, session.DefeatedEnemies);
        Assert.Equal("+15 gold", Assert.Single(notifications.Messages).Text);
    }

    [Fact]
    public void UnsubscribedObserverStopsReceivingEventsAndCanSubscribeAgain()
    {
        GameSession session = GameSession.Instance;
        session.Reset();
        IEnemyEvents events = new EnemyEvents();
        var notifications = new RewardNotifications();
        events.Subscribe(new GoldRewardObserver(session));
        events.Subscribe(notifications);
        events.Unsubscribe(notifications);
        IEnemy enemy = new BasicEnemy([Vector2.Zero, Vector2.One]);

        events.NotifyDefeated(enemy);
        Assert.Empty(notifications.Messages);
        Assert.Equal(195, session.Gold);

        events.Subscribe(notifications);
        events.NotifyDefeated(enemy);
        Assert.Single(notifications.Messages);
        Assert.Equal(210, session.Gold);
    }

    [Fact]
    public void StrategyKillNotifiesObserversOnceAndMementoRestoresTheReward()
    {
        IEnemyEvents events = new EnemyEvents();
        var world = new GameWorld(events);
        var notifications = new RewardNotifications();
        events.Subscribe(new GoldRewardObserver(world.Session));
        events.Subscribe(notifications);
        ITower tower = new Tower(GameWorld.CellCenter(1, 1));
        tower.TargetingStrategy = new LowestHealthStrategy();
        world.Towers.Add(tower);
        var slot = new SaveSlot();
        slot.Save(world);
        IEnemy enemy = new BasicEnemy([tower.Position, tower.Position + new Vector2(100, 0)]);
        enemy.TakeDamage(50);
        world.Enemies.Add(enemy);

        world.Update(0);
        world.Update(0);
        Assert.Equal(195, world.Session.Gold);
        Assert.Equal(1, world.Session.DefeatedEnemies);
        Assert.Single(notifications.Messages);
        Assert.Empty(world.Enemies);

        slot.Load(world);
        Assert.Equal(180, world.Session.Gold);
        Assert.Equal(0, world.Session.DefeatedEnemies);
        Assert.Equal("Lowest HP", world.Towers[0].TargetingStrategy.Name);
    }
}
