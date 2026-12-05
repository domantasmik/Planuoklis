namespace Planuoklis.Scheduler;

// The user's settings. Tasks and habits are placed only between DayStart and DayEnd.
public sealed record Settings
{
    public TimeOnly DayStart { get; init; } = new TimeOnly(7, 0);
    public TimeOnly DayEnd { get; init; } = new TimeOnly(22, 0);
}
