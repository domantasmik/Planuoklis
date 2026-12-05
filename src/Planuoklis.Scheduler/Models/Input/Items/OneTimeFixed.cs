namespace Planuoklis.Scheduler;

// Busy time on one date, e.g. an exam on Wed 10:00–13:00.
public sealed record OneTimeFixed : Fixed
{
    public required DateTime Start { get; init; }
    public required DateTime End { get; init; }
}
