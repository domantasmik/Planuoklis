namespace Planuoklis.Scheduler;

// The user's settings. Tasks and habits are placed only between DayStart and DayEnd.
public sealed record Settings
{
    public TimeOnly DayStart { get; init; } = new TimeOnly(7, 0);
    public TimeOnly DayEnd { get; init; } = new TimeOnly(22, 0);

    // Most minutes of tasks and habits per day, e.g. 480 = 8 h. Empty = no limit.
    public int? DailyLimitMinutes { get; init; }
}
