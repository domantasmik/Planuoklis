namespace Planuoklis.Scheduler.Tests;

// The scenarios from the design document, section 3.
// Common conditions: only Monday 2026-10-12 is planned, the day is 07:00–22:00.
public class ScenarioTests
{
    private static readonly DateTime MondayStart = new DateTime(2026, 10, 12, 0, 0, 0);
    private static readonly DateTime TuesdayStart = new DateTime(2026, 10, 13, 0, 0, 0);

    // Normal: busy 09:00–17:00, task "ataskaita" 120 min → placed Monday 07:00–09:00.
    [Fact]
    public void Normal_task_is_placed_before_work()
    {
        RecurringFixed work = new RecurringFixed
        {
            Id = "work",
            Weekdays = [DayOfWeek.Monday],
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0),
        };
        OneTimeFlexible report = new OneTimeFlexible
        {
            Id = "ataskaita",
            Minutes = 120,
            Priority = Priority.High,
            Deadline = new DateTime(2026, 10, 12, 23, 59, 0),
        };
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = MondayStart,
            PlanUntil = TuesdayStart,
            Items = [work, report],
        };

        Plan plan = new Planner(new GreedyAlgorithm()).ScheduleWeek(input);

        Block reportBlock = Assert.Single(plan.Grid.Blocks(), block => block.Item == report);
        Assert.Equal(new DateTime(2026, 10, 12, 7, 0, 0), reportBlock.Start);
        Assert.Equal(new DateTime(2026, 10, 12, 9, 0, 0), reportBlock.End);
        Assert.Empty(plan.NotPlaced);
    }
}
