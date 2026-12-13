namespace Planuoklis.Scheduler;

// HR9: a task with a deadline must end by the deadline.
// Habits and tasks without a deadline always pass.
public sealed class HR9Deadline : IHardRule
{
    public string Id => "HR9";
    public string Description => "must end by its deadline";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        if (item is OneTimeFlexible task && task.Deadline is not null)
            return end <= task.Deadline.Value;

        return true;
    }
}
