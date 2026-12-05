namespace Planuoklis.Scheduler;

// Finds a time for every flexible item and places it on the grid.
// The fixed items are already on the grid when this runs.
public interface IPlacementAlgorithm
{
    void Place(Grid grid, ScheduleInput input);
}
