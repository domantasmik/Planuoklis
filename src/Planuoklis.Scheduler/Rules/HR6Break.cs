namespace Planuoklis.Scheduler;

// HR6: nothing may be taken in the BreakMinutes right before and right after the block.
// E.g. break 15 min, work 09:00–17:00: a block ending at 09:00 is refused, one starting at 17:15 is fine.
// Before the day starts or after it ends there are no cells, so no break is needed there.
public sealed class HR6Break : IHardRule
{
    public string Id => "HR6";
    public string Description => "needs a break before and after other blocks";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        for (DateTime time = start.AddMinutes(-settings.BreakMinutes); time < start; time = time.AddMinutes(grid.CellMinutes))
            if (grid.IsTakenAt(time))
                return false;

        for (DateTime time = end; time < end.AddMinutes(settings.BreakMinutes); time = time.AddMinutes(grid.CellMinutes))
            if (grid.IsTakenAt(time))
                return false;

        return true;
    }
}
