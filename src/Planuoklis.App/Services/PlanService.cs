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
            Items = CollectItemsToPlan(data, planFrom, planUntil),
        };

        return _planner.ScheduleWeek(input);
    }

    // Everything the client entered, except one-time fixed items fully outside the period
    // (e.g. an exam next month when planning this week).
    private static Item[] CollectItemsToPlan(ClientData data, DateTime planFrom, DateTime planUntil)
    {
        List<Item> items = new List<Item>();

        items.AddRange(data.RecurringFixedItems);
        items.AddRange(data.OneTimeFixedItems.Where(item => item.End > planFrom && item.Start < planUntil));
        items.AddRange(data.RecurringFlexibleItems);
        items.AddRange(data.OneTimeFlexibleItems);

        return items.ToArray();
    }
}
