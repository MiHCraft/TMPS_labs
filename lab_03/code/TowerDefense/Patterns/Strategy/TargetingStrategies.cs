namespace TowerDefense.Patterns.Strategy;

public static class TargetingStrategies
{
    // New public, parameterless strategy classes appear in the menu automatically.
    public static IReadOnlyList<ITargetingStrategy> Discover()
    {
        return typeof(ITargetingStrategy).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(ITargetingStrategy).IsAssignableFrom(type))
            .Select(type => (ITargetingStrategy)Activator.CreateInstance(type)!)
            .OrderBy(strategy => strategy.Name)
            .ToArray();
    }
}
