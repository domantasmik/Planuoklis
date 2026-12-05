namespace Planuoklis.Scheduler;

// Places items one by one, each at the earliest free time that every hard rule allows.
// Never moves an item it already placed.
public sealed class GreedyAlgorithm : IPlacementAlgorithm
{
    public void ScheduleItems(Plan plan, List<Flexible> toPlace, Settings settings, IHardRule[] rules)
    {
        foreach (Flexible item in toPlace)
        {
            DateTime? start = FirstAllowedStart(item, plan.Grid, settings, rules);

            if (start is null)
                plan.NotPlaced.Add(ReasonFinder.Find(item, plan.Grid, settings, rules));
            else
                plan.Grid.Place(start.Value, start.Value.AddMinutes(item.Minutes), item);
        }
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
