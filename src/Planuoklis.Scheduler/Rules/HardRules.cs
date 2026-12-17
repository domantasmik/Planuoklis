namespace Planuoklis.Scheduler;

// The one place that lists the hard rules. A new rule = one new class + one line here.
public static class HardRules
{
    public static IHardRule[] All() =>
    [
        new HR3Window(),
        new HR6Break(),
        new HR8DailyLimit(),
        new HR9Deadline(),
        new HR10Dependencies(),
        new HR11HabitOncePerDay(),
        new HR12NoTasksAfter(),
    ];
}
