using Planuoklis.Scheduler;

namespace Planuoklis.App;

// Makes a plan for the client whose repository it was given.
// Prints nothing: the console (or later a REST endpoint) shows the result.
public sealed class PlanService
{
    private readonly IClientRepository _repository;
    private readonly Planner _planner;

    public PlanService(IClientRepository repository, Planner planner)
    {
        _repository = repository;
        _planner = planner;
    }

    public Plan MakePlan(DateTime planFrom, DateTime planUntil)
    {
        ClientData data = _repository.Load().Data;

        ScheduleInput input = new ScheduleInput
        {
            PlanFrom = planFrom,
            PlanUntil = planUntil,
            Settings = data.Settings,
            Items = CollectItemsToPlan(data),
        };

        return _planner.ScheduleWeek(input);
    }

    // Everything the client entered, in one list. Fixed items on other dates (e.g. an exam next month)
    // need no filtering: the grid has no cells for those dates, so they take no time.
    private static Item[] CollectItemsToPlan(ClientData data)
    {
        List<Item> items = new List<Item>();

        items.AddRange(data.RecurringFixedItems);
        items.AddRange(data.OneTimeFixedItems);
        items.AddRange(data.RecurringFlexibleItems);
        items.AddRange(data.OneTimeFlexibleItems);

        return items.ToArray();
    }
}
