using TowerDefense.Patterns.Memento;
using TowerDefense.Patterns.Observer;
using TowerDefense.Patterns.Strategy;
using TowerDefense.Towers;
using Xunit;

namespace TowerDefense.Checks;

public sealed class MementoTests
{
    [Fact]
    public void RestoreRebuildsTheSavedSessionTowersAndOccupancy()
    {
        var world = new GameWorld(new EnemyEvents());
        ITower tower = new SkinTowerDecorator(new DamageTowerDecorator(
            new RangeTowerDecorator(new Tower(GameWorld.CellCenter(1, 1)))));
        tower.TargetingStrategy = new LowestHealthStrategy();
        world.Towers.Add(tower);
        world.Map.BuildTower(1, 1);
        world.Session.TrySpendGold(100);
        world.Session.RewardEnemy(15);
        world.Session.LoseLife();
        world.Session.BeginWave();
        world.Session.CompleteWave();
        var slot = new SaveSlot();
        IGameOriginator originator = world;
        slot.Save(originator);

        world.Towers.Clear();
        world.Map.BuildTower(0, 0);
        world.Session.TrySpendGold(50);
        world.StartWave();
        world.Update(0);
        Assert.NotEmpty(world.Enemies);
        Assert.True(slot.Load(originator));

        Assert.Equal(125, world.Session.Gold);
        Assert.Equal(9, world.Session.Lives);
        Assert.Equal(1, world.Session.WaveNumber);
        Assert.Equal(1, world.Session.DefeatedEnemies);
        Assert.False(world.Session.WaveInProgress);
        Assert.Empty(world.Enemies);
        ITower restored = Assert.Single(world.Towers);
        Assert.NotSame(tower, restored);
        Assert.Equal(tower.Position, restored.Position);
        Assert.Equal(tower.Upgrades, restored.Upgrades);
        Assert.Equal(40, restored.Damage);
        Assert.Equal(210, restored.Range);
        Assert.Equal("Lowest HP", restored.TargetingStrategy.Name);
        Assert.Equal(tower.CoreColor, restored.CoreColor);
        Assert.True(world.Map.Occupied[1, 1]);
        Assert.False(world.Map.Occupied[0, 0]);
        Assert.True(world.StartWave());
        Assert.Equal(2, world.Session.WaveNumber);
    }

    [Fact]
    public void LaterChangesAndRepeatedLoadsDoNotChangeTheSnapshot()
    {
        var world = new GameWorld(new EnemyEvents());
        ITower tower = new Tower(GameWorld.CellCenter(1, 1));
        world.Towers.Add(tower);
        var slot = new SaveSlot();
        slot.Save(world);

        tower.TargetingStrategy = new LowestHealthStrategy();
        world.Towers[0] = new DamageTowerDecorator(tower);
        world.Session.TrySpendGold(80);
        slot.Load(world);
        Assert.Equal(25, world.Towers[0].Damage);
        Assert.Equal("Nearest", world.Towers[0].TargetingStrategy.Name);
        Assert.Equal(180, world.Session.Gold);

        world.Towers[0].TargetingStrategy = new ClosestToBaseStrategy();
        world.Towers.Clear();
        slot.Load(world);
        Assert.Single(world.Towers);
        Assert.Equal("Nearest", world.Towers[0].TargetingStrategy.Name);
    }

    [Fact]
    public void SavingDuringAWaveIsRejectedAndThePreviousSaveSurvives()
    {
        var world = new GameWorld(new EnemyEvents());
        var slot = new SaveSlot();
        Assert.False(slot.Load(world));
        slot.Save(world);
        world.StartWave();

        Assert.Throws<InvalidOperationException>(() => slot.Save(world));
        Assert.True(slot.Load(world));
        Assert.False(world.Session.WaveInProgress);
        Assert.Equal(0, world.Session.WaveNumber);
        slot.Clear();
        Assert.False(slot.Load(world));
    }
}
