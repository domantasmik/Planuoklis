using System.Text.Json.Serialization;
using Planuoklis.Api;
using Planuoklis.App;
using Planuoklis.Scheduler;

// The REST API. Wiring and translation to HTTP only: the logic is in the services and the planner.
// Every request builds its own repository, services and planner from the {clientId} in the URL,
// so no request depends on anything an earlier request left in memory.
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));   // "High" instead of 2
WebApplication app = builder.Build();

// The web page: wwwroot/index.html at http://localhost:8080/. It only calls the endpoints below.
app.UseDefaultFiles();
app.UseStaticFiles();

// Where the clients' files are. Docker sets the environment variable DataFolder; run locally, it is ./data.
string dataFolder = app.Configuration["DataFolder"] ?? "data";

RouteGroupBuilder client = app.MapGroup("/clients/{clientId}")
    .AddEndpointFilter(new TenantAuthorizationFilter(dataFolder));

// GET /clients/testClient1/plan?from=2026-12-14&lastDay=2026-12-20 (lastDay empty = 7 days)
client.MapGet("/plan", (string clientId, DateOnly from, DateOnly? lastDay) =>
{
    DateTime planFrom = from.ToDateTime(TimeOnly.MinValue);
    DateTime planUntil = (lastDay ?? from.AddDays(6)).AddDays(1).ToDateTime(TimeOnly.MinValue);
    PlanService planService = new PlanService(Repository(clientId), new Planner(new GreedyAlgorithm(), HardRules.All()));

    try
    {
        Plan plan = planService.MakePlan(planFrom, planUntil);
        return Results.Ok(new
        {
            Blocks = plan.Grid.Blocks().Select(block => new { block.Item.Id, IsFixed = block.Item is Fixed, block.Start, block.End }),
            NotPlaced = plan.NotPlaced.Select(unplaced => new { unplaced.Item.Id, unplaced.Cause, unplaced.Reasons }),
        });
    }
    catch (InvalidInputException error)
    {
        return Results.BadRequest(new { error.Problems });
    }
});

client.MapGet("/backlog", (string clientId) => new BacklogService(Repository(clientId)).Get());

client.MapPost("/tasks", (string clientId, OneTimeFlexible task) =>
{
    TaskService taskService = new TaskService(Repository(clientId));
    if (taskService.Exists(task.Id))
        return Results.Conflict($"An item called {task.Id} already exists.");

    taskService.Add(task);
    return Results.Created($"/clients/{clientId}/backlog", task);
});

client.MapGet("/settings", (string clientId) => new SettingsService(Repository(clientId)).Get());

client.MapPut("/settings", (string clientId, Settings settings) =>
{
    new SettingsService(Repository(clientId)).Save(settings);
    return Results.NoContent();
});

app.Run();

JsonClientRepository Repository(string clientId) => new JsonClientRepository(dataFolder, clientId);

// Lets the API tests start this app.
public partial class Program;
