using TowerDefense;
using TowerDefense.Input;
using TowerDefense.Patterns.Strategy;

Game.Run(new RaylibInputAdapter(), TargetingStrategies.Discover());
