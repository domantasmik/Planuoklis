using Planuoklis.Scheduler;

namespace Planuoklis.ConsoleApp;

// Prints a plan as a day-by-day timetable, then what didn't fit and why.
public static class PlanPrinter
{
    public static void Print(string clientName, DateTime planFrom, DateTime planUntil, Plan plan)
    {
        Console.WriteLine();
        Console.WriteLine($"Plan for {clientName}: {planFrom:ddd d MMM HH:mm} – {planUntil:ddd d MMM HH:mm}");

        DateOnly? currentDay = null;
        foreach (Block block in plan.Grid.Blocks())
        {
            DateOnly day = DateOnly.FromDateTime(block.Start);
            if (day != currentDay)
            {
                Console.WriteLine();
                Console.WriteLine($"{block.Start:ddd d MMM}");
                currentDay = day;
            }

            Console.WriteLine($"  {block.Start:HH:mm}–{block.End:HH:mm}  {block.Item.Id}");
        }

        if (plan.NotPlaced.Count == 0)
            return;

        Console.WriteLine();
        Console.WriteLine("Didn't fit:");
        foreach (Unplaced unplaced in plan.NotPlaced)
            Console.WriteLine($"  {unplaced.Item.Id,-14} {unplaced.Item.Minutes,4} min  {Reason(unplaced)}");
    }

    private static string Reason(Unplaced unplaced)
    {
        if (unplaced.Cause == UnplacedCause.NoFreeTime)
            return "no free time";

        return "blocked by " + string.Join(", ", unplaced.RuleIds);
    }
}
