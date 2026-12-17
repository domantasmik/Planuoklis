using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Planuoklis.App;
using Planuoklis.Scheduler;

namespace Planuoklis.Api.Tests;

// The real API, started in memory over a fresh temporary data folder with two clients, anna and jonas.
// Both have the same items: Monday busy 07:00–19:30 and a 2-hour task, so a plan puts the task on Mon 19:30.
public class TenantApiTests : IDisposable
{
    private readonly string _dataFolder = Directory.CreateTempSubdirectory("planuoklis-api-test-").FullName;
    private readonly WebApplicationFactory<Program> _api;

    public TenantApiTests()
    {
        new JsonClientRepository(_dataFolder, "anna").Save(NewClient("anna", "annaPass"));
        new JsonClientRepository(_dataFolder, "jonas").Save(NewClient("jonas", "jonasPass"));
        _api = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.UseSetting("DataFolder", _dataFolder));
    }

    public void Dispose()
    {
        _api.Dispose();
        Directory.Delete(_dataFolder, true);
    }

    private static Client NewClient(string id, string password) => new Client
    {
        Id = id,
        Name = id,
        Password = password,
        Data = new ClientData
        {
            OneTimeFixedItems = [new OneTimeFixed { Id = "busy", Start = new DateTime(2026, 10, 12, 7, 0, 0), End = new DateTime(2026, 10, 12, 19, 30, 0) }],
            OneTimeFlexibleItems = [new OneTimeFlexible { Id = "task", Minutes = 120 }],
        },
    };

    private HttpClient LoggedInAs(string id, string password)
    {
        HttpClient http = _api.CreateClient();
        string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{id}:{password}"));
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
        return http;
    }

    // Catches: the logged-in client being refused its own data.
    [Fact]
    public async Task Anna_reads_her_own_backlog()
    {
        HttpResponseMessage response = await LoggedInAs("anna", "annaPass").GetAsync("/clients/anna/backlog");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Catches: a wrong password or no login still getting data.
    [Fact]
    public async Task Wrong_password_or_no_login_gives_401()
    {
        HttpResponseMessage wrongPassword = await LoggedInAs("anna", "guess").GetAsync("/clients/anna/backlog");
        HttpResponseMessage noLogin = await _api.CreateClient().GetAsync("/clients/anna/backlog");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, noLogin.StatusCode);
    }

    // Anna logs in correctly but puts jonas's id in the URL.
    // Catches: the server trusting the id in the URL instead of the logged-in client.
    [Fact]
    public async Task Anna_cannot_read_or_change_jonas_by_changing_the_id_in_the_url()
    {
        HttpClient anna = LoggedInAs("anna", "annaPass");

        HttpResponseMessage read = await anna.GetAsync("/clients/jonas/backlog");
        HttpResponseMessage change = await anna.PostAsJsonAsync("/clients/jonas/tasks", new { Id = "sneaky", Minutes = 60 });

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, change.StatusCode);
        ClientData jonas = new JsonClientRepository(_dataFolder, "jonas").Load().Data;
        Assert.DoesNotContain(jonas.OneTimeFlexibleItems, task => task.Id == "sneaky");
    }

    // Anna sets "no tasks after 21:00": her task moves to Tue 07:00. Jonas's plan stays Mon 19:30.
    // Catches: one client's setting changing another client's plan.
    [Fact]
    public async Task Annas_setting_changes_only_her_plan()
    {
        HttpClient anna = LoggedInAs("anna", "annaPass");
        HttpClient jonas = LoggedInAs("jonas", "jonasPass");

        HttpResponseMessage put = await anna.PutAsJsonAsync("/clients/anna/settings", new Settings { NoTasksAfter = new TimeOnly(21, 0) });
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        Assert.Equal("2026-10-13T07:00:00", await TaskStart(anna, "anna"));
        Assert.Equal("2026-10-12T19:30:00", await TaskStart(jonas, "jonas"));
    }

    private static async Task<string> TaskStart(HttpClient http, string id)
    {
        JsonElement plan = await http.GetFromJsonAsync<JsonElement>($"/clients/{id}/plan?from=2026-10-12&lastDay=2026-10-13");
        JsonElement task = plan.GetProperty("blocks").EnumerateArray().Single(block => block.GetProperty("id").GetString() == "task");
        return task.GetProperty("start").GetString()!;
    }
}
