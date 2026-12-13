namespace Planuoklis.Scheduler.Tests;

// Monday 07:00–22:00 is completely free in both tests.
public class HR10DependenciesTests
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

    // "send" has the earlier deadline, so it sorts first, but it depends on "write".
    // → write 07:00–08:00, then send 08:00–08:30.
    // Catches: the deadline sort winning over dependencies, so "send" would come before "write".
    [Fact]
    public void Task_is_placed_after_the_task_it_depends_on()
    {
        OneTimeFlexible write = new OneTimeFlexible
        {
            Id = "write",
            Minutes = 60,
            Deadline = new DateTime(2026, 10, 16, 23, 59, 0),
        };
        OneTimeFlexible send = new OneTimeFlexible
        {
            Id = "send",
            Minutes = 30,
            Deadline = new DateTime(2026, 10, 14, 23, 59, 0),
            DependsOn = ["write"],
        };

        Plan plan = PlanMonday(send, write);

        List<Block> blocks = plan.Grid.Blocks();
        Block writeBlock = Assert.Single(blocks, block => block.Item == write);
        Assert.Equal(new DateTime(2026, 10, 12, 7, 0, 0), writeBlock.Start);

        Block sendBlock = Assert.Single(blocks, block => block.Item == send);
        Assert.Equal(new DateTime(2026, 10, 12, 8, 0, 0), sendBlock.Start);

        Assert.Empty(plan.NotPlaced);
    }

    // "write" needs 16 hours and can't fit in one day. "send" depends on it,
    // so it is blocked by HR10 even though the whole day is free.
    // Catches: a task placed although the task it depends on never got time.
    [Fact]
    public void Task_whose_dependency_did_not_fit_is_blocked_by_HR10()
    {
        OneTimeFlexible write = new OneTimeFlexible { Id = "write", Minutes = 16 * 60 };
        OneTimeFlexible send = new OneTimeFlexible { Id = "send", Minutes = 30, DependsOn = ["write"] };

        Plan plan = PlanMonday(write, send);

        Assert.Equal(2, plan.NotPlaced.Count);

        Unplaced writeUnplaced = Assert.Single(plan.NotPlaced, unplaced => unplaced.Item == write);
        Assert.Equal(UnplacedCause.NoFreeTime, writeUnplaced.Cause);

        Unplaced sendUnplaced = Assert.Single(plan.NotPlaced, unplaced => unplaced.Item == send);
        Assert.Equal(UnplacedCause.BlockedByRules, sendUnplaced.Cause);
        Assert.Equal(["HR10"], sendUnplaced.RuleIds);
    }
}
