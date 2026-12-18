using Microsoft.AspNetCore.Mvc;
using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.Api;

// Every endpoint of one client: /clients/{clientId}/...
// Each method first asks AuthService: who are you (401), and is this your own clientId (403).
// Each request builds its own repository, service and planner, so nothing is kept between requests.
[ApiController]
[Route("clients/{clientId}")]
public sealed class ClientController : ControllerBase
{
    private readonly string _dataFolder;
    private readonly AuthService _auth;

    // DataFolder comes from appsettings.json ("data"), or from the environment variable DataFolder in Docker.
    public ClientController(IConfiguration configuration)
    {
        _dataFolder = configuration["DataFolder"]!;
        _auth = new AuthService(_dataFolder);
    }

    // GET /clients/testClient1/plan?from=2026-12-14&lastDay=2026-12-20 (lastDay empty = 7 days)
    [HttpGet("plan")]
    public IActionResult Plan(string clientId, DateOnly from, DateOnly? lastDay)
    {
        if (!_auth.IsLoggedIn(Request))
            return Unauthorized();
        if (!_auth.CanAccess(Request, clientId))
            return StatusCode(StatusCodes.Status403Forbidden);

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
    public IActionResult Backlog(string clientId)
    {
        if (!_auth.IsLoggedIn(Request))
            return Unauthorized();
        if (!_auth.CanAccess(Request, clientId))
            return StatusCode(StatusCodes.Status403Forbidden);

        return Ok(new BacklogService(Repository(clientId)).Get());
    }

    // POST /clients/testClient1/tasks  body: {"Id":"essay","Minutes":60}
    [HttpPost("tasks")]
    public IActionResult AddTask(string clientId, OneTimeFlexible task)
    {
        if (!_auth.IsLoggedIn(Request))
            return Unauthorized();
        if (!_auth.CanAccess(Request, clientId))
            return StatusCode(StatusCodes.Status403Forbidden);

        TaskService taskService = new TaskService(Repository(clientId));
        if (taskService.Exists(task.Id))
            return Conflict($"An item called {task.Id} already exists.");

        taskService.Add(task);
        return Created($"/clients/{clientId}/backlog", task);
    }

    // GET /clients/testClient1/settings
    [HttpGet("settings")]
    public IActionResult GetSettings(string clientId)
    {
        if (!_auth.IsLoggedIn(Request))
            return Unauthorized();
        if (!_auth.CanAccess(Request, clientId))
            return StatusCode(StatusCodes.Status403Forbidden);

        return Ok(new SettingsService(Repository(clientId)).Get());
    }

    // PUT /clients/testClient1/settings  body: the whole Settings object
    [HttpPut("settings")]
    public IActionResult SaveSettings(string clientId, Settings settings)
    {
        if (!_auth.IsLoggedIn(Request))
            return Unauthorized();
        if (!_auth.CanAccess(Request, clientId))
            return StatusCode(StatusCodes.Status403Forbidden);

        new SettingsService(Repository(clientId)).Save(settings);
        return NoContent();
    }

    private JsonClientRepository Repository(string clientId) => new JsonClientRepository(_dataFolder, clientId);
}
