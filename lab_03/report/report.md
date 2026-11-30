# Tower Defense

## Introduction

Laboratory Work No. 3 adds Memento, Strategy and Observer to the Tower Defense
game from Lab 2. Enemies follow a road toward the player's base. The player
spends gold on towers and upgrades, then starts a wave. Towers choose targets
and attack automatically.

The new features let the player save a preparation, switch a tower's target
priority, and turn reward notifications on or off. The game is written in C#
with Raylib-cs.

## Small assumptions

A save can be created between waves while the game is still in progress.
There is one in-memory save slot. Loading restores gold, lives, completed-wave
progress, kills, tower positions, upgrades and targeting strategies. The player
can load during combat or after a defeat to retry from that preparation.

Each tower has its own targeting strategy. All strategies consider living
enemies inside the tower's effective range. Targets can be prioritized by
distance to the tower, health, or remaining road distance to the base.

An enemy defeat has two subscribers. One adds gold and increments the kill
count. The other creates a short reward message above the enemy's position.
The notification subscriber can be removed and added during play.

## Design the classes

### Memento

The player may want to repeat a wave after a failed defense. A planning
snapshot preserves the resources and towers that existed before the wave.
The snapshot must survive later purchases, strategy changes and repeated loads.

#### Class diagram

```mermaid
classDiagram
    class IGameOriginator {
        <<interface>>
        +CreateSnapshot() IGameSnapshot
        +Restore(IGameSnapshot snapshot)
    }
    class GameWorld {
        <<Originator>>
        +CreateSnapshot() IGameSnapshot
        +Restore(IGameSnapshot snapshot)
    }
    class IGameSnapshot {
        <<interface>>
    }
    class Snapshot {
        <<Memento>>
    }
    class SaveSlot {
        <<Caretaker>>
        -IGameSnapshot snapshot
        +Save(IGameOriginator game)
        +Load(IGameOriginator game) bool
        +Clear()
    }
    IGameOriginator <|.. GameWorld
    IGameSnapshot <|.. Snapshot
    GameWorld ..> Snapshot : creates and reads private nested type
    SaveSlot o-- IGameSnapshot : stores opaque token
    SaveSlot ..> IGameOriginator : saves and restores
```

`Snapshot` is a private nested record inside `GameWorld`. The save slot can
hold it through `IGameSnapshot`, which exposes no state. The private tower
records contain position, upgrade flags and strategy type, and loading
reconstructs fresh towers and strategies.

#### Code snippet

```csharp
public IGameSnapshot CreateSnapshot()
{
    if (!CanSave)
        throw new InvalidOperationException("Save between waves.");

    TowerState[] towers = Towers.Select(tower => new TowerState(
        tower.Position, tower.Upgrades, tower.TargetingStrategy.GetType())).ToArray();
    return new Snapshot(Session.Capture(), towers);
}

private sealed record TowerState(Vector2 Position, TowerUpgrade Upgrades, Type StrategyType);
private sealed record Snapshot(GameSession.SessionSnapshot Session, TowerState[] Towers) : IGameSnapshot;
```

The originator creates new value records for the snapshot. The caretaker
only calls the originator interface, and `Restore` rebuilds towers before
replacing the current preparation. [GameWorld.cs](../code/TowerDefense/GameWorld.cs) · [SaveSlot.cs](../code/TowerDefense/Patterns/Memento/SaveSlot.cs)

#### Unit tests

- `RestoreRebuildsTheSavedSessionTowersAndOccupancy` checks resources,
  wave number, kills, all three upgrades, targeting strategy and occupied
  cells after loading over an active wave. It also starts the next wave.
- `LaterChangesAndRepeatedLoadsDoNotChangeTheSnapshot` changes the live
  tower's strategy and upgrades, clears the tower list, and loads repeatedly.
  Each load returns the original preparation.
- `SavingDuringAWaveIsRejectedAndThePreviousSaveSurvives` verifies the
  between-wave boundary, an empty slot, and clearing the slot.

[MementoTests.cs](../code/TowerDefense.Checks/MementoTests.cs)

```text
  Passed TowerDefense.Checks.MementoTests.SavingDuringAWaveIsRejectedAndThePreviousSaveSurvives [< 1 ms]
  Passed TowerDefense.Checks.MementoTests.LaterChangesAndRepeatedLoadsDoNotChangeTheSnapshot [< 1 ms]
  Passed TowerDefense.Checks.MementoTests.RestoreRebuildsTheSavedSessionTowersAndOccupancy [< 1 ms]
```

### Strategy

The same tower can use different targeting algorithms during a wave. The
player hovers over it and presses T to cycle between `Nearest`, `Lowest HP`
and `Closest to base`. Changing the strategy preserves its upgrades and
current attack cooldown.

#### Class diagram

```mermaid
classDiagram
    class ITower {
        <<interface>>
        +ITargetingStrategy TargetingStrategy
    }
    class Tower {
        <<Context>>
        +ITargetingStrategy TargetingStrategy
    }
    class TowerCombat {
        <<Client>>
        +Update(ITower tower, float deltaTime, IReadOnlyList~IEnemy~ enemies)$
    }
    class ITargetingStrategy {
        <<interface>>
        +string Name
        +SelectTarget(Vector2 position, float range, IReadOnlyList~IEnemy~ enemies) IEnemy
    }
    class TargetingStrategy {
        <<abstract>>
        +SelectTarget(Vector2 position, float range, IReadOnlyList~IEnemy~ enemies) IEnemy
        #GetPriority(Vector2 position, IEnemy enemy) float
    }
    class NearestEnemyStrategy {
        <<ConcreteStrategy>>
        #GetPriority(Vector2 position, IEnemy enemy) float
    }
    class LowestHealthStrategy {
        <<ConcreteStrategy>>
        #GetPriority(Vector2 position, IEnemy enemy) float
    }
    class ClosestToBaseStrategy {
        <<ConcreteStrategy>>
        #GetPriority(Vector2 position, IEnemy enemy) float
    }
    ITower <|.. Tower
    Tower o-- ITargetingStrategy : current strategy
    TowerCombat ..> ITower
    TowerCombat ..> ITargetingStrategy : delegates target selection
    ITargetingStrategy <|.. TargetingStrategy
    TargetingStrategy <|-- NearestEnemyStrategy
    TargetingStrategy <|-- LowestHealthStrategy
    TargetingStrategy <|-- ClosestToBaseStrategy
```

`TargetingStrategy` shares the eligibility checks and selection loop. Each
concrete strategy supplies a priority score. Smaller scores win. Distance to
the base follows the remaining road segments, including turns.

#### Code snippet

```csharp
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
```

The combat code asks the current `ITargetingStrategy` to choose a target.
Assigning another strategy changes the next selection through the same
interface. [TowerCombat.cs](../code/TowerDefense/Towers/TowerCombat.cs) · [TargetingStrategy.cs](../code/TowerDefense/Patterns/Strategy/TargetingStrategy.cs)

#### Unit tests

- `StrategiesChooseDifferentTargetsFromTheSameEnemies` checks the expected
  target of all three algorithms against one set of enemies.
- `SwitchingStrategyOnADecoratedTowerChangesTheNextShot` switches a live,
  upgraded tower from nearest to lowest health and verifies actual damage.
- `EveryStrategyIgnoresDeadEscapedAndOutOfRangeEnemies` checks eligibility
  and the empty-result case for every discovered strategy.
- `ClosestToBaseUsesTheRoadDistanceThroughCorners` checks a road where
  remaining route length and direct distance give different priorities.

[StrategyTests.cs](../code/TowerDefense.Checks/StrategyTests.cs)

```text
  Passed TowerDefense.Checks.StrategyTests.ClosestToBaseUsesTheRoadDistanceThroughCorners [< 1 ms]
  Passed TowerDefense.Checks.StrategyTests.EveryStrategyIgnoresDeadEscapedAndOutOfRangeEnemies [< 1 ms]
  Passed TowerDefense.Checks.StrategyTests.SwitchingStrategyOnADecoratedTowerChangesTheNextShot [< 1 ms]
  Passed TowerDefense.Checks.StrategyTests.StrategiesChooseDifferentTargetsFromTheSameEnemies [< 1 ms]
```

### Observer

When a tower defeats an enemy, the game needs to reward the player and show
a message. `GameWorld` publishes the defeat through `IEnemyEvents`.
The subject notifies subscribed observers through `IEnemyDefeatedObserver`.

#### Class diagram

```mermaid
classDiagram
    class GameWorld {
        <<Client>>
        +Update(float deltaTime)
    }
    class IEnemyEvents {
        <<interface>>
        +Subscribe(IEnemyDefeatedObserver observer)
        +Unsubscribe(IEnemyDefeatedObserver observer)
        +NotifyDefeated(IEnemy enemy)
    }
    class EnemyEvents {
        <<Subject>>
        +Subscribe(IEnemyDefeatedObserver observer)
        +Unsubscribe(IEnemyDefeatedObserver observer)
        +NotifyDefeated(IEnemy enemy)
    }
    class IEnemyDefeatedObserver {
        <<interface>>
        +OnEnemyDefeated(IEnemy enemy)
    }
    class GoldRewardObserver {
        <<ConcreteObserver>>
        +OnEnemyDefeated(IEnemy enemy)
    }
    class RewardNotifications {
        <<ConcreteObserver>>
        +OnEnemyDefeated(IEnemy enemy)
        +Update(float deltaTime)
    }
    GameWorld ..> IEnemyEvents : publishes defeats
    IEnemyEvents <|.. EnemyEvents
    EnemyEvents o-- "*" IEnemyDefeatedObserver : subscribers
    IEnemyDefeatedObserver <|.. GoldRewardObserver
    IEnemyDefeatedObserver <|.. RewardNotifications
```

Pressing O unsubscribes or resubscribes `RewardNotifications`. The reward
observer stays subscribed, so kills continue to earn gold. The subject
keeps duplicate subscriptions out of the list and copies that list before
notification so callbacks can change subscriptions safely.

#### Code snippet

```csharp
public sealed class EnemyEvents : IEnemyEvents
{
    private readonly List<IEnemyDefeatedObserver> observers = [];

    public void Subscribe(IEnemyDefeatedObserver observer)
    {
        if (!observers.Contains(observer))
            observers.Add(observer);
    }

    public void Unsubscribe(IEnemyDefeatedObserver observer) => observers.Remove(observer);

    public void NotifyDefeated(IEnemy enemy)
    {
        // A subscriber can change subscriptions during a notification.
        foreach (IEnemyDefeatedObserver observer in observers.ToArray())
            observer.OnEnemyDefeated(enemy);
    }
}
```

The subject stores the observer interface and calls every subscriber through
it. A new reaction implements `IEnemyDefeatedObserver` and can be subscribed
without changing the notification loop. [EnemyEvents.cs](../code/TowerDefense/Patterns/Observer/EnemyEvents.cs)

#### Unit tests

- `AllSubscribedObserversReceiveTheSameEnemyAndDuplicatesAreIgnored` uses
  both concrete observers and checks gold, kills and the reward message.
- `UnsubscribedObserverStopsReceivingEventsAndCanSubscribeAgain` removes
  the notification observer, verifies that only gold changes, then subscribes
  it again and checks the next event.
- `StrategyKillNotifiesObserversOnceAndMementoRestoresTheReward` defeats an
  enemy through a tower strategy, checks both observer effects, updates again
  to exclude duplicate rewards, and loads the pre-kill snapshot.

[ObserverTests.cs](../code/TowerDefense.Checks/ObserverTests.cs)

```text
  Passed TowerDefense.Checks.ObserverTests.AllSubscribedObserversReceiveTheSameEnemyAndDuplicatesAreIgnored [5 ms]
  Passed TowerDefense.Checks.ObserverTests.UnsubscribedObserverStopsReceivingEventsAndCanSubscribeAgain [< 1 ms]
  Passed TowerDefense.Checks.ObserverTests.StrategyKillNotifiesObserversOnceAndMementoRestoresTheReward [3 ms]
```

## How the patterns work together

A saved preparation contains a decorated tower and its targeting strategy.
During combat, `TowerCombat` delegates target choice to that strategy. A kill
causes `GameWorld` to notify the observers, which change the gold and create
a message. Loading through `SaveSlot` restores the saved gold and rebuilds
the tower with the same upgrades and strategy.

## Reuse from Lab 2 and extension

The Adapter still translates Raylib input into game actions. Tower decorators
still compose range, damage and skin upgrades, and they forward the targeting
strategy to the wrapped tower. Tank factories still create shield proxies.
The map builder and game-session singleton are retained.

Behavioral pattern classes are grouped under `Patterns/Memento`,
`Patterns/Strategy` and `Patterns/Observer`. `GameWorld` contains the simulation
and owns snapshot creation, while `Game` handles input and drawing.

To add another targeting algorithm, create a public, parameterless class
implementing `ITargetingStrategy` or extending `TargetingStrategy`. A short
discovery method includes it in the runtime menu. Current strategies are
stateless. An additional observer implements `IEnemyDefeatedObserver` and is
passed to `Subscribe` through the subject interface.

## Running and verification

From `lab_03`, run the following commands with the .NET 10 SDK.

```sh
dotnet build lab_03.sln
dotnet run --project code/TowerDefense
dotnet test lab_03.sln
```

F5 saves between waves, F9 loads, T cycles the hovered tower's strategy,
and O toggles reward notifications. The save slot lasts for the current run.
[Full controls](../README.md)

There are 10 tests for the new behavioral patterns. The project also retains
the structural tests and checks four new input bindings. The run used for the
excerpts above completed with the following result.

```text
Test Run Successful.
Total tests: 34
     Passed: 34
```

A scripted check also ran the graphical game loop, bought upgrades, switched
targeting, saved, started a wave, rejected a new save during combat, loaded
the previous preparation and toggled notification subscriptions. The restored
gold and wave state matched the expected result.

## Conclusions

Restoring a saved game required deciding what belongs to a preparation.
The snapshot stores value records, and loading creates fresh towers so
purchases and strategy changes cannot corrupt an earlier save. Keeping the
save boundary between waves keeps this version small enough to explain.

Separating target choice from combat made the strategy switch a property
assignment. The event publisher also became simpler once rewards and visual
messages moved into two subscribers. If I extended the game to save during
a wave, I would add enemy positions, shield HP, spawn timers and tower
cooldowns to the snapshot.
