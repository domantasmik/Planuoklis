namespace Planuoklis.Scheduler;

// Something the algorithm finds a time for. Minutes = how long one block of it takes.
public abstract record Flexible : Item
{
    public required int Minutes { get; init; }
    public Priority Priority { get; init; } = Priority.Medium;

    // Optional time of day it may happen in, e.g. gym only 17:00–22:00. Both empty = any time.
    public TimeOnly? WindowStart { get; init; }
    public TimeOnly? WindowEnd { get; init; }
}
