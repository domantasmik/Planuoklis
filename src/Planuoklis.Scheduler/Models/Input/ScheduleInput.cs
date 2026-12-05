namespace Planuoklis.Scheduler;

// Everything the planner gets for one client.
public sealed record ScheduleInput
{
    // The time to plan in. Nothing is placed before PlanFrom or after PlanUntil.
    public required DateTime PlanFrom { get; init; }
    public required DateTime PlanUntil { get; init; }

    public Settings Settings { get; init; } = new Settings();
    public Item[] Items { get; init; } = [];
}
