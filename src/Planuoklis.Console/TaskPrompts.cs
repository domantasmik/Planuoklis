using System.Globalization;
using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.ConsoleApp;

// Asks for a new one-time task, field by field. Each field is asked again until the answer is usable.
public static class TaskPrompts
{
    public static OneTimeFlexible AskNewTask(TaskService taskService, int cellMinutes)
    {
        string id = AskId(taskService);
        int minutes = AskMinutes(cellMinutes);
        DateTime? deadline = AskDeadline();

        // A deadline puts the task above every priority, so priority is only asked without one.
        Priority priority = deadline is null ? AskPriority() : Priority.High;
        string[] dependsOn = AskDependsOn();

        return new OneTimeFlexible
        {
            Id = id,
            Minutes = minutes,
            Deadline = deadline,
            Priority = priority,
            DependsOn = dependsOn,
        };
    }

    private static string AskId(TaskService taskService)
    {
        while (true)
        {
            string id = Ask("Name");
            if (id == "")
                Console.WriteLine("The name can't be empty.");
            else if (taskService.Exists(id))
                Console.WriteLine($"Something called {id} already exists.");
            else
                return id;
        }
    }

    private static int AskMinutes(int cellMinutes)
    {
        while (true)
        {
            if (int.TryParse(Ask($"Minutes (multiple of {cellMinutes})"), out int minutes)
                && minutes > 0 && minutes % cellMinutes == 0)
                return minutes;
            Console.WriteLine($"Must be a positive multiple of {cellMinutes}.");
        }
    }

    private static DateTime? AskDeadline()
    {
        while (true)
        {
            string text = Ask("Deadline (yyyy-MM-dd HH:mm, empty = none)");
            if (text == "")
                return null;
            if (DateTime.TryParseExact(text, "yyyy-MM-dd HH:mm", null, DateTimeStyles.None, out DateTime deadline))
                return deadline;
            Console.WriteLine("Use the format 2026-12-18 23:59.");
        }
    }

    private static Priority AskPriority()
    {
        while (true)
        {
            if (Enum.TryParse(Ask("Priority (Low/Medium/High)"), true, out Priority priority))
                return priority;
            Console.WriteLine("Type Low, Medium or High.");
        }
    }

    // Comma-separated names, e.g. "write,check". Unknown names are allowed here;
    // the planner reports them (and circular dependencies) as input errors.
    private static string[] AskDependsOn()
    {
        string text = Ask("Depends on (names separated by commas, empty = none)");
        return text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string Ask(string question)
    {
        Console.Write(question + ": ");
        return (Console.ReadLine() ?? "").Trim();
    }
}
