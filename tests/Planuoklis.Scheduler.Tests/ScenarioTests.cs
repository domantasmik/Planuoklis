namespace Planuoklis.Scheduler.Tests;

// The scenarios from the design document, section 3.
// Common conditions: only Monday 2026-10-12 is planned, the day is 07:00–22:00.
public class ScenarioTests
{
    private static readonly DateTime MondayStart = new DateTime(2026, 10, 12, 0, 0, 0);
    private static readonly DateTime TuesdayStart = new DateTime(2026, 10, 13, 0, 0, 0);

    // Normal: busy 09:00–17:00, task "ataskaita" 120 min → placed Monday 07:00–09:00.
    // Catches: wrong day hours in the grid, fixed items not taking their time, or not the earliest free time.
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

        Plan plan = new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);

        Block reportBlock = Assert.Single(plan.Grid.Blocks(), block => block.Item == report);
        Assert.Equal(new DateTime(2026, 10, 12, 7, 0, 0), reportBlock.Start);
        Assert.Equal(new DateTime(2026, 10, 12, 9, 0, 0), reportBlock.End);
        Assert.Empty(plan.NotPlaced);
    }

    // Conflict: free only 07:00–08:00 and 17:00–18:00. Tasks A, B, C of 60 min each.
    // → A 07:00–08:00, B 17:00–18:00, C doesn't fit because there is no free time left.
    // Catches: wrong priority order, two tasks in the same time, or a wrong reason (should be no free time, not a rule).
    [Fact]
    public void Overloaded_day_leaves_the_last_task_without_free_time()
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
        OneTimeFlexible b = new OneTimeFlexible { Id = "B", Minutes = 60, Priority = Priority.Low };
        OneTimeFlexible c = new OneTimeFlexible { Id = "C", Minutes = 60, Priority = Priority.Low };
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = MondayStart,
            PlanUntil = TuesdayStart,
            Items = [work, evening, a, b, c],
        };

        Plan plan = new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);

        List<Block> blocks = plan.Grid.Blocks();
        Block blockA = Assert.Single(blocks, block => block.Item == a);
        Assert.Equal(new DateTime(2026, 10, 12, 7, 0, 0), blockA.Start);
        Assert.Equal(new DateTime(2026, 10, 12, 8, 0, 0), blockA.End);

        Block blockB = Assert.Single(blocks, block => block.Item == b);
        Assert.Equal(new DateTime(2026, 10, 12, 17, 0, 0), blockB.Start);
        Assert.Equal(new DateTime(2026, 10, 12, 18, 0, 0), blockB.End);

        Unplaced unplaced = Assert.Single(plan.NotPlaced);
        Assert.Equal(c, unplaced.Item);
        Assert.Equal(UnplacedCause.NoFreeTime, unplaced.Cause);
        Assert.Empty(unplaced.RuleIds);
    }

    // Impossible: the whole day is free, task 180 min with deadline Monday 09:00.
    // The earliest it could end is 10:00, after the deadline → not placed, blocked by HR9.
    // Catches: a deadline being ignored, or blamed as "no free time" while free time exists.
    [Fact]
    public void Task_that_cannot_end_before_its_deadline_is_blocked_by_HR9()
    {
        OneTimeFlexible task = new OneTimeFlexible
        {
            Id = "task",
            Minutes = 180,
            Deadline = new DateTime(2026, 10, 12, 9, 0, 0),
        };
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = MondayStart,
            PlanUntil = TuesdayStart,
            Items = [task],
        };

        Plan plan = new Planner(new GreedyAlgorithm(), HardRules.All()).ScheduleWeek(input);

        Assert.Empty(plan.Grid.Blocks());
        Unplaced unplaced = Assert.Single(plan.NotPlaced);
        Assert.Equal(task, unplaced.Item);
        Assert.Equal(UnplacedCause.BlockedByRules, unplaced.Cause);
        Assert.Equal(["HR9"], unplaced.RuleIds);
    }

    // Error: A depends on B and B depends on A → input error "circular dependency", no plan.
    // Catches: an endless loop on circular dependencies, a half-made plan, or a problem left out of the list.
    [Fact]
    public void Circular_dependency_is_an_input_error_and_no_plan_is_made()
    {
        OneTimeFlexible a = new OneTimeFlexible { Id = "A", Minutes = 60, DependsOn = ["B"] };
        OneTimeFlexible b = new OneTimeFlexible { Id = "B", Minutes = 60, DependsOn = ["A"] };
        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = MondayStart,
            PlanUntil = TuesdayStart,
            Items = [a, b],
        };
        Planner planner = new Planner(new GreedyAlgorithm(), HardRules.All());

        InvalidInputException error = Assert.Throws<InvalidInputException>(() => planner.ScheduleWeek(input));

        Assert.Equal(
            ["A is part of a circular dependency.", "B is part of a circular dependency."],
            error.Problems);
    }
}
