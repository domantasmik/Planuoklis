namespace Planuoklis.Scheduler;

// One stretch of time on the grid that belongs to one item, e.g. report Mon 07:00–09:00.
public sealed record Block
{
    public required Item Item { get; init; }
    public required DateTime Start { get; init; }
    public required DateTime End { get; init; }
}
