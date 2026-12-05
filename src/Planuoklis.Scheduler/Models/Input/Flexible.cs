namespace Planuoklis.Scheduler;

// Something the algorithm finds a time for. Minutes = how long one block of it takes.
public abstract record Flexible : Item
{
    public required int Minutes { get; init; }
    public Priority Priority { get; init; } = Priority.Medium;
}
