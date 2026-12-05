namespace Planuoklis.Scheduler;

// A task done once, e.g. write the report, 120 min, by Monday 23:59.
public sealed record OneTimeFlexible : Flexible
{
    public DateTime? Deadline { get; init; }

    // IDs of tasks that must be finished before this one starts, e.g. "send report" depends on ["write report"].
    public string[] DependsOn { get; init; } = [];
}
