using Microsoft.AspNetCore.Mvc;
using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.Api;

// Every endpoint of one client: /clients/{clientId}/...
// TenantAuthorizationFilter runs first: only the logged-in client gets through, for its own clientId.
// Each request builds its own repository, service and planner, so nothing is kept between requests.
[ApiController]
[Route("clients/{clientId}")]
[TypeFilter(typeof(TenantAuthorizationFilter))]
public sealed class ClientController : ControllerBase
{
    private readonly string _dataFolder;

    // DataFolder comes from appsettings.json ("data"), or from the environment variable DataFolder in Docker.
    public ClientController(IConfiguration configuration)
    {
        _dataFolder = configuration["DataFolder"]!;
    }

    // GET /clients/testClient1/plan?from=2026-12-14&lastDay=2026-12-20 (lastDay empty = 7 days)
    [HttpGet("plan")]
    public IActionResult Plan(string clientId, DateOnly from, DateOnly? lastDay)
    {
        DateTime planFrom = from.ToDateTime(TimeOnly.MinValue);
        DateTime planUntil = (lastDay ?? from.AddDays(6)).AddDays(1).ToDateTime(TimeOnly.MinValue);
        PlanService planService = new PlanService(Repository(clientId), new Planner(new GreedyAlgorithm(), HardRules.All()));

        try
        {
            Plan plan = planService.MakePlan(planFrom, planUntil);
            return Ok(new
            {
                Blocks = plan.Grid.Blocks().Select(block => new { block.Item.Id, IsFixed = block.Item is Fixed, block.Start, block.End }),
                NotPlaced = plan.NotPlaced.Select(unplaced => new { unplaced.Item.Id, unplaced.Cause, unplaced.Reasons }),
            });
        }
        catch (InvalidInputException error)
        {
            return BadRequest(new { error.Problems });
        }
    }

    // GET /clients/testClient1/backlog
    [HttpGet("backlog")]
    public ClientData Backlog(string clientId) => new BacklogService(Repository(clientId)).Get();

    // POST /clients/testClient1/tasks  body: {"Id":"essay","Minutes":60}
    [HttpPost("tasks")]
    public IActionResult AddTask(string clientId, OneTimeFlexible task)
    {
        TaskService taskService = new TaskService(Repository(clientId));
        if (taskService.Exists(task.Id))
            return Conflict($"An item called {task.Id} already exists.");

        taskService.Add(task);
        return Created($"/clients/{clientId}/backlog", task);
    }

    // GET /clients/testClient1/settings
    [HttpGet("settings")]
    public Settings GetSettings(string clientId) => new SettingsService(Repository(clientId)).Get();

    // PUT /clients/testClient1/settings  body: the whole Settings object
    [HttpPut("settings")]
    public IActionResult SaveSettings(string clientId, Settings settings)
    {
        new SettingsService(Repository(clientId)).Save(settings);
        return NoContent();
    }

    private JsonClientRepository Repository(string clientId) => new JsonClientRepository(_dataFolder, clientId);
}
