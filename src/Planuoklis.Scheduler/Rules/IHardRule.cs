namespace Planuoklis.Scheduler;

// A business requirement every block of a flexible item must meet, e.g. "before the deadline".
// The algorithm asks every rule about a time before placing an item there.
public interface IHardRule
{
    string Id { get; }

    // What the rule demands, shown when it blocks an item, e.g. "must end by its deadline".
    string Description { get; }

    bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings);
}
