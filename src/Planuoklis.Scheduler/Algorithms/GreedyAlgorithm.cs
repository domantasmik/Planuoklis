namespace Planuoklis.Scheduler;

// Places items one by one, each at the earliest free time that every hard rule allows.
// Never moves an item it already placed.
public sealed class GreedyAlgorithm : IPlacementAlgorithm
{
    public void ScheduleItems(Plan plan, List<Flexible> toPlace, Settings settings, IHardRule[] rules)
    {
        foreach (Flexible item in InPlacementOrder(toPlace))
        {
            DateTime? start = FirstAllowedStart(item, plan.Grid, settings, rules);

            if (start is null)
                plan.NotPlaced.Add(ReasonFinder.Find(item, plan.Grid, settings, rules));
            else
                plan.Grid.Place(start.Value, start.Value.AddMinutes(item.Minutes), item);
        }
    }

    // Who gets time first: tasks with a deadline (earliest deadline first), then by priority (High first).
    // Items that tie keep their input order, so the result is always the same.
    // Finally, no task comes before the tasks it depends on.
    private static List<Flexible> InPlacementOrder(List<Flexible> toPlace)
    {
        List<Flexible> sorted = toPlace
            .OrderBy(DeadlineOrEndOfTime)
            .ThenByDescending(item => item.Priority)
            .ToList();

            sorted = DependenciesFirst(sorted);
            
        return sorted;
    }

    // Takes items in sorted order, but an item has to wait until the tasks it depends on are taken.
    // E.g. sorted [send report (due Wed), write report (due Fri)] → [write report, send report].
    // Assumes there are no circular dependencies (checked when the input is validated).
    private static List<Flexible> DependenciesFirst(List<Flexible> sorted)
    {
        List<Flexible> result = new List<Flexible>();
        HashSet<string> takenIds = new HashSet<string>();
        List<Flexible> waiting = new List<Flexible>(sorted);

        while (waiting.Count > 0)
        {
            Flexible next = waiting.First(item => DependenciesAreTaken(item, takenIds));
            result.Add(next);
            takenIds.Add(next.Id);
            waiting.Remove(next);
        }

        return result;
    }

    private static bool DependenciesAreTaken(Flexible item, HashSet<string> takenIds)
    {
        if (item is not OneTimeFlexible task)
            return true;

        foreach (string dependencyId in task.DependsOn)
            if (!takenIds.Contains(dependencyId))
                return false;

        return true;
    }

    // Tasks without a deadline, and habits, count as due at "the end of time" (year 9999), so they go last.
    private static DateTime DeadlineOrEndOfTime(Flexible item)
    {
        if (item is OneTimeFlexible task && task.Deadline is not null)
            return task.Deadline.Value;

        return DateTime.MaxValue;
    }

    // Tries every cell start, earliest first. Returns the first one where the item fits and no rule objects.
    private static DateTime? FirstAllowedStart(Flexible item, Grid grid, Settings settings, IHardRule[] rules)
    {
        foreach (DateTime start in grid.CellStarts)
        {
            DateTime end = start.AddMinutes(item.Minutes);

            if (grid.IsFree(start, end) && rules.All(rule => rule.Allows(item, start, end, grid, settings)))
                return start;
        }

        return null;
    }
}
