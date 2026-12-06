using Planuoklis.Scheduler;

namespace Planuoklis.App;

// One client's saved data: their settings and everything they entered, one list per item kind.
public sealed record ClientData
{
    public Settings Settings { get; init; } = new Settings();
    public List<RecurringFixed> RecurringFixedItems { get; init; } = [];
    public List<OneTimeFixed> OneTimeFixedItems { get; init; } = [];
    public List<RecurringFlexible> RecurringFlexibleItems { get; init; } = [];
    public List<OneTimeFlexible> OneTimeFlexibleItems { get; init; } = [];
}
