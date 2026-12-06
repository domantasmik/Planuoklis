using Planuoklis.Scheduler;

namespace Planuoklis.App;

// Adds one-time tasks for the client whose repository it was given.
// Rule: tasks linked through dependencies share one priority. Tasks with a deadline don't take part:
// their priority means nothing, they are always placed before every priority task.
public sealed class TaskService
{
    private readonly IClientRepository _repository;

    public TaskService(IClientRepository repository)
    {
        _repository = repository;
    }

    public bool Exists(string itemId)
    {
        ClientData data = _repository.Load().Data;
        List<Item> items = [.. data.RecurringFixedItems, .. data.OneTimeFixedItems,
                            .. data.RecurringFlexibleItems, .. data.OneTimeFlexibleItems];
        return items.Any(item => item.Id == itemId);
    }

    // Linked tasks without a deadline whose priority differs from the new task's.
    // The console asks the user before Add changes them.
    public List<OneTimeFlexible> PriorityConflicts(OneTimeFlexible newTask)
    {
        if (newTask.Deadline is not null)
            return [];

        List<OneTimeFlexible> existing = _repository.Load().Data.OneTimeFlexibleItems;
        return LinkedTasks(newTask, existing)
            .Where(task => task.Deadline is null && task.Priority != newTask.Priority)
            .ToList();
    }

    // Saves the new task and gives the conflicting linked tasks the new task's priority.
    public void Add(OneTimeFlexible newTask)
    {
        Client client = _repository.Load();
        List<OneTimeFlexible> tasks = client.Data.OneTimeFlexibleItems;

        foreach (OneTimeFlexible conflict in PriorityConflicts(newTask))
        {
            int index = tasks.FindIndex(task => task.Id == conflict.Id);
            tasks[index] = conflict with { Priority = newTask.Priority };
        }

        tasks.Add(newTask);
        _repository.Save(client);
    }

    // Every existing task connected to the new one through dependencies, in either direction and over any
    // number of steps. E.g. new C depends on B, B depends on A, D depends on A → A, B and D.
    private static List<OneTimeFlexible> LinkedTasks(OneTimeFlexible newTask, List<OneTimeFlexible> existing)
    {
        List<OneTimeFlexible> all = [.. existing, newTask];
        HashSet<string> group = [newTask.Id];
        bool grew = true;

        while (grew)
        {
            grew = false;
            foreach (OneTimeFlexible task in all)
            {
                bool inGroup = group.Contains(task.Id) || task.DependsOn.Any(group.Contains);
                if (!inGroup)
                    continue;

                if (group.Add(task.Id))
                    grew = true;
                foreach (string dependencyId in task.DependsOn)
                    if (group.Add(dependencyId))
                        grew = true;
            }
        }

        return existing.Where(task => group.Contains(task.Id)).ToList();
    }
}
