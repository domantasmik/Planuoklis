using System.Globalization;
using Planuoklis.App;
using Planuoklis.ConsoleApp;
using Planuoklis.Scheduler;

// Wiring only: pick the client, build the services, start the menu.
// Run from the repository root: the clients' files are in ./data.
const string DataFolder = "data";
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;   // "Mon 12 Oct" on every computer

IClientRepository repository = Prompts.AskForClient(DataFolder);
Client client = repository.Load();
Console.WriteLine($"Hello, {client.Name}.");

PlanService planService = new PlanService(repository, new Planner(new GreedyAlgorithm(), HardRules.All()));
TaskService taskService = new TaskService(repository);
SettingsService settingsService = new SettingsService(repository);
BacklogService backlogService = new BacklogService(repository);

new Menu(client, planService, taskService, settingsService, backlogService).Run();
