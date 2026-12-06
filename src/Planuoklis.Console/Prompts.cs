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

    // A date → from that day 00:00. Empty → from now, rounded up to the next 15 minutes.
    public static DateTime AskPlanFrom()
    {
        while (true)
        {
            Console.Write("Plan from (yyyy-MM-dd, empty = now): ");
            string text = Console.ReadLine() ?? "";

            if (text == "")
                return RoundUpToQuarter(DateTime.Now);
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", null, DateTimeStyles.None, out DateTime date))
                return date;

            Console.WriteLine("Use the format 2026-10-12.");
        }
    }

    // 10:07 → 10:15, 10:15 → 10:15.
    private static DateTime RoundUpToQuarter(DateTime time)
    {
        DateTime hourStart = new DateTime(time.Year, time.Month, time.Day, time.Hour, 0, 0);
        int quarters = (int)Math.Ceiling((time - hourStart).TotalMinutes / Grid.CellMinutes);
        return hourStart.AddMinutes(quarters * Grid.CellMinutes);
    }
}
