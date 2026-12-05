namespace Planuoklis.Scheduler;

// Busy time that repeats every week, e.g. work Mon–Fri 08:00–17:00.
public sealed record RecurringFixed : Fixed
{
    public required DayOfWeek[] Weekdays { get; init; }
    public required TimeOnly StartTime { get; init; }
    public required TimeOnly EndTime { get; init; }
}
