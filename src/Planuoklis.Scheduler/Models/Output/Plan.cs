namespace Planuoklis.Scheduler;

// The planner's result: the grid with everything placed, and the items that didn't fit.
// The planner creates it with the fixed items on the grid; the algorithm fills in the rest.
public sealed class Plan
{
    public required Grid Grid { get; init; }
    public List<Flexible> NotPlaced { get; } = new List<Flexible>();
}
