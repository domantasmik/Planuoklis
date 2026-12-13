namespace Planuoklis.Scheduler;

// HR3: if the item has a window (e.g. 17:00–22:00), the block must lie inside it on that day.
// Items without a window always pass.
public sealed class HR3Window : IHardRule
{
    public string Id => "HR3";
    public string Description => "must be inside its allowed time of day";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        if (item.WindowStart is null || item.WindowEnd is null)
            return true;

        DateOnly day = DateOnly.FromDateTime(start);
        DateTime windowStart = day.ToDateTime(item.WindowStart.Value);
        DateTime windowEnd = day.ToDateTime(item.WindowEnd.Value);

        return start >= windowStart && end <= windowEnd;
    }
}
