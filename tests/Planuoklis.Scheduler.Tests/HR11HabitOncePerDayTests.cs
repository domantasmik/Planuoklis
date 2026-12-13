namespace Planuoklis.Scheduler.Tests;

public class HR11HabitOncePerDayTests
{
    // Monday and Tuesday are free, 07:00–22:00. Gym 3 times, 60 min each.
    // → gym Mon 07:00 and Tue 07:00; the third session has no free day left, blocked by HR11.
    // Catches: habit sessions stacked on one day instead of one per day.
    [Fact]
    public void Habit_is_placed_once_per_day_and_extra_sessions_are_blocked_by_HR11()
    {
        RecurringFlexible gym = new RecurringFlexible { Id = "gym", Minutes = 60, TimesPerWeek = 3 };
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = new DateTime(2026, 10, 12, 0, 0, 0),
            PlanUntil = new DateTime(2026, 10, 14, 0, 0, 0),
            Items = [gym],
        };

        Plan plan = new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);

        List<Block> blocks = plan.Grid.Blocks();
        Assert.Equal(2, blocks.Count);
        Assert.Equal(new DateTime(2026, 10, 12, 7, 0, 0), blocks[0].Start);
        Assert.Equal(new DateTime(2026, 10, 13, 7, 0, 0), blocks[1].Start);

        Unplaced unplaced = Assert.Single(plan.NotPlaced);
        Assert.Equal(gym, unplaced.Item);
        Assert.Equal(UnplacedCause.BlockedByRules, unplaced.Cause);
        Assert.Equal(["HR11"], unplaced.RuleIds);
    }
}
