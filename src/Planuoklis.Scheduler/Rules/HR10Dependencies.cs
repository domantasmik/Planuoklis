namespace Planuoklis.Scheduler;

// HR10: a task starts only after every task it depends on is on the grid and has ended.
// A dependency that didn't fit blocks the task too. Habits have no dependencies and always pass.
public sealed class HR10Dependencies : IHardRule
{
    public string Id => "HR10";
    public string Description => "must start after the tasks it depends on";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        if (item is not OneTimeFlexible task)
            return true;

        foreach (string dependencyId in task.DependsOn)
        {
            DateTime? dependencyEnd = grid.EndOf(dependencyId);
            if (dependencyEnd is null || dependencyEnd.Value > start)
                return false;
        }

        return true;
    }
}
