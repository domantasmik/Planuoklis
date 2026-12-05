namespace Planuoklis.Scheduler;

// A habit, e.g. gym 3 times a week, 60 min each.
public sealed record RecurringFlexible : Flexible
{
    public required int TimesPerWeek { get; init; }
}
