using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.ConsoleApp;

// Prints everything the client entered, grouped by kind.
public static class BacklogPrinter
{
    public static void Print(string clientName, ClientData data)
    {
        Console.WriteLine();
        Console.WriteLine($"Backlog for {clientName}");

        Section("Fixed, every week", data.RecurringFixedItems.Select(item =>
            $"{item.Id,-14} {string.Join(", ", item.Weekdays.Select(day => day.ToString()[..3]))} {item.StartTime:HH:mm}–{item.EndTime:HH:mm}"));

        Section("Fixed, once", data.OneTimeFixedItems.Select(item =>
            $"{item.Id,-14} {item.Start:ddd d MMM HH:mm}–{item.End:HH:mm}"));

        Section("Habits", data.RecurringFlexibleItems.Select(item =>
            $"{item.Id,-14} {item.Minutes,4} min × {item.TimesPerWeek}/week   {item.Priority}{Window(item)}"));

        Section("Tasks", data.OneTimeFlexibleItems.Select(item =>
            $"{item.Id,-14} {item.Minutes,4} min   {Importance(item)}{Window(item)}{Dependencies(item)}"));
    }

    private static void Section(string title, IEnumerable<string> lines)
    {
        Console.WriteLine();
        Console.WriteLine(title);

        List<string> list = lines.ToList();
        if (list.Count == 0)
            Console.WriteLine("  (none)");
        foreach (string line in list)
            Console.WriteLine("  " + line);
    }

    // A deadline puts the task above every priority, so then only the deadline is shown.
    private static string Importance(OneTimeFlexible task) =>
        task.Deadline is null ? task.Priority.ToString() : $"due {task.Deadline:ddd d MMM HH:mm}";

    private static string Window(Flexible item) =>
        item.WindowStart is null || item.WindowEnd is null ? "" : $"   only {item.WindowStart:HH:mm}–{item.WindowEnd:HH:mm}";

    private static string Dependencies(OneTimeFlexible task) =>
        task.DependsOn.Length == 0 ? "" : $"   depends on: {string.Join(", ", task.DependsOn)}";
}
