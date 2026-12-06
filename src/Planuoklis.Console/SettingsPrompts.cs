using System.Globalization;
using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.ConsoleApp;

// Shows the client's settings and changes one at a time, until the user goes back.
public static class SettingsPrompts
{
    public static void Edit(SettingsService settingsService)
    {
        while (true)
        {
            Settings settings = settingsService.Get();
            string limit = settings.DailyLimitMinutes is null ? "none" : $"{settings.DailyLimitMinutes} min";

            Console.WriteLine();
            Console.WriteLine($"1) Day start     {settings.DayStart:HH:mm}");
            Console.WriteLine($"2) Day end       {settings.DayEnd:HH:mm}");
            Console.WriteLine($"3) Daily limit   {limit}");
            Console.WriteLine($"4) Break         {settings.BreakMinutes} min");
            Console.WriteLine($"5) Cell size     {settings.CellMinutes} min");
            Console.Write("Change which (1-5, empty = back): ");
            string choice = (Console.ReadLine() ?? "").Trim();

            if (choice == "")
                return;

            int cell = settings.CellMinutes;
            Settings? changed = choice switch
            {
                "1" => settings with { DayStart = AskTime("Day start", cell) },
                "2" => settings with { DayEnd = AskTime("Day end", cell) },
                "3" => settings with { DailyLimitMinutes = AskLimit(cell) },
                "4" => settings with { BreakMinutes = AskMinutes("Break", cell, allowZero: true) },
                "5" => settings with { CellMinutes = AskCellSize() },
                _ => null,
            };

            if (changed is null)
                Console.WriteLine("Type a number from 1 to 5.");
            else if (changed.DayEnd <= changed.DayStart)
                Console.WriteLine("Day end must be after day start. Not saved.");
            else
            {
                settingsService.Save(changed);
                Console.WriteLine("Saved.");
            }
        }
    }

    private static TimeOnly AskTime(string question, int cell)
    {
        while (true)
        {
            string text = Ask($"{question} (HH:mm, on a {cell}-minute mark)");
            if (TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly time)
                && time.Minute % cell == 0)
                return time;
            Console.WriteLine($"Use the format 07:00, with minutes a multiple of {cell}.");
        }
    }

    private static int? AskLimit(int cell)
    {
        while (true)
        {
            string text = Ask($"Daily limit in minutes (multiple of {cell}, empty = none)");
            if (text == "")
                return null;
            if (int.TryParse(text, out int minutes) && minutes > 0 && minutes % cell == 0)
                return minutes;
            Console.WriteLine($"Must be empty or a positive multiple of {cell}.");
        }
    }

    private static int AskMinutes(string question, int cell, bool allowZero)
    {
        while (true)
        {
            if (int.TryParse(Ask($"{question} in minutes (multiple of {cell})"), out int minutes)
                && minutes % cell == 0 && (minutes > 0 || (allowZero && minutes == 0)))
                return minutes;
            Console.WriteLine($"Must be a multiple of {cell}.");
        }
    }

    // Changing it can make saved tasks invalid (e.g. 45 min with 30-minute cells); planning then reports them.
    private static int AskCellSize()
    {
        while (true)
        {
            if (int.TryParse(Ask("Cell size in minutes (5, 10, 15, 20, 30 or 60)"), out int minutes)
                && minutes > 0 && 60 % minutes == 0)
                return minutes;
            Console.WriteLine("Must divide an hour evenly: 5, 10, 15, 20, 30 or 60.");
        }
    }

    private static string Ask(string question)
    {
        Console.Write(question + ": ");
        return (Console.ReadLine() ?? "").Trim();
    }
}
