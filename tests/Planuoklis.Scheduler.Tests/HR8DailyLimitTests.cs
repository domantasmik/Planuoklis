namespace Planuoklis.Scheduler.Tests;

// Daily limit 4 h. A takes 3 h, B takes 2 h: together 5 h, so they can't share a day.
public class HR8DailyLimitTests
{
    private static readonly DateTime Monday = new DateTime(2026, 10, 12, 0, 0, 0);

    private static Plan Plan(DateTime planUntil, params Item[] items)
    {
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = Monday,
            PlanUntil = planUntil,
            Settings = new Settings { DailyLimitMinutes = 240 },
            Items = items,
        };
        return new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);
    }

    // Monday and Tuesday planned → A Mon 07:00, B moves to Tue 07:00.
    // Catches: the daily limit being ignored, or the task getting lost instead of moving to the next day.
    [Fact]
    public void Block_that_would_exceed_the_limit_moves_to_the_next_day()
    {
        OneTimeFlexible a = new OneTimeFlexible { Id = "A", Minutes = 180 };
        OneTimeFlexible b = new OneTimeFlexible { Id = "B", Minutes = 120 };

        Plan plan = Plan(Monday.AddDays(2), a, b);

        List<Block> blocks = plan.Grid.Blocks();
        Assert.Equal(new DateTime(2026, 10, 12, 7, 0, 0), Assert.Single(blocks, block => block.Item == a).Start);
        Assert.Equal(new DateTime(2026, 10, 13, 7, 0, 0), Assert.Single(blocks, block => block.Item == b).Start);
        Assert.Empty(plan.NotPlaced);
    }

    // Only Monday planned → B has free time but would exceed the limit, blocked by HR8.
    // Catches: the limit being ignored, or a wrong reason when free time exists.
    [Fact]
    public void Block_that_would_exceed_the_limit_is_blocked_by_HR8()
    {
        OneTimeFlexible a = new OneTimeFlexible { Id = "A", Minutes = 180 };
        OneTimeFlexible b = new OneTimeFlexible { Id = "B", Minutes = 120 };

        Plan plan = Plan(Monday.AddDays(1), a, b);

        Unplaced unplaced = Assert.Single(plan.NotPlaced);
        Assert.Equal(b, unplaced.Item);
        Assert.Equal(UnplacedCause.BlockedByRules, unplaced.Cause);
        Assert.Equal(["HR8"], unplaced.RuleIds);
    }
}
