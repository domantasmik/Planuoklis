namespace Planuoklis.Scheduler;

// The planned time cut into 15-minute cells, from PlanFrom to PlanUntil.
// Each cell is empty (free) or linked to the item that took it.
// Nothing can be placed on top of something else: Place refuses time that is taken.
public sealed class Grid
{
    public const int CellMinutes = 15;

    private readonly DateTime _start;
    private readonly Item?[] _cells;

    public Grid(DateTime planFrom, DateTime planUntil)
    {
        _start = planFrom;
        int cellCount = (int)((planUntil - planFrom).TotalMinutes / CellMinutes);
        _cells = new Item?[cellCount];
    }

    public DateTime End => TimeOf(_cells.Length);

    // With the grid starting Mon 07:00: Mon 07:15 → cell 1, and cell 1 → Mon 07:15.
    public int IndexOf(DateTime time) => (int)((time - _start).TotalMinutes / CellMinutes);

    public DateTime TimeOf(int index) => _start.AddMinutes(index * CellMinutes);

    // Free = inside the grid and no cell already taken.
    public bool IsFree(DateTime start, DateTime end)
    {
        if (start < _start || end > End)
            return false;

        for (int i = IndexOf(start); i < IndexOf(end); i++)
            if (_cells[i] is not null)
                return false;

        return true;
    }

    // Links every cell from start to end to the item.
    public void Place(DateTime start, DateTime end, Item item)
    {
        if (!IsFree(start, end))
            throw new InvalidOperationException($"{item.Id}: {start}–{end} is not free.");

        for (int i = IndexOf(start); i < IndexOf(end); i++)
            _cells[i] = item;
    }

    // Reads the grid back as blocks: neighbouring cells linked to the same item become one block.
    // E.g. cells 28–35 linked to "report" → report 07:00–09:00.
    public List<Block> Blocks()
    {
        List<Block> blocks = new List<Block>();
        int i = 0;

        while (i < _cells.Length)
        {
            Item? item = _cells[i];
            if (item is null)
            {
                i++;
                continue;
            }

            int first = i;
            while (i < _cells.Length && ReferenceEquals(_cells[i], item))
                i++;

            blocks.Add(new Block { Item = item, Start = TimeOf(first), End = TimeOf(i) });
        }

        return blocks;
    }
}
