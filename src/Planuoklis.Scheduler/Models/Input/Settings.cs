namespace Planuoklis.Scheduler;

// The user's settings. Tasks and habits are placed only between DayStart and DayEnd.
public sealed record Settings
{
    public TimeOnly DayStart { get; init; } = new TimeOnly(7, 0);
    public TimeOnly DayEnd { get; init; } = new TimeOnly(22, 0);

    // The size of one grid cell. Every time must lie on it (07:00, 07:15 …) and every duration be a multiple of it.
    // Must divide an hour evenly: 5, 10, 15, 20, 30 or 60.
    public int CellMinutes { get; init; } = 15;

    // Most minutes of tasks and habits per day, e.g. 480 = 8 h. Empty = no limit.
    public int? DailyLimitMinutes { get; init; }

    // Free time required before and after every task or habit block, e.g. 15. 0 = no break.
    public int BreakMinutes { get; init; }

    // Latest time a task may end, e.g. 21:00. Empty = no such limit. Habits are not affected.
    public TimeOnly? NoTasksAfter { get; init; }
}
