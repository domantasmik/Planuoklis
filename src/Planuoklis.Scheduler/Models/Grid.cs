namespace Planuoklis.Scheduler;

// The productive time, cut into cells of Settings.CellMinutes (e.g. 15 min): each day from DayStart to DayEnd,
// only inside PlanFrom–PlanUntil. A cell is empty (free) or linked to the item that took it.
// Time outside the productive window has no cells, so nothing can ever be placed there.
public sealed class Grid
{
    public int CellMinutes { get; }

    // Key = the cell's start time, value = the item that took it (null = free). Sorted by time.
    private readonly SortedDictionary<DateTime, Item?> _cells = new SortedDictionary<DateTime, Item?>();

    public Grid(DateTime planFrom, DateTime planUntil, Settings settings)
    {
        CellMinutes = settings.CellMinutes;
        DateOnly firstDay = DateOnly.FromDateTime(planFrom);
        DateOnly lastDay = DateOnly.FromDateTime(planUntil);

        for (DateOnly day = firstDay; day <= lastDay; day = day.AddDays(1))
        {
            DateTime dayStart = day.ToDateTime(settings.DayStart);
            DateTime dayEnd = day.ToDateTime(settings.DayEnd);

            for (DateTime time = dayStart; time < dayEnd; time = time.AddMinutes(CellMinutes))
                if (time >= planFrom && time.AddMinutes(CellMinutes) <= planUntil)
                    _cells.Add(time, null);
        }
    }

    // Every cell's start time, earliest first. These are the times an item can start at.
    public IEnumerable<DateTime> CellStarts => _cells.Keys;

    // Free = every 15 minutes from start to end has a cell, and none is taken.
    public bool IsFree(DateTime start, DateTime end)
    {
        for (DateTime time = start; time < end; time = time.AddMinutes(CellMinutes))
            if (!_cells.TryGetValue(time, out Item? owner) || owner is not null)
                return false;

        return true;
    }

    // Puts a flexible item on the grid. Refuses time that is taken or has no cells.
    public void Place(DateTime start, DateTime end, Item item)
    {
        if (!IsFree(start, end))
            throw new InvalidOperationException($"{item.Id}: {start}–{end} is not free.");

        for (DateTime time = start; time < end; time = time.AddMinutes(CellMinutes))
            _cells[time] = item;
    }

    // Puts a fixed item on the grid, cut to the cells that exist: work 06:00–10:00 with the day starting at 08:00
    // takes the cells 08:00–10:00. Two fixed items may not take the same cell.
    public void PlaceCut(DateTime start, DateTime end, Item item)
    {
        for (DateTime time = start; time < end; time = time.AddMinutes(CellMinutes))
        {
            if (!_cells.TryGetValue(time, out Item? owner))
                continue;
            if (owner is not null)
                throw new InvalidOperationException($"{item.Id} overlaps {owner.Id}.");

            _cells[time] = item;
        }
    }

    // Reads the grid back as blocks: neighbouring cells linked to the same item become one block.
    // E.g. cells 08:00–08:45 linked to "report" → report 08:00–09:00.
    public List<Block> Blocks()
    {
        List<Block> blocks = new List<Block>();

        foreach (KeyValuePair<DateTime, Item?> cell in _cells)
        {
            if (cell.Value is null)
                continue;

            DateTime cellEnd = cell.Key.AddMinutes(CellMinutes);
            Block? last = blocks.Count > 0 ? blocks[^1] : null;

            if (last is not null && ReferenceEquals(last.Item, cell.Value) && last.End == cell.Key)
                blocks[^1] = last with { End = cellEnd };
            else
                blocks.Add(new Block { Item = cell.Value, Start = cell.Key, End = cellEnd });
        }

        return blocks;
    }

    // When the item's time on the grid ends, or null if it isn't on the grid.
    // E.g. "write report" in cells 10:00–11:45 → 12:00.
    public DateTime? EndOf(string itemId)
    {
        DateTime? end = null;

        foreach (KeyValuePair<DateTime, Item?> cell in _cells)
            if (cell.Value is not null && cell.Value.Id == itemId)
                end = cell.Key.AddMinutes(CellMinutes);

        return end;
    }

    // Does any cell on this day belong to this item? E.g. is "gym" already on Monday?
    public bool IsOnDay(Item item, DateOnly day)
    {
        foreach (KeyValuePair<DateTime, Item?> cell in _cells)
            if (DateOnly.FromDateTime(cell.Key) == day && ReferenceEquals(cell.Value, item))
                return true;

        return false;
    }

    // Minutes of tasks and habits on this day. Fixed items (work) don't count.
    public int FlexibleMinutesOn(DateOnly day)
    {
        int minutes = 0;

        foreach (KeyValuePair<DateTime, Item?> cell in _cells)
            if (DateOnly.FromDateTime(cell.Key) == day && cell.Value is Flexible)
                minutes += CellMinutes;

        return minutes;
    }

    // Is the cell starting at this time taken? A time without a cell (e.g. at night) counts as not taken.
    public bool IsTakenAt(DateTime time)
    {
        return _cells.TryGetValue(time, out Item? owner) && owner is not null;
    }
}
