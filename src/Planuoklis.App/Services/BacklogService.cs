namespace Planuoklis.App;

// Gives read-only access to everything the client entered, for showing it.
public sealed class BacklogService
{
    private readonly IClientRepository _repository;

    public BacklogService(IClientRepository repository)
    {
        _repository = repository;
    }

    public ClientData Get() => _repository.Load().Data;
}
