namespace Planuoklis.Scheduler;

// The steps every plan goes through. Where flexible items go is decided by the injected algorithm.
public sealed class Planner
{
    // Business requirements every flexible item must meet. Added one by one.
    private readonly IHardRule[] _rules = [];

    private readonly IPlacementAlgorithm _algorithm;

    public Planner(IPlacementAlgorithm algorithm)
    {
        _algorithm = algorithm;
    }

    public Plan ScheduleWeek(ScheduleInput input)
    {
        Grid grid = new Grid(input.PlanFrom, input.PlanUntil, input.Settings);
        PlaceFixedItems(grid, input);

        Plan plan = new Plan { Grid = grid };
        _algorithm.ScheduleItems(plan, ItemsToPlace(input), input.Settings, _rules);
        return plan;
    }

    // One entry per block to place: a task once, a habit TimesPerWeek times.
    // E.g. [report, gym, gym, gym].
    private static List<Flexible> ItemsToPlace(ScheduleInput input)
    {
        List<Flexible> toPlace = new List<Flexible>();

        foreach (Flexible item in input.Items.OfType<Flexible>())
        {
            int times = item is RecurringFlexible habit ? habit.TimesPerWeek : 1;
            for (int i = 0; i < times; i++)
                toPlace.Add(item);
        }

        return toPlace;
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
