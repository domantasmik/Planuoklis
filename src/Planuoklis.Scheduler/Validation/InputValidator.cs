namespace Planuoklis.Scheduler;

// Checks the input before planning. If anything is wrong, no plan is made:
// InvalidInputException is thrown with every problem found.
public static class InputValidator
{
    public static void Check(ScheduleInput input)
    {
        List<string> problems = new List<string>();

        CheckPlanWindow(input, problems);
        CheckOnGrid(input, problems);
        CheckUnknownDependencies(input, problems);
        CheckCircularDependencies(input, problems);

        if (problems.Count > 0)
            throw new InvalidInputException(problems);
    }

    private static void CheckPlanWindow(ScheduleInput input, List<string> problems)
    {
        if (input.PlanUntil <= input.PlanFrom)
            problems.Add("PlanUntil must be later than PlanFrom.");
    }

    // Every time must lie on the cell size (e.g. 07:00, 07:15 … for 15 min) and every duration be a multiple of it.
    private static void CheckOnGrid(ScheduleInput input, List<string> problems)
    {
        int cell = input.Settings.CellMinutes;
        if (cell <= 0 || 60 % cell != 0)
        {
            problems.Add($"Cell size of {cell} min must divide an hour evenly (5, 10, 15, 20, 30 or 60).");
            return;
        }

        List<TimeOnly> times = [TimeOnly.FromDateTime(input.PlanFrom), TimeOnly.FromDateTime(input.PlanUntil),
                                input.Settings.DayStart, input.Settings.DayEnd];

        foreach (OneTimeFixed item in input.Items.OfType<OneTimeFixed>())
            times.AddRange([TimeOnly.FromDateTime(item.Start), TimeOnly.FromDateTime(item.End)]);
        foreach (RecurringFixed item in input.Items.OfType<RecurringFixed>())
            times.AddRange([item.StartTime, item.EndTime]);

        foreach (TimeOnly time in times)
            if (time.Minute % cell != 0 || time.Second != 0)
                problems.Add($"{time} is not on a {cell}-minute mark.");

        foreach (Flexible item in input.Items.OfType<Flexible>())
            if (item.Minutes % cell != 0)
                problems.Add($"{item.Id}: {item.Minutes} min is not a multiple of {cell}.");

        if (input.Settings.BreakMinutes % cell != 0)
            problems.Add($"Break of {input.Settings.BreakMinutes} min is not a multiple of {cell}.");
    }

    // A task may only depend on other one-time tasks in the input.
    private static void CheckUnknownDependencies(ScheduleInput input, List<string> problems)
    {
        HashSet<string> taskIds = input.Items.OfType<OneTimeFlexible>().Select(task => task.Id).ToHashSet();

        foreach (OneTimeFlexible task in input.Items.OfType<OneTimeFlexible>())
            foreach (string dependencyId in task.DependsOn)
                if (!taskIds.Contains(dependencyId))
                    problems.Add($"{task.Id} depends on unknown task {dependencyId}.");
    }

    // Follows each task's dependencies, then theirs, and so on. Coming back to the same task is a cycle.
    private static void CheckCircularDependencies(ScheduleInput input, List<string> problems)
    {
        Dictionary<string, OneTimeFlexible> tasks = input.Items.OfType<OneTimeFlexible>().ToDictionary(task => task.Id);

        foreach (OneTimeFlexible task in tasks.Values)
            if (LeadsBackTo(task.Id, task, tasks, new HashSet<string>()))
                problems.Add($"{task.Id} is part of a circular dependency.");
    }

    // E.g. start A: A depends on B → B depends on A → back at A → true.
    private static bool LeadsBackTo(string startId, OneTimeFlexible current,
        Dictionary<string, OneTimeFlexible> tasks, HashSet<string> visited)
    {
        foreach (string dependencyId in current.DependsOn)
        {
            if (dependencyId == startId)
                return true;
            if (!visited.Add(dependencyId))
                continue;
            if (tasks.TryGetValue(dependencyId, out OneTimeFlexible? dependency)
                && LeadsBackTo(startId, dependency, tasks, visited))
                return true;
        }

        return false;
    }
}
