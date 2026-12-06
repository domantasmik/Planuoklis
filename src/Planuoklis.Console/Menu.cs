using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.ConsoleApp;

// The main menu: shows the choices and runs the one picked, until Quit.
public sealed class Menu
{
    private readonly Client _client;
    private readonly PlanService _planService;

    public Menu(Client client, PlanService planService)
    {
        _client = client;
        _planService = planService;
    }

    public void Run()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("1) Plan  2) Add task  3) Settings  4) Quit");
            Console.Write("> ");
            string? choice = Console.ReadLine();

            if (choice == "1")
                RunPlan();
            else if (choice == "2" || choice == "3")
                Console.WriteLine("Not yet.");
            else if (choice == "4" || choice is null)
                return;
        }
    }

    // Plans 7 days from the chosen start and prints the result, or the input problems.
    private void RunPlan()
    {
        DateTime planFrom = Prompts.AskPlanFrom();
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
}
