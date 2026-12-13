using Planuoklis.Scheduler;

namespace Planuoklis.App.Tests;

// The lecturer's case: high-priority A depends on low-priority B, and both fit.
// Our rule: tasks linked by dependencies share one priority, so adding A asks to raise B to High.
public class TaskServiceTests : IDisposable
{
    private readonly string _dataFolder = Directory.CreateTempSubdirectory("planuoklis-test-").FullName;
    private readonly JsonClientRepository _repository;

    public TaskServiceTests()
    {
        _repository = new JsonClientRepository(_dataFolder, "client");
        _repository.Save(new Client
        {
            Id = "client",
            Name = "client",
            Data = new ClientData { OneTimeFlexibleItems = [new OneTimeFlexible { Id = "B", Minutes = 60, Priority = Priority.Low }] },
        });
    }

    public void Dispose() => Directory.Delete(_dataFolder, true);

    // Catches: linked tasks keeping different priorities, or the high task placed before the one it depends on.
    [Fact]
    public void High_priority_task_depending_on_a_low_one_raises_it_and_both_fit_in_order()
    {
        TaskService taskService = new TaskService(_repository);
        OneTimeFlexible a = new OneTimeFlexible { Id = "A", Minutes = 60, Priority = Priority.High, DependsOn = ["B"] };

        // Before adding: B is reported as the task whose priority differs.
        List<OneTimeFlexible> conflicts = taskService.PriorityConflicts(a);
        Assert.Equal("B", Assert.Single(conflicts).Id);

        // After adding (the user answered "y"): B is High too.
        taskService.Add(a);
        List<OneTimeFlexible> saved = _repository.Load().Data.OneTimeFlexibleItems;
        Assert.Equal(Priority.High, saved.Single(task => task.Id == "B").Priority);
        Assert.Equal(Priority.High, saved.Single(task => task.Id == "A").Priority);

        // Planning a free Monday (07:00–22:00): B first, then A right after it.
        PlanService planService = new PlanService(_repository, new Planner(new GreedyAlgorithm(), HardRules.All()));
        Plan plan = planService.MakePlan(new DateTime(2026, 12, 14, 0, 0, 0), new DateTime(2026, 12, 15, 0, 0, 0));

        List<Block> blocks = plan.Grid.Blocks();
        Assert.Equal(new DateTime(2026, 12, 14, 7, 0, 0), blocks.Single(block => block.Item.Id == "B").Start);
        Assert.Equal(new DateTime(2026, 12, 14, 8, 0, 0), blocks.Single(block => block.Item.Id == "A").Start);
        Assert.Empty(plan.NotPlaced);
    }
}
