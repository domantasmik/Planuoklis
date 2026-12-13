using Planuoklis.Scheduler;

namespace Planuoklis.App.Tests;

// Two clients, anna and jonas, each with one task, saved in a fresh temporary folder.
// The repository created for anna must never read or change jonas's data.
public class ClientIsolationTests : IDisposable
{
    private readonly string _dataFolder = Directory.CreateTempSubdirectory("planuoklis-test-").FullName;

    public ClientIsolationTests()
    {
        new JsonClientRepository(_dataFolder, "anna").Save(ClientWithTask("anna", "anna-report"));
        new JsonClientRepository(_dataFolder, "jonas").Save(ClientWithTask("jonas", "jonas-secret"));
    }

    public void Dispose() => Directory.Delete(_dataFolder, true);

    private static Client ClientWithTask(string id, string taskId) => new Client
    {
        Id = id,
        Name = id,
        Data = new ClientData { OneTimeFlexibleItems = [new OneTimeFlexible { Id = taskId, Minutes = 60 }] },
    };

    // Catches: a repository loading another client's data.
    [Fact]
    public void Anna_reads_only_her_own_data()
    {
        Client anna = new JsonClientRepository(_dataFolder, "anna").Load();

        Assert.Equal("anna", anna.Id);
        OneTimeFlexible task = Assert.Single(anna.Data.OneTimeFlexibleItems);
        Assert.Equal("anna-report", task.Id);
    }

    // Catches: one client's repository being able to overwrite another client's file.
    [Fact]
    public void Annas_repository_refuses_to_save_jonas_and_his_data_stays_unchanged()
    {
        JsonClientRepository annasRepository = new JsonClientRepository(_dataFolder, "anna");

        Assert.Throws<InvalidOperationException>(() => annasRepository.Save(ClientWithTask("jonas", "overwritten")));

        Client jonas = new JsonClientRepository(_dataFolder, "jonas").Load();
        Assert.Equal("jonas-secret", Assert.Single(jonas.Data.OneTimeFlexibleItems).Id);
    }

    // Catches: a client id like "../jonas" reaching another client's file.
    [Fact]
    public void Client_id_cannot_point_at_another_clients_file()
    {
        Assert.Throws<ArgumentException>(() => new JsonClientRepository(_dataFolder, "../jonas"));
    }
}
