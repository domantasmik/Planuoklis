namespace Planuoklis.Scheduler;

// HR11: a habit is placed at most once per day, e.g. gym 3× a week goes on 3 different days.
// Tasks always pass.
public sealed class HR11HabitOncePerDay : IHardRule
{
    public string Id => "HR11";
    public string Description => "a habit only once per day";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        if (item is not RecurringFlexible habit)
            return true;

        return !grid.IsOnDay(habit, DateOnly.FromDateTime(start));
    }
}
