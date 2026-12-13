namespace Planuoklis.Scheduler.Tests;

// Only Monday 07:00–22:00 is planned, with a 15-minute break around every task.
public class HR6BreakTests
{
    private static RecurringFixed Busy(string id, int fromHour, int toHour) => new RecurringFixed
    {
        Id = id,
        Weekdays = [DayOfWeek.Monday],
        StartTime = new TimeOnly(fromHour, 0),
        EndTime = new TimeOnly(toHour, 0),
    };

    private static Plan PlanMonday(params Item[] items)
    {
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = new DateTime(2026, 10, 12, 0, 0, 0),
            PlanUntil = new DateTime(2026, 10, 13, 0, 0, 0),
            Settings = new Settings { BreakMinutes = 15 },
            Items = items,
        };
        return new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);
    }

    // Work 09:00–17:00, report 120 min. 07:00–09:00 would end right when work starts → placed 17:15–19:15.
    // Catches: blocks placed right against busy time, with no break.
    [Fact]
    public void Block_keeps_a_break_from_busy_time()
    {
        OneTimeFlexible report = new OneTimeFlexible { Id = "report", Minutes = 120 };

        Plan plan = PlanMonday(Busy("work", 9, 17), report);

        Block block = Assert.Single(plan.Grid.Blocks(), block => block.Item == report);
        Assert.Equal(new DateTime(2026, 10, 12, 17, 15, 0), block.Start);
        Assert.Empty(plan.NotPlaced);
    }

    // Busy 08:00–17:00 and 18:00–22:00, task 60 min. The free hours 07–08 and 17–18 leave no room for a break.
    // Catches: gaps that fit exactly being used when a break is required.
    [Fact]
    public void Block_without_room_for_a_break_is_blocked_by_HR6()
    {
        OneTimeFlexible task = new OneTimeFlexible { Id = "task", Minutes = 60 };

        Plan plan = PlanMonday(Busy("work", 8, 17), Busy("evening", 18, 22), task);

        Unplaced unplaced = Assert.Single(plan.NotPlaced);
        Assert.Equal(task, unplaced.Item);
        Assert.Equal(UnplacedCause.BlockedByRules, unplaced.Cause);
        Assert.Equal(["HR6"], unplaced.RuleIds);
    }
}
