namespace Planuoklis.Scheduler;

// Fills the plan: finds a time on the grid for every item in toPlace, using only times every hard rule allows.
// An item that doesn't fit goes to plan.NotPlaced. The fixed items are already on the grid.
public interface IPlacementAlgorithm
{
    void ScheduleItems(Plan plan, List<Flexible> toPlace, Settings settings, IHardRule[] rules);
}
