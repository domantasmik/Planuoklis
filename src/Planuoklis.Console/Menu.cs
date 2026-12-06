using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.ConsoleApp;

// The main menu: shows the choices and runs the one picked, until Quit.
public sealed class Menu
{
    private readonly Client _client;
    private readonly PlanService _planService;
    private readonly TaskService _taskService;
    private readonly SettingsService _settingsService;
    private readonly BacklogService _backlogService;

    public Menu(Client client, PlanService planService, TaskService taskService,
        SettingsService settingsService, BacklogService backlogService)
    {
        _client = client;
        _planService = planService;
        _taskService = taskService;
        _settingsService = settingsService;
        _backlogService = backlogService;
    }

    public void Run()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("1) Plan  2) Add task  3) Backlog  4) Settings  5) Quit");
            Console.Write("> ");
            string? choice = Console.ReadLine();

            if (choice == "1")
                RunPlan();
            else if (choice == "2")
                RunAddTask();
            else if (choice == "3")
                BacklogPrinter.Print(_client.Name, _backlogService.Get());
            else if (choice == "4")
                SettingsPrompts.Edit(_settingsService);
            else if (choice == "5" || choice is null)
                return;
        }
    }

    // Plans 7 days from the chosen start and prints the result, or the input problems.
    private void RunPlan()
    {
        DateTime planFrom = Prompts.AskPlanFrom(_settingsService.Get().CellMinutes);
        DateTime planUntil = planFrom.Date.AddDays(7);

        try
        {
            Plan plan = _planService.MakePlan(planFrom, planUntil);
            PlanPrinter.Print(_client.Name, planFrom, planUntil, plan);
        }
        catch (InvalidInputException error)
        {
            Console.WriteLine("Can't plan, the data has problems:");
            foreach (string problem in error.Problems)
                Console.WriteLine("  " + problem);
        }
    }

    // Asks for the task. If linked tasks have another priority, asks before changing them; "n" cancels.
    private void RunAddTask()
    {
        OneTimeFlexible task = TaskPrompts.AskNewTask(_taskService, _settingsService.Get().CellMinutes);
        List<OneTimeFlexible> conflicts = _taskService.PriorityConflicts(task);

        if (conflicts.Count > 0)
        {
            Console.WriteLine("Tasks that depend on each other must share a priority.");
            foreach (OneTimeFlexible conflict in conflicts)
                Console.WriteLine($"  {conflict.Id} is {conflict.Priority}.");
            Console.Write($"Change them to {task.Priority} too? (y/n) ");

            if (Console.ReadLine()?.Trim().ToLower() != "y")
            {
                Console.WriteLine("Cancelled, nothing saved.");
                return;
            }
        }

        _taskService.Add(task);
        Console.WriteLine($"Added {task.Id}.");
        foreach (OneTimeFlexible conflict in conflicts)
            Console.WriteLine($"  {conflict.Id}: {conflict.Priority} → {task.Priority}");
    }
}
