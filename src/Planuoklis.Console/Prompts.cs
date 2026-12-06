using System.Globalization;
using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.ConsoleApp;

// Everything the app asks the user. Each method asks again until the answer is usable.
public static class Prompts
{
    // Asks for a client until one exists. From then on the app only uses that client's repository.
    public static IClientRepository AskForClient(string dataFolder)
    {
        while (true)
        {
            Console.Write("Client: ");
            string? id = Console.ReadLine();
            if (id is null)
                Environment.Exit(0);

            try
            {
                JsonClientRepository repository = new JsonClientRepository(dataFolder, id);
                if (repository.Exists())
                    return repository;
                Console.WriteLine("No such client.");
            }
            catch (ArgumentException error)
            {
                Console.WriteLine(error.Message);
            }
        }
    }

    // A date → from that day 00:00. Empty → from now, rounded up to the next cell.
    public static DateTime AskPlanFrom(int cellMinutes)
    {
        while (true)
        {
            Console.Write("Plan from (yyyy-MM-dd, empty = now): ");
            string text = Console.ReadLine() ?? "";

            if (text == "")
                return RoundUp(DateTime.Now, cellMinutes);
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", null, DateTimeStyles.None, out DateTime date))
                return date;

            Console.WriteLine("Use the format 2026-12-14.");
        }
    }

    // The last day to plan, included: 2026-12-16 → until Thu 17 Dec 00:00. Empty → 7 days from the start day.
    public static DateTime AskPlanUntil(DateTime planFrom)
    {
        while (true)
        {
            Console.Write("Last day (yyyy-MM-dd, empty = 7 days): ");
            string text = Console.ReadLine() ?? "";

            if (text == "")
                return planFrom.Date.AddDays(7);
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", null, DateTimeStyles.None, out DateTime lastDay)
                && lastDay >= planFrom.Date)
                return lastDay.AddDays(1);

            Console.WriteLine("Use the format 2026-12-16, not before the start day.");
        }
    }

    // With 15-minute cells: 10:07 → 10:15, 10:15 → 10:15.
    private static DateTime RoundUp(DateTime time, int cellMinutes)
    {
        DateTime hourStart = new DateTime(time.Year, time.Month, time.Day, time.Hour, 0, 0);
        int cells = (int)Math.Ceiling((time - hourStart).TotalMinutes / cellMinutes);
        return hourStart.AddMinutes(cells * cellMinutes);
    }
}
