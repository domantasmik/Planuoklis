namespace Planuoklis.Scheduler.Tests;

public class GreedyAlgorithmTests
{
    // Free only 07:00–08:00 and 17:00–18:00. A (High, no deadline) comes first in the input,
    // B (Low, deadline 09:00) second. A deadline beats priority, so B gets 07:00 and both fit.
    // Catches: sorting by priority before deadline: then A takes 07:00 and B misses its deadline.
    [Fact]
    public void Task_with_a_deadline_is_placed_before_a_higher_priority_task_without_one()
    {
        RecurringFixed work = new RecurringFixed
        {
            Id = "work",
            Weekdays = [DayOfWeek.Monday],
            StartTime = new TimeOnly(8, 0),
            EndTime = new TimeOnly(17, 0),
        };
        RecurringFixed evening = new RecurringFixed
        {
            Id = "evening",
            Weekdays = [DayOfWeek.Monday],
            StartTime = new TimeOnly(18, 0),
            EndTime = new TimeOnly(22, 0),
        };
        OneTimeFlexible a = new OneTimeFlexible { Id = "A", Minutes = 60, Priority = Priority.High };
        OneTimeFlexible b = new OneTimeFlexible
        {
            Id = "B",
            Minutes = 60,
            Priority = Priority.Low,
            Deadline = new DateTime(2026, 10, 12, 9, 0, 0),
        };
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = new DateTime(2026, 10, 12, 0, 0, 0),
            PlanUntil = new DateTime(2026, 10, 13, 0, 0, 0),
            Items = [work, evening, a, b],
        };

        Plan plan = new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);

        List<Block> blocks = plan.Grid.Blocks();
        Block blockB = Assert.Single(blocks, block => block.Item == b);
        Assert.Equal(new DateTime(2026, 10, 12, 7, 0, 0), blockB.Start);

        Block blockA = Assert.Single(blocks, block => block.Item == a);
        Assert.Equal(new DateTime(2026, 10, 12, 17, 0, 0), blockA.Start);

        Assert.Empty(plan.NotPlaced);
    }
}
