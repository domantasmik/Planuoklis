using Planuoklis.Scheduler;

namespace Planuoklis.App;

// Reads and changes the settings of the client whose repository it was given.
public sealed class SettingsService
{
    private readonly IClientRepository _repository;

    public SettingsService(IClientRepository repository)
    {
        _repository = repository;
    }

    public Settings Get() => _repository.Load().Data.Settings;

    public void Save(Settings settings)
    {
        Client client = _repository.Load();
        _repository.Save(client with { Data = client.Data with { Settings = settings } });
    }
}
