namespace Planuoklis.Scheduler;

// HR12: a task must end by the "no tasks after" time of that day, e.g. 21:00.
// Habits and clients without the setting always pass.
public sealed class HR12NoTasksAfter : IHardRule
{
    public string Id => "HR12";
    public string Description => "must end by the no-tasks-after time";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        if (item is not OneTimeFlexible || settings.NoTasksAfter is null)
            return true;

        DateTime latestEnd = DateOnly.FromDateTime(start).ToDateTime(settings.NoTasksAfter.Value);
        return end <= latestEnd;
    }
}
