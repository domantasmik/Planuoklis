namespace Planuoklis.Scheduler;

// The steps every plan goes through. Where flexible items go is decided by the injected algorithm.
public sealed class Planner
{
    private readonly IPlacementAlgorithm _algorithm;

    public Planner(IPlacementAlgorithm algorithm)
    {
        _algorithm = algorithm;
    }

    public Grid ScheduleWeek(ScheduleInput input)
    {
        // The grid is the calendar: whole days, from the midnight before PlanFrom to the midnight after PlanUntil.
        // PlanFrom and PlanUntil only limit where the algorithm may put flexible items (rule G1).
        DateTime gridStart = input.PlanFrom.Date;
        DateTime gridEnd = input.PlanUntil == input.PlanUntil.Date ? input.PlanUntil : input.PlanUntil.Date.AddDays(1);

        Grid grid = new Grid(gridStart, gridEnd);
        PlaceFixed(grid, input);
        _algorithm.Place(grid, input);
        return grid;
    }

    // Puts every fixed item on the grid at its own time.
    // A recurring one is put on every day of the grid whose weekday matches.
    private static void PlaceFixed(Grid grid, ScheduleInput input)
    {
        foreach (OneTimeFixed item in input.Items.OfType<OneTimeFixed>())
            grid.Place(item.Start, item.End, item);

        DateOnly firstDay = DateOnly.FromDateTime(grid.Start);
        DateOnly lastDay = DateOnly.FromDateTime(grid.End.AddDays(-1));

        foreach (RecurringFixed item in input.Items.OfType<RecurringFixed>())
            for (DateOnly day = firstDay; day <= lastDay; day = day.AddDays(1))
                if (item.Weekdays.Contains(day.DayOfWeek))
                    grid.Place(day.ToDateTime(item.StartTime), day.ToDateTime(item.EndTime), item);
    }
}
