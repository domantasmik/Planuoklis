namespace Planuoklis.Scheduler.Tests;

// Day 07:00–22:00. Monday is busy until 19:30, so a 2-hour task would take Mon 19:30–21:30.
public class HR12NoTasksAfterTests
{
    private static readonly DateTime Monday = new DateTime(2026, 10, 12, 0, 0, 0);

    private static readonly OneTimeFixed BusyMonday = new OneTimeFixed
    {
        Id = "busy",
        Start = new DateTime(2026, 10, 12, 7, 0, 0),
        End = new DateTime(2026, 10, 12, 19, 30, 0),
    };

    private static Plan Plan(DateTime planUntil, TimeOnly? noTasksAfter, params Item[] items)
    {
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = Monday,
            PlanUntil = planUntil,
            Settings = new Settings { NoTasksAfter = noTasksAfter },
            Items = [BusyMonday, .. items],
        };
        return new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);
    }

    // No setting → the task takes Mon 19:30–21:30, as before the rule existed.
    // Catches: the rule acting for a client who did not set it.
    [Fact]
    public void Without_the_setting_the_task_ends_at_21_30()
    {
        OneTimeFlexible task = new OneTimeFlexible { Id = "task", Minutes = 120 };

        Plan plan = Plan(Monday.AddDays(2), null, task);

        Block block = Assert.Single(plan.Grid.Blocks(), block => block.Item == task);
        Assert.Equal(new DateTime(2026, 10, 12, 19, 30, 0), block.Start);
    }

    // Setting 21:00 → Mon 19:30–21:30 is refused, the task moves to Tue 07:00. A habit still takes Monday evening.
    // Catches: a task ending after 21:00, or the rule wrongly applied to habits.
    [Fact]
    public void With_21_00_the_task_moves_to_the_next_day_but_a_habit_does_not()
    {
        OneTimeFlexible task = new OneTimeFlexible { Id = "task", Minutes = 120 };
        RecurringFlexible habit = new RecurringFlexible { Id = "habit", Minutes = 120, TimesPerWeek = 1, Priority = Priority.Low };

        Plan plan = Plan(Monday.AddDays(2), new TimeOnly(21, 0), task, habit);

        List<Block> blocks = plan.Grid.Blocks();
        Assert.Equal(new DateTime(2026, 10, 13, 7, 0, 0), Assert.Single(blocks, block => block.Item == task).Start);
        Assert.Equal(new DateTime(2026, 10, 12, 19, 30, 0), Assert.Single(blocks, block => block.Item == habit).Start);
    }

    // Only Monday planned, setting 21:00 → free time exists but HR12 refuses it.
    // Catches: a missing or wrong reason when the rule blocks the task.
    [Fact]
    public void With_only_monday_the_task_is_blocked_by_HR12()
    {
        OneTimeFlexible task = new OneTimeFlexible { Id = "task", Minutes = 120 };

        Plan plan = Plan(Monday.AddDays(1), new TimeOnly(21, 0), task);

        Unplaced unplaced = Assert.Single(plan.NotPlaced);
        Assert.Equal(UnplacedCause.BlockedByRules, unplaced.Cause);
        Assert.Equal(["HR12"], unplaced.RuleIds);
    }
}
