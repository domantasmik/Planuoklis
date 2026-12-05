namespace Planuoklis.Scheduler;

// A task done once, e.g. write the report, 120 min, by Monday 23:59.
public sealed record OneTimeFlexible : Flexible
{
    public DateTime? Deadline { get; init; }
}
