# Tower Defense — Lab 3

The game continues Lab 2 with Memento, Strategy and Observer. It uses C#,
.NET 10, Raylib-cs and xUnit.

## Build and run

Run these commands from `lab_03`.

```sh
dotnet build lab_03.sln
dotnet run --project code/TowerDefense
```

## Tests

```sh
dotnet test lab_03.sln
```

There are 34 test cases, including 10 tests for the new behavioral patterns
and the checks retained from Lab 2. The first build restores NuGet packages.

## Controls

| Input | Action |
| --- | --- |
| Left click | Build a tower for 60 gold |
| Space | Start the next wave |
| P | Pause or continue |
| R | Restart and clear the save slot |
| 1 while hovering a tower | Buy range for 30 gold |
| 2 while hovering a tower | Buy single-target damage for 40 gold |
| 3 while hovering a tower | Buy a cosmetic skin for 15 gold |
| T while hovering a tower | Cycle its targeting strategy |
| F5 | Save the current preparation between waves |
| F9 | Restore the save, including during a wave or after losing |
| O | Subscribe or unsubscribe visual reward notifications |
| Esc | Exit |

On some keyboards, use Fn with F5 and F9.

The save slot lives in memory for the current run. It stores gold, lives,
completed-wave progress, kills, towers, their upgrades and targeting strategies.
Loading discards the current wave and rebuilds the saved preparation.

## Code to explain at the defense

- `Patterns/Memento` contains the opaque snapshot interface and save slot.
  `GameWorld` creates and restores its private snapshot.
- `Patterns/Strategy` contains the shared targeting interface and three strategies.
  `TowerCombat` delegates target selection to the tower's current strategy.
- `Patterns/Observer` contains the subject, observer interface and two subscribers.
  Killing an enemy rewards gold and creates a short visual notification.
  Pressing O only toggles the notification subscriber.
- `Game.cs` handles input and drawing. `GameWorld.cs` runs the simulation.
- `TowerDefense.Checks` contains tests for both labs.

A new public, parameterless targeting strategy is discovered automatically.
For the current strategy contract, instances contain no mutable state.
To add a new reaction to a defeat, implement `IEnemyDefeatedObserver`
and subscribe its instance through `IEnemyEvents`.

[Report](report/report.md)
