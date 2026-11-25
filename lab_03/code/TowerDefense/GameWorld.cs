using System.Numerics;
using TowerDefense.Enemies;
using TowerDefense.Map;
using TowerDefense.Patterns.Memento;
using TowerDefense.Patterns.Observer;
using TowerDefense.Patterns.Strategy;
using TowerDefense.Towers;

namespace TowerDefense;

public sealed class GameWorld : IGameOriginator
{
    public const int CellSize = 60;
    public const int GridX = 140;
    public const int GridY = 100;

    private readonly IEnemyEvents events;
    private readonly Vector2[] waypoints;
    private EnemyWave? wave;

    public GameSession Session { get; } = GameSession.Instance;
    public GameMap Map { get; } = new MapBuilder()
        .SetSize(8, 12)
        .AddHorizontalRoad(2, 0, 4)
        .AddVerticalRoad(4, 2, 5)
        .AddHorizontalRoad(5, 4, 11)
        .Build();

    public List<ITower> Towers { get; } = [];
    public List<IEnemy> Enemies { get; } = [];
    public bool CanSave => !Session.WaveInProgress && !Session.IsFinished;

    public GameWorld(IEnemyEvents events)
    {
        this.events = events;
        waypoints = Map.Path.Select(cell => CellCenter(cell.row, cell.col)).ToArray();
        Reset();
    }

    public static Vector2 CellCenter(int row, int col)
        => new(GridX + col * CellSize + CellSize / 2, GridY + row * CellSize + CellSize / 2);

    public void Reset()
    {
        Session.Reset();
        Array.Clear(Map.Occupied);
        Towers.Clear();
        Enemies.Clear();
        wave = null;
    }

    public bool StartWave()
    {
        if (!Session.BeginWave())
            return false;

        wave = new EnemyWave(Session.WaveNumber, waypoints);
        return true;
    }

    public void Update(float deltaTime)
    {
        if (Session.IsFinished)
            return;

        wave?.Update(deltaTime, Enemies);
        foreach (IEnemy enemy in Enemies)
            enemy.Update(deltaTime);
        foreach (ITower tower in Towers)
            tower.Update(deltaTime, Enemies);

        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            IEnemy enemy = Enemies[i];
            if (enemy.IsDead)
            {
                Enemies.RemoveAt(i);
                events.NotifyDefeated(enemy);
            }
            else if (enemy.HasReachedEnd)
            {
                Session.LoseLife();
                Enemies.RemoveAt(i);
            }
        }

        if (wave != null && wave.AllEnemiesSpawned && Enemies.Count == 0)
        {
            Session.CompleteWave();
            wave = null;
            // Planning snapshots contain towers ready for the next wave.
            foreach (ITower tower in Towers)
                tower.AdvanceTime(tower.AttackInterval);
        }
    }

    public IGameSnapshot CreateSnapshot()
    {
        if (!CanSave)
            throw new InvalidOperationException("Save between waves.");

        TowerState[] towers = Towers.Select(tower => new TowerState(
            tower.Position, tower.Upgrades, tower.TargetingStrategy.GetType())).ToArray();
        return new Snapshot(Session.Capture(), towers);
    }

    public void Restore(IGameSnapshot snapshot)
    {
        if (snapshot is not Snapshot saved)
            throw new ArgumentException("Unknown game snapshot.", nameof(snapshot));

        // Rebuild first so the saved objects are never reused as live mutable state.
        ITower[] towers = saved.Towers.Select(state =>
        {
            ITower tower = TowerShop.Restore(state.Position, state.Upgrades);
            tower.TargetingStrategy = (ITargetingStrategy)Activator.CreateInstance(state.StrategyType)!;
            return tower;
        }).ToArray();

        Reset();
        Session.Restore(saved.Session);
        Towers.AddRange(towers);
        foreach (ITower tower in Towers)
        {
            int row = (int)((tower.Position.Y - GridY) / CellSize);
            int col = (int)((tower.Position.X - GridX) / CellSize);
            Map.BuildTower(row, col);
        }
    }

    private sealed record TowerState(Vector2 Position, TowerUpgrade Upgrades, Type StrategyType);
    private sealed record Snapshot(GameSession.SessionSnapshot Session, TowerState[] Towers) : IGameSnapshot;
}
