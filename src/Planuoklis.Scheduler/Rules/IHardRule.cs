namespace Planuoklis.Scheduler;

// A business requirement every block of a flexible item must meet, e.g. "before the deadline".
// The algorithm asks every rule about a time before placing an item there.
public interface IHardRule
{
    string Id { get; }

    bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, ScheduleInput input);
}
