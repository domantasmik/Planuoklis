namespace Planuoklis.Scheduler.Tests;

// Only Monday 07:00–22:00 is planned.
public class HR3WindowTests
{
    private static Plan PlanMonday(params Item[] items)
    {
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = new DateTime(2026, 10, 12, 0, 0, 0),
            PlanUntil = new DateTime(2026, 10, 13, 0, 0, 0),
            Items = items,
        };
        return new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);
    }

    // Free day, gym only 17:00–22:00 → placed at 17:00, not at 07:00.
    // Catches: the window being ignored: greedy would take the earliest time, 07:00.
    [Fact]
    public void Item_is_placed_inside_its_window()
    {
        RecurringFlexible gym = new RecurringFlexible
        {
            Id = "gym",
            Minutes = 60,
            TimesPerWeek = 1,
            WindowStart = new TimeOnly(17, 0),
            WindowEnd = new TimeOnly(22, 0),
        };

        Plan plan = PlanMonday(gym);

        Block block = Assert.Single(plan.Grid.Blocks());
        Assert.Equal(new DateTime(2026, 10, 12, 17, 0, 0), block.Start);
        Assert.Empty(plan.NotPlaced);
    }

    // Busy 17:00–22:00, task only 17:00–18:00. The morning is free but outside the window → blocked by HR3.
    // Catches: free time outside the window being used, or a wrong reason.
    [Fact]
    public void Item_whose_window_is_taken_is_blocked_by_HR3()
    {
        RecurringFixed evening = new RecurringFixed
        {
            Id = "evening",
            Weekdays = [DayOfWeek.Monday],
            StartTime = new TimeOnly(17, 0),
            EndTime = new TimeOnly(22, 0),
        };
        OneTimeFlexible call = new OneTimeFlexible
        {
            Id = "call",
            Minutes = 60,
            WindowStart = new TimeOnly(17, 0),
            WindowEnd = new TimeOnly(18, 0),
        };

        Plan plan = PlanMonday(evening, call);

        Unplaced unplaced = Assert.Single(plan.NotPlaced);
        Assert.Equal(call, unplaced.Item);
        Assert.Equal(UnplacedCause.BlockedByRules, unplaced.Cause);
        Assert.Equal(["HR3"], unplaced.RuleIds);
    }
}
