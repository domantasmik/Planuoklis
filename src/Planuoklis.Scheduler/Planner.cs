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
        Grid grid = new Grid(input.PlanFrom, input.PlanUntil, input.Settings);
        PlaceFixedItems(grid, input);
        _algorithm.Place(grid, input);
        return grid;
    }

    // Takes the grid cells of every fixed item, so the algorithm can't use that time.
    // A recurring one is taken on every planned day whose weekday matches.
    private static void PlaceFixedItems(Grid grid, ScheduleInput input)
    {
        foreach (OneTimeFixed item in input.Items.OfType<OneTimeFixed>())
            grid.PlaceCut(item.Start, item.End, item);

        DateOnly firstDay = DateOnly.FromDateTime(input.PlanFrom);
        DateOnly lastDay = DateOnly.FromDateTime(input.PlanUntil);

        foreach (RecurringFixed item in input.Items.OfType<RecurringFixed>())
            for (DateOnly day = firstDay; day <= lastDay; day = day.AddDays(1))
                if (item.Weekdays.Contains(day.DayOfWeek))
                    grid.PlaceCut(day.ToDateTime(item.StartTime), day.ToDateTime(item.EndTime), item);
    }
}
