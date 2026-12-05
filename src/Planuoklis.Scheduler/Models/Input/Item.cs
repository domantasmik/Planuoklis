namespace Planuoklis.Scheduler;

// Anything that can take time on the grid: fixed (work, an exam) or flexible (a task, a habit).
public abstract record Item
{
    public required string Id { get; init; }
}
