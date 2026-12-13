namespace Planuoklis.Scheduler;

// HR8: tasks and habits on one day may not add up to more than the daily limit.
// E.g. limit 4 h, 3 h already that day → a 2-hour block is refused. No limit set → always passes.
public sealed class HR8DailyLimit : IHardRule
{
    public string Id => "HR8";
    public string Description => "would go over the daily limit";

    public bool Allows(Flexible item, DateTime start, DateTime end, Grid grid, Settings settings)
    {
        if (settings.DailyLimitMinutes is null)
            return true;

        int alreadyThatDay = grid.FlexibleMinutesOn(DateOnly.FromDateTime(start));
        return alreadyThatDay + item.Minutes <= settings.DailyLimitMinutes.Value;
    }
}
